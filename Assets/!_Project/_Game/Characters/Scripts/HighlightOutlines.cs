using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

// The highlight outline, drawn on the screen (28 November). It replaced the inverted-hull shells,
// which stood out from thin boards and split at sharp corners: the highlighted renderers are
// drawn into a mask (what shows, and the whole shape), and a line of even width is drawn just
// outside what shows but never inside the whole shape, so stock in front of a shelf gets no ring
// of its own and a thing behind a wall gets no line. It follows
// any shape exactly, costs nothing while nothing is highlighted, and needs no renderer asset
// change: the pass is added to the player's camera from code each frame something is lit.
//
// Only what can show is drawn (29 November). A shelf unit that isn't full lights up to say it
// needs restocking, so as shoppers take stock more and more units are lit for good, and every
// renderer of every lit unit was drawn into the mask twice a frame wherever it was: the owner's
// game fell from 20 to 6 fps once a shopper took something, and stayed there. Now a renderer is
// drawn only if its bounds are in the camera's view and within MaxDistance, and each renderer's
// mesh is looked up once. And it's drawn as its mesh (DrawMesh), not as the renderer
// (DrawRenderer): drawing a renderer the GPU Resident Drawer owns took about 3 ms of the main
// thread and 2 of the render thread apiece, measured in the built game (36 pieces: 8 fps). Only a
// skinned mesh (a shopper, Karen) or one in a static batch is still drawn as the renderer.
public static class HighlightOutlines
{
    static readonly HashSet<OutlineHighlight> shown = new HashSet<OutlineHighlight>();
    static OutlinePass pass;
    static Material material;

    // The line's width at 1080 lines; it scales with the screen.
    public const float PixelsAt1080 = 3f;

    // Farther than this, nothing is outlined: a line a few pixels long, behind a shelf or two.
    public const float MaxDistance = 30f;

    public static bool Any => shown.Count > 0;
    // How many outlines are lit (a shelf unit that needs restocking, what you look at).
    public static int Lit => shown.Count;
    // The frame bench switches the outlines off to see what they cost.
    public static bool Suspended { get; set; }
    // Renderers drawn into the mask last frame, for the frame log.
    public static int Drawn => drawList.Count;
    public static bool IsShown(OutlineHighlight outline) => shown.Contains(outline);

    public static void Show(OutlineHighlight outline) { if (outline != null) shown.Add(outline); }
    public static void Hide(OutlineHighlight outline) => shown.Remove(outline);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset()
    {
        shown.Clear();
        meshes.Clear();
        Suspended = false;
        RenderPipelineManager.beginCameraRendering -= BeforeCamera;
        RenderPipelineManager.beginCameraRendering += BeforeCamera;
    }

    static void BeforeCamera(ScriptableRenderContext context, Camera camera)
    {
        if (Suspended || shown.Count == 0 || camera.cameraType != CameraType.Game || camera != Camera.main) return;
        if (!camera.TryGetComponent(out UniversalAdditionalCameraData data) || data.scriptableRenderer == null) return;
        if (material == null)
        {
            Shader shader = Resources.Load<Shader>("KehaiHighlightOutline");
            if (shader == null || !shader.isSupported) return;
            material = CoreUtils.CreateEngineMaterial(shader);
        }
        pass ??= new OutlinePass();
        data.scriptableRenderer.EnqueuePass(pass);
    }

    // What the pass draws this frame: each shown outline's live renderers, by colour.
    static readonly List<(Renderer renderer, Mesh mesh, int submeshes, Color colour)> drawList = new List<(Renderer, Mesh, int, Color)>();

    static readonly Plane[] planes = new Plane[6];
    static readonly Dictionary<Renderer, (Mesh mesh, int submeshes)> meshes = new Dictionary<Renderer, (Mesh, int)>();

    static void Collect(Camera camera)
    {
        drawList.Clear();
        shown.RemoveWhere(o => o == null);
        if (shown.Count == 0 || camera == null) return;
        GeometryUtility.CalculateFrustumPlanes(camera, planes);
        Vector3 eye = camera.transform.position;
        foreach (OutlineHighlight outline in shown)
            foreach (Renderer r in outline.Targets)
            {
                if (r == null || !r.enabled || r.forceRenderingOff || !r.gameObject.activeInHierarchy) continue;
                if (!CanShow(r.bounds, eye, planes)) continue;
                var (mesh, submeshes) = MeshOf(r);
                if (submeshes > 0) drawList.Add((r, mesh, submeshes, outline.outlineColor));
            }
    }

    // For measuring only: -kehai-outline-unculled draws every lit renderer, as before 29 November.
    static readonly bool unculled = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-kehai-outline-unculled") >= 0;

