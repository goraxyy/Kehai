using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Profiling;
using UnityEngine;

// A frame-rate log while someone plays (29 November): started with
//   -kehai-frame-log <file>
// it writes one line a second: the frames' median and worst time, how long the main thread,
// the render thread and the GPU took (from Unity's frame timing, where the platform reports
// it), and what was going on (quality, the webcam, shoppers, a highlight, paused, memory,
// garbage collections, where you were). The frame bench stands still in an empty store and
// read 90 fps where the owner, playing, saw 6: this is to find what's different in real play.
// Inert without the flag; nothing leaves the computer.
public sealed class FrameLog : MonoBehaviour
{
    string file;
    readonly List<float> frames = new List<float>();
    readonly FrameTiming[] timing = new FrameTiming[1];
    double cpuMain, cpuRender, gpu;
    int timed;
    float since;
    int gcAt;
    ProfilerRecorder systemMemory;
    StreamWriter writer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void OnLoad()
    {
        string[] args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-kehai-frame-log");
        if (i < 0 || i + 1 >= args.Length || FindAnyObjectByType<FrameLog>() != null) return;
        var go = new GameObject("~FrameLog");
        DontDestroyOnLoad(go);
        go.AddComponent<FrameLog>().file = args[i + 1];
    }

    void Start()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file)) ?? ".");
        writer = new StreamWriter(file, false, Encoding.UTF8) { AutoFlush = true };
        writer.WriteLine($"Kehai frame log  {BuildStamp.Line}");
        writer.WriteLine($"screen {Screen.width}x{Screen.height}  {SystemInfo.graphicsDeviceName}  {SystemInfo.systemMemorySize} MB  frame timing {(FrameTimingManager.IsFeatureEnabled() ? "on" : "off")}");
        writer.WriteLine("time  frames  median  worst | main  render  gpu (ms) | quality scale | webcam cam-fps | shoppers lit drawn outline-ms paused | memory MB  gc | where");
        systemMemory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "System Used Memory");
        gcAt = System.GC.CollectionCount(0);
    }

    void OnDestroy()
    {
        systemMemory.Dispose();
        writer?.Dispose();
        writer = null;
    }

    void Update()
    {
        if (writer == null) return;
        float dt = Time.unscaledDeltaTime;
        frames.Add(dt * 1000f);
        since += dt;

        FrameTimingManager.CaptureFrameTimings();
        if (FrameTimingManager.GetLatestTimings(1, timing) > 0)
        {
            cpuMain += timing[0].cpuMainThreadFrameTime;
            cpuRender += timing[0].cpuRenderThreadFrameTime;
            gpu += timing[0].gpuFrameTime;
            timed++;
        }

        if (since < 1f) return;
        writer.WriteLine(Line());
        frames.Clear();
        since = 0f;
        cpuMain = cpuRender = gpu = 0;
        timed = 0;
    }

    string Line()
    {
        var sorted = frames.OrderBy(x => x).ToList();
        float median = sorted[sorted.Count / 2], worst = sorted[sorted.Count - 1];
        string Avg(double total) => timed > 0 ? (total / timed).ToString("0.0") : "-";
        var urp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
        var blink = Kehai.Blink.BlinkTracker.Instance;
        string webcam = blink == null ? "none" : blink.WebcamLive ? "live" : blink.WebcamListening ? "waiting" : "off";
        int gc = System.GC.CollectionCount(0);
        int gcs = gc - gcAt;
        gcAt = gc;
        Camera eye = Camera.main;
        string where = eye != null ? $"{eye.transform.position.x:0},{eye.transform.position.z:0} facing {eye.transform.eulerAngles.y:0}" : "no camera";
        long memory = systemMemory.Valid ? systemMemory.LastValue / 1048576 : -1;
        return $"{Time.realtimeSinceStartup,6:0} {frames.Count,4} {median,6:0.0} {worst,6:0.0} | {Avg(cpuMain),5} {Avg(cpuRender),6} {Avg(gpu),5} | " +
               $"{DisplaySettings.Label(DisplaySettings.Current)} {(urp != null ? urp.renderScale : 0f):0.00} | {webcam} {(blink != null ? blink.SidecarFps : 0f):0} | " +
               $"{CustomerSpawner.InStore} {HighlightOutlines.Lit} {HighlightOutlines.Drawn} {HighlightOutlines.RecordMs:0.0}/{HighlightOutlines.DrawMs:0.0} {(GamePause.Paused ? "yes" : "no")} | {memory} {gcs} | {where}";
    }
}
