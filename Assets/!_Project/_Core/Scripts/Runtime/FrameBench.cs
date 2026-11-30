using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.AI;

// A frame-rate measurement in a built game that plays like a person (29 November). Started with
//   -kehai-frame-bench <file> [-kehai-bench-minutes 2.5]
// it mutes the game, leaves the main menu the way "First shift" does, clocks in, and walks the
// store for half a shift (2.5 of its 5 minutes): along the NavMesh from aisle to aisle at walking
// pace, glancing left and right at the shelves, while Karen, the shoppers and the clock run as
// they do. A minute in, it takes an item off fifteen shelf units, as a busy shift's shoppers
// would, so their restock outlines are lit. It writes the frame times for every 15 seconds and
// for the whole walk, what was going on (shoppers, lit outlines, paused), a screenshot every 30
// seconds beside the file, then switches things off one after another where it ends up (the
// webcam helper, the outlines, the shoppers, Karen, the security feeds), so what each costs
// shows as the step between two lines. Last, with those still off, it tries the graphics one at a
// time and puts each back (half the pixels, no ambient occlusion, no anti-aliasing, no bloom, no
// FSR, no shadows from the room lights, no sun shadow, hard shadows, no post-processing, no film
// grain, only the lights within 20 m), so each line against
// "graphics as set" is what that one costs the GPU. Then it quits.
//
// Until 29 November it stood still at five spots without leaving the main menu: the game was
// paused (no shoppers, no Karen, no clock), the menu covered the screen, and it moved the menu's
// camera. It read 90 fps where the owner, playing, saw 6.
public sealed class FrameBench : MonoBehaviour
{
    // Where the walk goes, in turn, in the store's world metres: the aisles, the sales floor, the lobby.
    public static readonly (string name, Vector3 at)[] Route =
    {
        ("aisle west", new Vector3(35f, 0f, -157.5f)),
        ("sales floor", new Vector3(55f, 0f, -150f)),
        ("aisle east", new Vector3(70f, 0f, -162.5f)),
        ("aisle north", new Vector3(40f, 0f, -132.5f)),
        ("lobby", new Vector3(55f, 0f, -116f)),
    };

    public const float WindowSeconds = 15f, ShotSeconds = 30f, TakeAtSeconds = 60f;
    public const int UnitsEmptied = 15;

