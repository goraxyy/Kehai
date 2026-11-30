using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Resolution, full screen and quality (Esc → Settings). Unity's player remembers the
// resolution and the full-screen mode itself; the quality is kept in PlayerPrefs.
//
// Quality is four presets over the project's own pipeline settings, not Unity's quality
// levels: the other level has the GPU Resident Drawer off, so the shelves would cost more to
// draw on "Low" than on "High". High is the project's settings as they are. Medium and Low
// render fewer pixels with less anti-aliasing and a coarser sun shadow, set on the pipeline
// asset in use, in place. Swapping in a different asset (a tuned copy, as this used to) makes
// Unity tear the whole pipeline down and build it again, from inside the settings page's
// drawing: the aisle signs lost their Japanese and stayed that way. The shadows' reach is
// left alone: the walls only stop the room lights where they cast shadows, so shorter
// shadows let light through them. In the editor the asset's own values go back when Play
// stops, so it's never saved changed.
//
// Very High (29 November) draws every pixel of the screen, however many (High stops at about a
// 1440p frame's worth and scales up), and culls fewer tiny far meshes. It's the sharpest the game
// looks and costs the most: the owner's Retina screen is twice High's pixels. It had 4× MSAA on
// top of SMAA for a day: with MSAA the highlight outline can't test against the scene's depth,
// so restock outlines showed through the walls. SMAA alone now, as on High.
//
// Measured walking a real shift (29–30 November, the frame bench, M2, 2880 × 1800): the ambient
// occlusion cost about 4.5 ms, so it's Very High only, the soft shading in corners and under the
// shelves. Pixels do cost: every pixel without it ran 26 fps, Medium's 61% 40 fps. The owner
// chose the balanced High (30 November): its cap of about 1440p, no ambient occlusion. And, the
// same day, a plain stretch up to the screen instead of FSR: FSR's upscale cost about 7 ms on
// the M2 (walking half a shift: 31–32 fps with it, 38 without), for crisper edges.
public static class DisplaySettings
{
    public enum Quality { Low, Medium, High, VeryHigh }   // saved as the number: add only at the end

    public static string Label(Quality quality) => quality == Quality.VeryHigh ? "Very High" : quality.ToString();

    const string QualityKey = "Kehai.Quality";

    // The asset in use and the values it had, captured the first time quality is set.
    static UniversalRenderPipelineAsset asset;
    static float renderScale;
    static int msaa, sunShadow;
    static UpscalingFilterSelection upscaling;
    static float smallMeshes;
    static readonly List<(ScriptableRendererFeature feature, bool active)> occlusion = new List<(ScriptableRendererFeature, bool)>();
    static Vector2Int appliedFor;
    static float appliedScale = -1f;
    // Set while the editor leaves Play: the asset's own values are back, and must stay back (the
    // camera hook kept re-applying the quality for a frame or two, 28 November).
    static bool leaving;

    public static Quality Current { get; private set; } = Quality.High;

    // The frame bench's what-if (29 November): the share of the quality's own scale to draw at.
    // Setting it applies it: Refresh alone only re-applies when the screen or the asset's scale
    // changed, so until 30 November the bench's "half the pixels" never took effect.
    public static float BenchScale
    {
        get => benchScale;
        set { benchScale = value; if (asset != null) Apply(); }
    }
    static float benchScale = 1f;

    // For measuring only: -kehai-small-mesh <percent> culls meshes under that share of the screen
    // whatever the quality (30 November, to find High's value walking a shift).
    static float? smallMeshOverride;
    // For measuring only: -kehai-upscale fsr|linear forces the upscaler whatever the quality.
    static UpscalingFilterSelection? upscaleOverride;