    // In view and near enough to be seen outlined.
    public static bool CanShow(Bounds bounds, Vector3 eye, Plane[] frustum) => unculled ||
        (bounds.ClosestPoint(eye) - eye).sqrMagnitude <= MaxDistance * MaxDistance && GeometryUtility.TestPlanesAABB(frustum, bounds);

    // The mesh to draw for a renderer (null: draw the renderer itself) and its submesh count.
    static (Mesh mesh, int submeshes) MeshOf(Renderer r)
    {
        if (meshes.TryGetValue(r, out var known)) return known;
        (Mesh, int) found = r is SkinnedMeshRenderer s ? (null, s.sharedMesh != null ? s.sharedMesh.subMeshCount : 0)
            : r.TryGetComponent(out MeshFilter f) && f.sharedMesh != null ? (r.isPartOfStaticBatch ? null : f.sharedMesh, f.sharedMesh.subMeshCount)
            : (null, 0);
        if (meshes.Count > 20000) meshes.Clear();   // a store reload leaves the old ones
        meshes[r] = found;
        return found;
    }

    sealed class MaskData
    {
        public List<(Renderer renderer, Mesh mesh, int submeshes, Color colour)> renderers;
        public Material material;
    }

    sealed class LineData
    {
        public TextureHandle mask;
        public Material material;
    }

    sealed class OutlinePass : ScriptableRenderPass
    {
        static readonly int ColourId = Shader.PropertyToID("_OutlineColor");
        static readonly int PixelsId = Shader.PropertyToID("_OutlinePixels");
        static readonly int TexelId = Shader.PropertyToID("_MaskTexel");

        public OutlinePass()
        {
            renderPassEvent = RenderPassEvent.AfterRenderingTransparents;
            requiresIntermediateTexture = true;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            var resources = frameData.Get<UniversalResourceData>();
            var cameraData = frameData.Get<UniversalCameraData>();
            Collect(cameraData.camera);
            if (drawList.Count == 0 || material == null) return;
            if (resources.isActiveTargetBackBuffer) return;

            RenderTextureDescriptor desc = cameraData.cameraTargetDescriptor;
            // The mask tests against the scene's depth, so what stands in front of the thing hides
            // its line; with MSAA the depth can't be shared, and the line shows through instead.
            bool depthTest = desc.msaaSamples <= 1;
            desc.graphicsFormat = GraphicsFormat.R8G8_UNorm;   // red: what shows; green: the whole shape
            desc.depthStencilFormat = GraphicsFormat.None;
            desc.msaaSamples = 1;
            TextureHandle mask = UniversalRenderer.CreateRenderGraphTexture(renderGraph, desc, "Highlight mask", true);

            using (var builder = renderGraph.AddRasterRenderPass<MaskData>("Highlight mask", out var data))
            {
                builder.SetRenderAttachment(mask, 0, AccessFlags.Write);
                if (depthTest) builder.SetRenderAttachmentDepth(resources.activeDepthTexture, AccessFlags.Read);
                builder.AllowPassCulling(false);
                data.renderers = drawList;
                data.material = material;
                builder.SetRenderFunc((MaskData d, RasterGraphContext ctx) =>
                {
                    foreach (var (renderer, mesh, submeshes, _) in d.renderers)
                    {
                        if (renderer == null) continue;
                        Matrix4x4 at = renderer.localToWorldMatrix;
                        for (int i = 0; i < submeshes; i++)
                        {
                            if (mesh != null)
                            {
                                ctx.cmd.DrawMesh(mesh, at, d.material, i, 0);   // what shows
                                ctx.cmd.DrawMesh(mesh, at, d.material, i, 2);   // the whole shape
                            }
                            else
                            {
                                ctx.cmd.DrawRenderer(renderer, d.material, i, 0);
                                ctx.cmd.DrawRenderer(renderer, d.material, i, 2);
                            }
                        }
                    }
                });
            }

            // One colour per frame: the first shown outline's (they are all the store's yellow).
            material.SetColor(ColourId, drawList[0].colour);
            material.SetFloat(PixelsId, Mathf.Max(2f, PixelsAt1080 * desc.height / 1080f));
            material.SetVector(TexelId, new Vector4(1f / Mathf.Max(1, desc.width), 1f / Mathf.Max(1, desc.height), 0f, 0f));

            using (var builder = renderGraph.AddRasterRenderPass<LineData>("Highlight outline", out var data))
            {
                builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.ReadWrite);
                builder.UseTexture(mask, AccessFlags.Read);
                builder.AllowPassCulling(false);
                data.mask = mask;
                data.material = material;
                builder.SetRenderFunc((LineData d, RasterGraphContext ctx) =>
                    Blitter.BlitTexture(ctx.cmd, d.mask, new Vector4(1f, 1f, 0f, 0f), d.material, 1));
            }
        }
    }
}