    string file, shots;
    float minutes = 2.5f;
    readonly Walker walker = new Walker();
    readonly StringBuilder report = new StringBuilder();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void OnLoad()
    {
        string[] args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-kehai-frame-bench");
        if (i < 0 || i + 1 >= args.Length || FindAnyObjectByType<FrameBench>() != null) return;
        var go = new GameObject("~FrameBench");
        DontDestroyOnLoad(go);
        var bench = go.AddComponent<FrameBench>();
        bench.file = Path.GetFullPath(args[i + 1]);
        bench.shots = Path.Combine(Path.GetDirectoryName(bench.file) ?? ".", Path.GetFileNameWithoutExtension(bench.file) + "-shots");
        int m = System.Array.IndexOf(args, "-kehai-bench-minutes");
        if (m >= 0 && m + 1 < args.Length && float.TryParse(args[m + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v)) bench.minutes = Mathf.Clamp(v, 0.5f, 10f);
    }

    void LateUpdate() => AudioListener.volume = 0f;   // nothing this runs makes a sound, whatever sets the volume

    IEnumerator Start()
    {
        AudioListener.volume = 0f;
        Directory.CreateDirectory(shots);
        report.AppendLine($"Kehai frame bench (walking a shift)  {BuildStamp.Line}");
        report.AppendLine($"screen {Screen.width}x{Screen.height}  quality {DisplaySettings.Label(DisplaySettings.Current)}  {SystemInfo.graphicsDeviceName}  {SystemInfo.systemMemorySize} MB");

        yield return Wait(6f);   // the store dresses itself, shaders warm up
        yield return IntoTheShift();
        var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
        report.AppendLine($"render scale {(urp != null ? urp.renderScale : 0f):0.00}  upscaling {(urp != null ? urp.upscalingFilter.ToString() : "-")}  small meshes culled under {(urp != null ? urp.smallMeshScreenPercentage : 0f):0.0}% of the screen  webcam {WebcamState()}");
        report.AppendLine($"quality {DisplaySettings.Describe()}; in use: {(urp != null ? urp.name : "-")}, ambient occlusion {AmbientOcclusionState()}");
        Flush();

        // ---- the walk ----
        report.AppendLine($"-- walking for {minutes:0.0} minutes, a {WindowSeconds:0} s window a line");
        var all = new List<float>();
        var window = new List<float>();
        float start = Time.unscaledTime, windowStart = start, nextShot = start + 5f;
        bool taken = false;
        int leg = 0, menus = 0;
        NavMeshPath path = new NavMeshPath();
        Vector3[] corners = new Vector3[0];
        int corner = 0;
        float progressAt = Time.unscaledTime;
        Vector3 progressFrom = Vector3.zero;

        while (Time.unscaledTime - start < minutes * 60f)
        {
            yield return null;
            float dt = Time.unscaledDeltaTime;
            all.Add(dt * 1000f);
            window.Add(dt * 1000f);

            // Caught, or the store reloaded: back in the way a person would.
            if (MainMenu.Visible) { menus++; yield return IntoTheShift(); corners = new Vector3[0]; continue; }
            PlayerMotor motor = Motor();
            if (motor == null) continue;
            motor.externalInput = walker;

            // The next leg of the route, along the NavMesh.
            if (corner >= corners.Length)
            {
                Vector3 goal = Route[leg % Route.Length].at;
                leg++;
                if (NavMesh.SamplePosition(motor.transform.position, out NavMeshHit from, 3f, NavMesh.AllAreas) &&
                    NavMesh.SamplePosition(goal, out NavMeshHit to, 3f, NavMesh.AllAreas) &&
                    NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path) && path.corners.Length > 1)
                { corners = path.corners; corner = 1; }
                else { corners = new Vector3[0]; corner = 0; }
                progressAt = Time.unscaledTime;
                progressFrom = motor.transform.position;
            }
            walker.Steer(motor, corners, ref corner, Time.unscaledTime - start, dt);

            // Stuck against something for 4 s: on to the next leg.
            if ((motor.transform.position - progressFrom).sqrMagnitude > 1f) { progressAt = Time.unscaledTime; progressFrom = motor.transform.position; }
            else if (Time.unscaledTime - progressAt > 4f) corner = corners.Length;

            if (!taken && Time.unscaledTime - start > TakeAtSeconds) { taken = true; report.AppendLine($"   took an item off {TakeFromShelves(UnitsEmptied)} shelf units, as shoppers would"); }
            if (Time.unscaledTime >= nextShot) { nextShot += ShotSeconds; Shot($"walk {Time.unscaledTime - start:000}s"); }
            if (Time.unscaledTime - windowStart >= WindowSeconds)
            {
                report.AppendLine(Line($"{windowStart - start,3:0}-{Time.unscaledTime - start,3:0}s", window) + "  " + State(motor));
                window.Clear();
                windowStart = Time.unscaledTime;
                Flush();
            }
        }
        report.AppendLine(Line("whole walk", all) + (menus > 0 ? $"  (back from the menu {menus}x: caught or reloaded)" : ""));

        // ---- one thing off after another, standing where the walk ended ----
        PlayerMotor last = Motor();
        walker.Stop();
        report.AppendLine("-- standing where the walk ended, switched off one after another");
        var still = new List<float>();
        yield return Measure(still);
        report.AppendLine(Line("all on", still) + "  " + State(last));
        Shot("standing");
        foreach (var (what, off) in Knockouts())
        {
            off();
            var times = new List<float>();
            yield return Measure(times);
            report.AppendLine(Line(what, times));
        }
        report.AppendLine("-- the graphics, one at a time (each put back after)");
        var asSet = new List<float>();
        yield return Measure(asSet);
        report.AppendLine(Line("graphics as set", asSet));
        Shot("as set");
        foreach (var (what, change) in WhatIfs(last))
        {
            System.Action putBack = change();
            var times = new List<float>();
            yield return Measure(times);
            report.AppendLine(Line(what, times));
            Shot(what);   // the same view as "as set", so the two can be laid side by side
            yield return null;
            putBack();
        }
        if (last != null) last.externalInput = null;
        Flush();
        Debug.Log("FrameBench:\n" + report);
        Application.Quit();
    }

    // Leaves the menu as "First shift" does, skips the first-shift guidance, and clocks in.
    IEnumerator IntoTheShift()
    {
        float until = Time.unscaledTime + 20f;
        while (MainMenu.Instance == null && Time.unscaledTime < until) yield return null;
        if (MainMenu.Visible) MainMenu.Instance.StartFirstShiftForBench();
        while ((MainMenu.Visible || GamePause.Paused) && Time.unscaledTime < until) yield return null;
        if (FirstShiftGuide.Instance != null && FirstShiftGuide.Instance.Available) FirstShiftGuide.Instance.Skip();
        yield return Wait(1f);
        var shift = FindAnyObjectByType<ShiftManager>();
        if (shift != null && !shift.IsShiftActive) shift.StartShift();
        yield return Wait(1f);
        report.AppendLine($"in the store: menu {(MainMenu.Visible ? "STILL UP" : "gone")}, paused {(GamePause.Paused ? "YES" : "no")}, shift {(shift != null && shift.IsShiftActive ? "clocked in" : "NOT clocked in")}");
    }