    public static void SetQuality(Quality quality)
    {
        Current = quality;
        PlayerPrefs.SetInt(QualityKey, (int)quality);
        Apply();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Load()
    {
        // Tests, bot shifts and renders keep the project's settings, so their numbers compare.
        if (Application.isBatchMode) return;
        leaving = false;
        string[] args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-kehai-small-mesh");
        if (i >= 0 && i + 1 < args.Length && float.TryParse(args[i + 1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float percent))
            smallMeshOverride = Mathf.Clamp(percent, 0f, 5f);
        int u = System.Array.IndexOf(args, "-kehai-upscale");
        if (u >= 0 && u + 1 < args.Length)
            upscaleOverride = args[u + 1] == "linear" ? UpscalingFilterSelection.Linear : args[u + 1] == "fsr" ? UpscalingFilterSelection.FSR : (UpscalingFilterSelection?)null;
        Current = (Quality)Mathf.Clamp(PlayerPrefs.GetInt(QualityKey, (int)Quality.High), 0, (int)Quality.VeryHigh);
        Apply();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.playModeStateChanged -= PutBack;
        UnityEditor.EditorApplication.playModeStateChanged += PutBack;
#endif
    }

    static void Apply()
    {
        if (leaving) return;
        if (asset == null)
        {
            asset = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (asset == null) return;
            renderScale = asset.renderScale;
            msaa = asset.msaaSampleCount;
            sunShadow = asset.mainLightShadowmapResolution;
            upscaling = asset.upscalingFilter;
            smallMeshes = asset.smallMeshScreenPercentage;
            occlusion.Clear();
            foreach (ScriptableRendererData data in asset.rendererDataList)
                if (data != null)
                    foreach (ScriptableRendererFeature feature in data.rendererFeatures)
                        if (feature is ScreenSpaceAmbientOcclusion) occlusion.Add((feature, feature.isActive));
        }

        bool low = Current == Quality.Low, veryHigh = Current == Quality.VeryHigh;
        bool high = Current == Quality.High || veryHigh;   // High's settings, unless Very High says more
        float scale = renderScale * BenchScale * Mathf.Min(high ? 1f : low ? 0.7f : 0.85f, PixelCapScale(Screen.width, Screen.height, Current));
        appliedFor = new Vector2Int(Screen.width, Screen.height);
        asset.renderScale = scale;
        appliedScale = scale;
        // Drawn smaller than the screen: AMD's FSR scales it up sharper than plain stretching.
        asset.upscalingFilter = scale < 0.99f ? upscaleOverride ?? UpscalerFor(Current) : upscaling;
        asset.msaaSampleCount = high ? msaa : low ? 1 : Mathf.Min(msaa, 2);
        // Meshes smaller than this share of the screen aren't drawn (the GPU Resident Drawer's own
        // test, 28 November): a can or a bottle some 20 m down an aisle, a few pixels, of ~30,000.
        asset.smallMeshScreenPercentage = smallMeshOverride ?? SmallMeshPercent[(int)Current];
        asset.mainLightShadowmapResolution = high ? sunShadow : Mathf.Min(sunShadow, low ? 1024 : 2048);
        foreach (var (feature, active) in occlusion)
            if (feature != null) feature.SetActive(active && AmbientOcclusionFor(Current));
        Debug.Log($"DisplaySettings: {Label(Current)} on {asset.name}, scale {scale:0.00}, ambient occlusion {(AmbientOcclusionFor(Current) ? "on" : "off")} ({occlusion.Count} found)");
    }

    // What the quality was applied to, for the frame bench's report.
    public static string Describe() =>
        asset == null ? "not applied yet" : $"applied to {asset.name}, ambient occlusion features found {occlusion.Count}";

    // How a frame drawn smaller than the screen is scaled up: plainly on High (the owner, 30
    // November: FSR cost about 7 ms there), with AMD's FSR, sharper, on Medium and Low.
    public static UpscalingFilterSelection UpscalerFor(Quality quality) =>
        quality == Quality.High ? UpscalingFilterSelection.Linear : UpscalingFilterSelection.FSR;

    // The soft shading in corners and under the shelves: Very High only (about 4.5 ms on the M2).
    public static bool AmbientOcclusionFor(Quality quality) => quality == Quality.VeryHigh;

    // The most pixels each quality draws a frame (28 November). A Retina screen (2880 × 1688 on
    // the owner's Mac) is 2.3 times a 1080p one, and the frame's GPU time grows with it; past
    // these the game draws fewer pixels and scales up, so High looks like a sharp 1440p and holds
    // its frame rate. 1 when the screen is smaller.
    // Very High has no cap: every pixel of the screen.
    // Very High has no cap: every pixel of the screen.
    public static readonly float[] MaxPixels = { 1.3e6f, 1.9e6f, 2.6e6f, float.PositiveInfinity };   // Low, Medium, High, Very High

    public static readonly float[] SmallMeshPercent = { 1.0f, 0.6f, 0.4f, 0.2f };   // Low, Medium, High, Very High


    public static float PixelCapScale(int width, int height, Quality quality)
    {
        float pixels = Mathf.Max(1f, (float)width * height);
        return Mathf.Min(1f, Mathf.Sqrt(MaxPixels[(int)quality] / pixels));
    }

    // Again when the window or screen size changes (ScreenExtras asks each frame; cheap).
    public static void Refresh()
    {
        if (Application.isBatchMode) return;
        // The pipeline may not have existed yet when quality was first set, before the first scene.
        // And when something else (entering Play in the editor, a scene's load) put the asset's own
        // scale back.
        if (asset == null || appliedFor.x != Screen.width || appliedFor.y != Screen.height ||
            !Mathf.Approximately(asset.renderScale, appliedScale)) Apply();
    }

#if UNITY_EDITOR
    // The asset's own values go back before the editor could save it.
    static void PutBack(UnityEditor.PlayModeStateChange change)
    {
        if (change != UnityEditor.PlayModeStateChange.ExitingPlayMode || asset == null) return;
        leaving = true;
        asset.renderScale = renderScale;
        asset.msaaSampleCount = msaa;
        asset.mainLightShadowmapResolution = sunShadow;
        asset.upscalingFilter = upscaling;
        asset.smallMeshScreenPercentage = smallMeshes;
        foreach (var (feature, active) in occlusion) if (feature != null) feature.SetActive(active);
        asset = null;
    }
#endif

    // ---- the screen ---------------------------------------------------------------------------

    // The sizes the screen offers, smallest first, each once.
    public static List<Vector2Int> Resolutions()
    {
        var sizes = new List<Vector2Int>();
        foreach (Resolution r in Screen.resolutions)
        {
            var size = new Vector2Int(r.width, r.height);
            if (!sizes.Contains(size)) sizes.Add(size);
        }
        var now = new Vector2Int(Screen.width, Screen.height);
        if (!sizes.Contains(now)) sizes.Add(now);
        sizes.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        return sizes;
    }

    public static Vector2Int Resolution => new Vector2Int(Screen.width, Screen.height);

    public static void SetResolution(Vector2Int size) => Screen.SetResolution(size.x, size.y, Screen.fullScreenMode);

    public static bool FullScreen
    {
        get => Screen.fullScreenMode != FullScreenMode.Windowed;
        set => Screen.fullScreenMode = value ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
    }
}
