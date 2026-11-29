using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

// A frame-rate measurement in a built game (28 November): started with
//   -kehai-frame-bench <file> [-kehai-frame-seconds 8]
// it mutes the game, waits for the store to settle, then stands you at fixed spots in the store
// (aisles, the sales floor, the lobby), each for a few seconds, and writes each spot's frame
// times (median, 95th percentile, worst) and the whole run's to the file, then quits. The game
// is what it is at the start of a shift: Karen, shoppers and the clock run as they do.
public sealed class FrameBench : MonoBehaviour
{
    // Where you stand and which way you look, in the store's world metres.
    public static readonly (string name, Vector3 at, Vector3 look)[] Spots =
    {
        ("aisle west", new Vector3(35f, 1.6f, -157.5f), Vector3.right),
        ("sales floor", new Vector3(55f, 1.6f, -150f), Vector3.back),
        ("aisle east", new Vector3(70f, 1.6f, -162.5f), Vector3.left),
        ("lobby", new Vector3(55f, 1.6f, -116f), Vector3.back),
        ("aisle north", new Vector3(40f, 1.6f, -132.5f), Vector3.right),
    };

    string file;
    float seconds = 8f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void OnLoad()
    {
        string[] args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-kehai-frame-bench");
        if (i < 0 || i + 1 >= args.Length) return;
        var go = new GameObject("~FrameBench");
        DontDestroyOnLoad(go);
        var bench = go.AddComponent<FrameBench>();
        bench.file = args[i + 1];
        int s = System.Array.IndexOf(args, "-kehai-frame-seconds");
        if (s >= 0 && s + 1 < args.Length && float.TryParse(args[s + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v)) bench.seconds = Mathf.Max(2f, v);
    }

    void LateUpdate() => AudioListener.volume = 0f;   // nothing this runs makes a sound, whatever sets the volume

    IEnumerator Start()
    {
        AudioListener.volume = 0f;
        var report = new StringBuilder();
        report.AppendLine($"Kehai frame bench  {BuildStamp.Line}");
        report.AppendLine($"screen {Screen.width}x{Screen.height}  quality {DisplaySettings.Current}  {SystemInfo.graphicsDeviceName}  {SystemInfo.processorType}");
        yield return Wait(10f);   // the store dresses itself, shaders warm up
        var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
        if (urp != null) report.AppendLine($"render scale {urp.renderScale:0.00}  upscaling {urp.upscalingFilter}");
        var all = new List<float>();
        foreach (var (name, at, look) in Spots)
        {
            Stand(at, look);
            yield return Wait(1.5f);   // the view changed: let culling and streaming catch up
            var times = new List<float>();
            float until = Time.unscaledTime + seconds;
            while (Time.unscaledTime < until)
            {
                yield return null;
                Stand(at, look);   // the game may move you (a menu, a start of shift); keep the view
                times.Add(Time.unscaledDeltaTime * 1000f);
            }
            all.AddRange(times);
            report.AppendLine(Line(name, times));
        }
        report.AppendLine(Line("all", all));
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file)) ?? ".");
        File.WriteAllText(file, report.ToString());
        Debug.Log("FrameBench:\n" + report);
        Application.Quit();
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

    static void Stand(Vector3 at, Vector3 look)
    {
        Camera eye = Camera.main;
        if (eye == null) return;
        Transform body = eye.transform.root;
        var controller = body.GetComponent<CharacterController>();
        if (controller != null) controller.enabled = false;
        body.position = new Vector3(at.x, body.position.y + (at.y - eye.transform.position.y) * 0f, at.z);
        body.rotation = Quaternion.LookRotation(new Vector3(look.x, 0f, look.z));
        eye.transform.localRotation = Quaternion.identity;
        if (controller != null) controller.enabled = true;
    }
}
