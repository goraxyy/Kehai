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
// Drawing meshes cost the same, about 3 ms a piece, so an outline set to BoundingBox (the shelf
// units' restock outline: their boards are 2 cm thin) is drawn as one box round the whole unit, as
// the setting says, not as the dozen boards, uprights and price tags it's made of.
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
        boxes.Clear();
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
    // A renderer to draw as itself (mesh null), or a mesh at a place (the renderer's own, or a box).
    struct Piece
    {
        public Renderer renderer;
        public Mesh mesh;
        public Matrix4x4 at;
        public int submeshes;
    }
    static readonly List<Piece> drawList = new List<Piece>();
    static Color firstColour;

    // How long the outline took last frame, for the frame log: collecting and recording the pass.
    public static double RecordMs { get; private set; }
    public static double DrawMs { get; private set; }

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
        {
            if (drawList.Count == 0) firstColour = outline.outlineColor;
            if (outline.shape == OutlineHighlight.OutlineShape.BoundingBox && BoxOf(outline, out Matrix4x4 box))
            {
                if (CanShow(WorldBounds(box), eye, planes)) drawList.Add(new Piece { mesh = Box, at = box, submeshes = 1 });
                continue;
            }
            foreach (Renderer r in outline.Targets)
            {
                if (r == null || !r.enabled || r.forceRenderingOff || !r.gameObject.activeInHierarchy) continue;
                if (!CanShow(r.bounds, eye, planes)) continue;
                var (mesh, submeshes) = MeshOf(r);
                if (submeshes > 0) drawList.Add(new Piece { renderer = r, mesh = mesh, at = r.localToWorldMatrix, submeshes = submeshes });
            }
        }
    }

    // ---- the bounding box ----

    static readonly Dictionary<OutlineHighlight, Matrix4x4> boxes = new Dictionary<OutlineHighlight, Matrix4x4>();
    static Mesh box;

    // A unit cube (only its positions matter to the mask).
    static Mesh Box
    {
        get
        {
            if (box != null) return box;
            box = new Mesh { name = "Highlight box", hideFlags = HideFlags.HideAndDontSave };
            var v = new Vector3[8];
            for (int i = 0; i < 8; i++) v[i] = new Vector3((i & 1) - 0.5f, ((i >> 1) & 1) - 0.5f, ((i >> 2) & 1) - 0.5f);
            box.vertices = v;
            box.triangles = new[] { 0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6, 0, 1, 4, 1, 5, 4, 2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5 };
            box.RecalculateBounds();
            return box;
        }
    }

    // The box round an outline's renderers, in its own space (worked out once: shelf units don't
    // change shape), placed in the world. False if it has no renderers.
    public static bool BoxOf(OutlineHighlight outline, out Matrix4x4 world)
    {
        world = Matrix4x4.identity;
        if (!boxes.TryGetValue(outline, out Matrix4x4 local))
        {
            Matrix4x4 toLocal = outline.transform.worldToLocalMatrix;
            bool any = false;
            Bounds b = default;
            foreach (Renderer r in outline.Targets)
            {
                if (r == null) continue;
                Bounds own = r.localBounds;
                Matrix4x4 m = toLocal * r.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = own.center + Vector3.Scale(own.extents, new Vector3((i & 1) * 2 - 1, ((i >> 1) & 1) * 2 - 1, ((i >> 2) & 1) * 2 - 1));
                    Vector3 p = m.MultiplyPoint3x4(corner);
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                    else b.Encapsulate(p);
                }
            }
            local = any ? Matrix4x4.TRS(b.center, Quaternion.identity, Vector3.Max(b.size, Vector3.one * 0.01f)) : Matrix4x4.zero;
            if (boxes.Count > 5000) boxes.Clear();
            boxes[outline] = local;
        }
        if (local == Matrix4x4.zero) return false;
        world = outline.transform.localToWorldMatrix * local;
        return true;
    }

    // The world-space bounds of a unit cube placed by `m`.
    public static Bounds WorldBounds(Matrix4x4 m)
    {
        Vector3 c = m.MultiplyPoint3x4(Vector3.zero);
        Vector3 e = new Vector3(
            Mathf.Abs(m.m00) + Mathf.Abs(m.m01) + Mathf.Abs(m.m02),
            Mathf.Abs(m.m10) + Mathf.Abs(m.m11) + Mathf.Abs(m.m12),
            Mathf.Abs(m.m20) + Mathf.Abs(m.m21) + Mathf.Abs(m.m22)) * 0.5f;
        return new Bounds(c, e * 2f);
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
        public List<Piece> renderers;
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
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var resources = frameData.Get<UniversalResourceData>();
            var cameraData = frameData.Get<UniversalCameraData>();
            Collect(cameraData.camera);
            RecordMs = clock.Elapsed.TotalMilliseconds;
            DrawMs = 0;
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
                    var drawClock = System.Diagnostics.Stopwatch.StartNew();
                    foreach (Piece piece in d.renderers)
                    {
                        for (int i = 0; i < piece.submeshes; i++)
                        {
                            if (piece.mesh != null)
                            {
                                ctx.cmd.DrawMesh(piece.mesh, piece.at, d.material, i, 0);   // what shows
                                ctx.cmd.DrawMesh(piece.mesh, piece.at, d.material, i, 2);   // the whole shape
                            }
                            else if (piece.renderer != null)
                            {
                                ctx.cmd.DrawRenderer(piece.renderer, d.material, i, 0);
                                ctx.cmd.DrawRenderer(piece.renderer, d.material, i, 2);
                            }
                        }
                    }
                    DrawMs = drawClock.Elapsed.TotalMilliseconds;
                });
            }

            // One colour per frame: the first shown outline's (they are all the store's yellow).
            material.SetColor(ColourId, firstColour);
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