    static PlayerMotor Motor() => FindAnyObjectByType<PlayerMotor>();

    // An item off each of `count` shelf units, spread over the store, as shoppers take them.
    static int TakeFromShelves(int count)
    {
        var units = FindObjectsByType<ShelfUnit>(FindObjectsSortMode.InstanceID).Where(u => u.Slots.Any(s => s.isFilled && !s.Display)).ToList();
        var rng = new System.Random(29);
        int done = 0;
        for (int i = 0; i < count && units.Count > 0; i++)
        {
            ShelfUnit unit = units[rng.Next(units.Count)];
            units.Remove(unit);
            ShelfSlot slot = unit.Slots.FirstOrDefault(s => s.isFilled && !s.Display);
            Item item = slot != null ? slot.TakeItem() : null;
            if (item == null) continue;
            Destroy(item.gameObject);
            done++;
        }
        return done;
    }

    IEnumerator Measure(List<float> times)
    {
        yield return Wait(1.5f);
        float until = Time.unscaledTime + 6f;
        while (Time.unscaledTime < until)
        {
            yield return null;
            times.Add(Time.unscaledDeltaTime * 1000f);
        }
    }

    static IEnumerable<(string what, System.Action off)> Knockouts()
    {
        yield return ("- webcam helper", () => Kehai.Blink.BlinkTracker.Instance?.StopWebcam());
        yield return ("- outlines", () => HighlightOutlines.Suspended = true);
        yield return ("- shoppers", () =>
        {
            foreach (var spawner in FindObjectsByType<CustomerSpawner>(FindObjectsSortMode.None)) spawner.enabled = false;
            foreach (var shopper in FindObjectsByType<CustomerNPC>(FindObjectsSortMode.None)) shopper.gameObject.SetActive(false);
        });
        yield return ("- Karen", () =>
        {
            foreach (var brain in FindObjectsByType<Kehai.Karen.KarenBrain>(FindObjectsSortMode.None)) brain.gameObject.SetActive(false);
        });
        yield return ("- security feeds", () =>
        {
            foreach (var feeds in FindObjectsByType<StoreCameras>(FindObjectsSortMode.None)) feeds.enabled = false;
        });
    }

    // Each changes one thing and hands back how to undo it.
    static IEnumerable<(string what, System.Func<System.Action> change)> WhatIfs(PlayerMotor player)
    {
        yield return ("half the pixels", () =>
        {
            DisplaySettings.BenchScale = 0.707f;
            return () => DisplaySettings.BenchScale = 1f;
        });
        yield return ("no ambient occlusion", () =>
        {
            var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
            var off = new List<UnityEngine.Rendering.Universal.ScriptableRendererFeature>();
            if (urp != null)
                foreach (var data in urp.rendererDataList)
                    if (data != null)
                        foreach (var feature in data.rendererFeatures)
                            if (feature is UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion && feature.isActive) { feature.SetActive(false); off.Add(feature); }
            return () => { foreach (var f in off) f.SetActive(true); };
        });
        yield return ("no anti-aliasing", () =>
        {
            Kehai.Look.ScreenExtras.BenchNoAntialiasing = true;
            return () => Kehai.Look.ScreenExtras.BenchNoAntialiasing = false;
        });
        yield return ("no bloom", () =>
        {
            var off = new List<UnityEngine.Rendering.Universal.Bloom>();
            foreach (var volume in FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None))
                if (volume.sharedProfile != null && volume.sharedProfile.TryGet(out UnityEngine.Rendering.Universal.Bloom bloom) && bloom.active) { bloom.active = false; off.Add(bloom); }
            return () => { foreach (var b in off) b.active = true; };
        });
        yield return ("no FSR (plain stretch)", () =>
        {
            var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
            if (urp == null) return () => { };
            var was = urp.upscalingFilter;
            urp.upscalingFilter = UnityEngine.Rendering.Universal.UpscalingFilterSelection.Linear;
            return () => urp.upscalingFilter = was;
        });
        yield return ("no room-light shadows", () => Shadows(l => l.type != LightType.Directional, LightShadows.None));
        yield return ("no sun shadow", () => Shadows(l => l.type == LightType.Directional, LightShadows.None));
        yield return ("hard shadows", () => Shadows(l => l.shadows == LightShadows.Soft, LightShadows.Hard));
        yield return ("no post-processing", () =>
        {
            var data = Camera.main != null ? Camera.main.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>() : null;
            if (data == null) return () => { };
            bool was = data.renderPostProcessing;
            data.renderPostProcessing = false;
            return () => data.renderPostProcessing = was;
        });
        yield return ("no film grain", () =>
        {
            bool was = Kehai.Look.ScreenExtras.FilmLook;
            Kehai.Look.ScreenExtras.FilmLook = false;
            return () => Kehai.Look.ScreenExtras.FilmLook = was;
        });
        yield return ("lights within 20 m only", () =>
        {
            Vector3 at = player != null ? player.transform.position : Vector3.zero;
            var off = FindObjectsByType<Light>(FindObjectsSortMode.None)
                .Where(l => l.enabled && l.type != LightType.Directional && (l.transform.position - at).sqrMagnitude > 400f).ToList();
            foreach (Light l in off) l.enabled = false;
            return () => { foreach (Light l in off) if (l != null) l.enabled = true; };
        });
    }

    static System.Action Shadows(System.Func<Light, bool> which, LightShadows to)
    {
        var changed = FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.shadows != LightShadows.None && which(l)).Select(l => (l, l.shadows)).ToList();
        foreach (var (l, _) in changed) l.shadows = to;
        return () => { foreach (var (l, was) in changed) if (l != null) l.shadows = was; };
    }

    static string AmbientOcclusionState()
    {
        var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
        if (urp == null) return "no pipeline";
        var parts = new List<string>();
        foreach (var data in urp.rendererDataList)
            if (data != null)
                foreach (var feature in data.rendererFeatures)
                    if (feature is UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion) parts.Add($"{data.name}:{(feature.isActive ? "on" : "off")}");
        return parts.Count == 0 ? "none" : string.Join(" ", parts);
    }

    static string WebcamState()
    {
        var blink = Kehai.Blink.BlinkTracker.Instance;
        return blink == null ? "none" : blink.WebcamLive ? $"live ({blink.SidecarFps:0} fps)" : blink.WebcamListening ? "waiting" : "off";
    }

    static string State(PlayerMotor motor)
    {
        string where = motor != null ? $"at {motor.transform.position.x:0},{motor.transform.position.z:0}" : "no player";
        return $"shoppers {CustomerSpawner.InStore}  lit {HighlightOutlines.Lit} (drawn {HighlightOutlines.Drawn})  paused {(GamePause.Paused ? "YES" : "no")}  webcam {WebcamState()}  {where}";
    }

    void Shot(string label)
    {
        string name = Path.Combine(shots, label.Replace(' ', '-') + ".png");
        ScreenCapture.CaptureScreenshot(name);
    }

    void Flush()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file) ?? ".");
        File.WriteAllText(file, report.ToString());
    }

    static IEnumerator Wait(float s)
    {
        float until = Time.unscaledTime + s;
        while (Time.unscaledTime < until) yield return null;
    }

    public static string Line(string name, List<float> ms)
    {
        if (ms.Count == 0) return $"{name,-12} no frames";
        var sorted = ms.OrderBy(x => x).ToList();
        float median = sorted[sorted.Count / 2], p95 = sorted[Mathf.Min(sorted.Count - 1, (int)(sorted.Count * 0.95f))], worst = sorted[sorted.Count - 1];
        return $"{name,-12} {1000f / median,5:0} fps median  {median,6:0.0} ms  p95 {p95,6:0.0} ms  worst {worst,6:0.0} ms  ({ms.Count} frames)";
    }

    // Walks the player along the path's corners at walking pace, looking where it goes with a
    // slow glance left and right at the shelves, and a little down, as a person browsing does.
    sealed class Walker : IMotorInput
    {
        public Vector3 MoveWorld { get; private set; }
        public bool Sprint => false;
        public bool Crouch => false;
        public float YawDelta { get; private set; }
        public float PitchDelta { get; private set; }
        public bool Jump => false;

        public void Stop() { MoveWorld = Vector3.zero; YawDelta = 0f; PitchDelta = 0f; }

        public void Steer(PlayerMotor motor, Vector3[] corners, ref int corner, float t, float dt)
        {
            Vector3 at = motor.transform.position;
            while (corner < corners.Length && Flat(corners[corner] - at).magnitude < 0.5f) corner++;
            Vector3 heading = corner < corners.Length ? Flat(corners[corner] - at) : Vector3.zero;
            MoveWorld = heading.sqrMagnitude > 0.01f ? heading.normalized : Vector3.zero;

            float travel = heading.sqrMagnitude > 0.01f ? Mathf.Atan2(heading.x, heading.z) * Mathf.Rad2Deg : motor.transform.eulerAngles.y;
            float glance = Mathf.Sin(t * Mathf.PI * 2f / 7f) * 50f;   // a look to one side then the other, every 7 s
            float want = travel + glance;
            YawDelta = Mathf.Clamp(Mathf.DeltaAngle(motor.transform.eulerAngles.y, want), -240f * dt, 240f * dt);
            PitchDelta = (motor.Pitch - 8f) * Mathf.Min(1f, 5f * dt);   // eyes a little down, at the shelves
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
