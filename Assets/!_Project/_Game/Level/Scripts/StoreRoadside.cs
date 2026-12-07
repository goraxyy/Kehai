using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Codex's roadside art on the full store (the full-store art plan, M1, 30 November): Codex's 57
// product models stand in for the game's looks on every shelf and in your hands, and Codex's
// gondola goes onto each of the store's double-sided gondolas (tall and low) in place of the
// game's own look. Any other fixture model Codex has made a module for (M2: Prefabs/Modules/<model>,
// modelled in the fixture's own frame) goes onto every fixture of that model; moving parts (a
// chiller's doors) keep the game's look. Everything that plays stays the game's: the slots, the items, the colliders,
// the doors, the lamps, her map, the saves. As in the mini store (MiniStoreRoadside), the art only
// changes how things look.
//
// Codex made the art for the mini store, which is the whole store at half the distance with the
// furniture at full size. So:
//   - a gondola's art is placed the way the mini store places it on the same model: centred on
//     the fixture's footprint, turned from the model's own rotation as the mini store turns it;
//   - the art's lighting (an indirect-light map and reflections laid over the mini store, which
//     Codex's shader reads by position) is read through a half-size frame: a point in the store
//     reads the matching point in the mini store.
// With Codex's building (M3: Prefabs/Building, docs/agents/art/M3_BRIEF.md) the full store gets its
// own look and light instead:
//   - the building stands at its own metres, and the store's walls, floors, ceilings and storefront
//     (StoreShell) stop drawing; their colliders stay;
//   - when the building carries the full store's light (RoadsideStoreLight: a bake and two
//     reflections over a 160 m square), the building, the gondolas, the modules and the products are
//     lit by it, through copies of their materials (the mini store keeps its own), and each lamp
//     dims what's around it, room by room, as in the mini store.
// The art is private (Assets/KehaiRoadsideArt, never in git). In the editor it's read from its
// folder; a player has it only when built with -kehai-art roadside (RoadsideArt). Without the art,
// in batch runs, in the mini store sandbox, or with -kehai-no-art, nothing here does anything.
public sealed class StoreRoadside : MonoBehaviour
{
    public const string RootName = "Roadside art (full store)";
    public const string NoArtArg = "-kehai-no-art";

    // The store's middle, as the mini store maps it (MiniStore.StoreCentre), and its scale.
    public static readonly Vector3 StoreCentre = new Vector3(47.5f, 0f, -150f);
    public const float HalfSize = 0.5f;

    // The gondola models Codex's two plain variants fit, and how the mini store turns each from the
    // store's own rotation (MiniStore.Place: tall 0°, low 90°), with the copy it takes that rotation from.
    public static readonly (string model, string template, float turn, float height)[] Gondolas =
    {
        ("Shelf_Double_Sided_Tall", "Shelf_Double_Sided_Tall_10", 0f, 2.01f),
        ("Shelf_Double_Sided_Low", "Shelf_Double_Sided_Low_01", 90f, 1.26f),
    };

    // The full store's light (M3): a 160 m square centred here (M3_BRIEF.md, step 8), and the
    // per-lamp power field laid over it.
    public const string BuildingPrefab = "Building";
    public static readonly Vector3 FieldCentre = new Vector3(50f, 0f, -120f);
    public const float FieldSize = 160f;
    public const int FieldResolution = 192;
    const float ShaderSpan = 94f;   // Codex's shader reads its maps over ±47 of its frame

    public static StoreRoadside Instance { get; private set; }
    public int Dressed { get; private set; }
    public int Modules { get; private set; }
    public int Skipped { get; private set; }
    public bool BuildingShown { get; private set; }
    public int Hidden { get; private set; }
    public static bool StoreLit => storeLight != null;
    static Texture2D power;
    static RoadsideStoreLight storeLight;
    static readonly Dictionary<Material, Material> copies = new Dictionary<Material, Material>();
    Light[] lamps;
    int[] nearest;
    byte[] outside, previous, pixels;
    Texture2D field;

    static bool Wanted
    {
        get
        {
            if (Application.isBatchMode || !Edition.ShowUI) return false;
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), NoArtArg) >= 0) return false;
#if UNITY_EDITOR
            if (UnityEditor.SessionState.GetBool(Kehai.Sandbox.MiniStore.SessionKey, false)) return false;
#endif
            return RoadsideArt.Has;
        }
    }

    // Before the first scene, so the shelves draw Codex's products from their first frame.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Early()
    {
        if (!Wanted) return;
        GameObject building = RoadsideArt.Load(BuildingPrefab);
        RoadsideStoreLight light = building != null ? building.GetComponent<RoadsideStoreLight>() : null;
        storeLight = light != null && light.Complete ? light : null;
        copies.Clear();
        ProductLook.SetVisualLayer(Resolve, ShelfPresentation);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Late()
    {
        if (!Wanted || Instance != null) return;
        if (!FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(t => IsFixture(t, Gondolas[0].model))) return;   // not the store
        new GameObject(RootName).AddComponent<StoreRoadside>();
    }

    static ProductLook.Look Resolve(string id, ProductLook.Look original)
    {
        GameObject visual = RoadsideArt.Load("Products/" + id);
        if (visual == null) return original;   // the 23 Codex didn't model keep the game's look
        var filter = visual.GetComponent<MeshFilter>();
        var renderer = visual.GetComponent<MeshRenderer>();
        if (filter == null || filter.sharedMesh == null || renderer == null) return original;
        return new ProductLook.Look(filter.sharedMesh, Lit(renderer.sharedMaterials), original.Mass);
    }

    // The art's materials as the full store lights them (M3), or as they are.
    static Material[] Lit(Material[] materials) =>
        storeLight == null ? materials : StoreMaterials(materials, storeLight.irradiance, storeLight.shopReflection, storeLight.roadReflection, copies);

    // Copies of the art's materials with the full store's light, one copy per material: the assets
    // (and the mini store, which shares them) keep their own.
    public static Material[] StoreMaterials(Material[] materials, Texture irradiance, Texture shop, Texture road, Dictionary<Material, Material> made)
    {
        var lit = new Material[materials.Length];
        for (int i = 0; i < materials.Length; i++)
        {
            Material m = materials[i];
            if (m == null || !m.HasProperty("_Irradiance")) { lit[i] = m; continue; }
            if (!made.TryGetValue(m, out Material copy))
            {
                copy = new Material(m) { name = m.name + " (full store)" };
                copy.SetTexture("_Irradiance", irradiance);
                copy.SetTexture("_ShopReflection", shop);
                copy.SetTexture("_RoadReflection", road);
                made[m] = copy;
            }
            lit[i] = copy;
        }
        return lit;
    }

    // Shelf stock takes light and shadow but casts none (the fixtures cast), as everywhere else.
    static void ShelfPresentation(MeshRenderer renderer) =>
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

    void Awake() => Instance = this;

    IEnumerator Start()
    {
        yield return null;   // after the store has placed and woken its fixtures
        Building();
        Dress();
        DressModules();
        Lighting();
        PowerSystem.PowerChanged += Mains;
        Debug.Log($"StoreRoadside: Codex's gondola on {Dressed} shelves ({Skipped} skipped), Codex's modules on {Modules} fixtures; Codex's products on the shelves" +
            (BuildingShown ? $"; Codex's building ({Hidden} of the store's own pieces hidden), lit by {(StoreLit ? $"the full store's light and {lamps?.Length ?? 0} lamps" : "the mini store's light")}" : ""));
    }

    void LateUpdate()
    {
        if (field != null) Refresh(false);
    }

    void OnDestroy()
    {
        PowerSystem.PowerChanged -= Mains;
        if (Instance == this) Instance = null;
        Shader.SetGlobalFloat("_MarketPowerBound", 0f);
        Shader.SetGlobalFloat("_MarketFrame", 0f);
        if (field != null) Destroy(field);
    }

    // ---- the building (M3) ----

    void Building()
    {
        GameObject prefab = RoadsideArt.Load(BuildingPrefab);
        if (prefab == null) return;
        // Modelled at the store's own metres: under this root, which stands at the origin.
        GameObject building = Instantiate(prefab, transform);
        building.name = "Codex building";
        if (storeLight == null) Debug.LogWarning("StoreRoadside: Codex's building has no full-store light yet; it's lit with the mini store's");
        foreach (Renderer r in building.GetComponentsInChildren<Renderer>(true)) r.sharedMaterials = Lit(r.sharedMaterials);
        foreach (Renderer own in StoreShell.Renderers())
        {
            own.forceRenderingOff = true;
            Hidden++;
        }
        BuildingShown = true;
    }

    // ---- the gondolas ----

    void Dress()
    {
        GameObject art = RoadsideArt.Load("Art");
        if (art == null) return;
        var fixtures = FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.InstanceID);
        foreach (var (model, template, turn, height) in Gondolas)
        {
            MeshFilter variant = Variant(art, height);
            Transform model0 = fixtures.FirstOrDefault(t => t.name == template);
            if (variant == null || model0 == null) { Debug.LogWarning($"StoreRoadside: no art or no {template} for {model}"); continue; }
            Quaternion relative = Relative(turn, model0.rotation, variant.transform.rotation);
            Mesh mesh = variant.sharedMesh;
            Material[] materials = variant.GetComponent<MeshRenderer>().sharedMaterials;
            foreach (Transform fixture in fixtures.Where(t => IsFixture(t, model)))
            {
                Bounds footprint = Footprint(fixture);
                if (!Fits(footprint, mesh.bounds.size, fixture.rotation * relative))
                {
                    Skipped++;
                    continue;
                }
                // Under this root (scale 1), not the fixture: a scaled fixture would scale the art.
                var piece = new GameObject("Codex " + model + " on " + fixture.name);
                piece.transform.SetParent(transform, false);
                Pose(fixture, footprint, relative, mesh.bounds, out Vector3 at, out Quaternion rot);
                piece.transform.SetPositionAndRotation(at, rot);
                piece.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = piece.AddComponent<MeshRenderer>();
                r.sharedMaterials = Lit(materials);
                foreach (Renderer own in fixture.GetComponentsInChildren<Renderer>(true))
                    if (own != r) own.forceRenderingOff = true;
                Dressed++;
            }
        }
    }

    // ---- the other fixtures (M2) ----

    void DressModules()
    {
        var byModel = FindObjectsByType<ShelfUnit>(FindObjectsInactive.Exclude, FindObjectsSortMode.InstanceID)
            .GroupBy(u => Model(u.name)).Where(g => !Gondolas.Any(x => x.model == g.Key));
        foreach (var group in byModel)
        {
            GameObject module = RoadsideArt.Load("Modules/" + group.Key);
            var filter = module != null ? module.GetComponent<MeshFilter>() : null;
            var look = module != null ? module.GetComponent<MeshRenderer>() : null;
            if (filter == null || filter.sharedMesh == null || look == null) continue;
            foreach (ShelfUnit unit in group)
            {
                Transform fixture = unit.transform;
                var piece = new GameObject("Codex " + group.Key + " on " + fixture.name);
                piece.transform.SetParent(transform, false);
                ModulePose(fixture, out Vector3 at, out Quaternion rot, out Vector3 scale);
                piece.transform.SetPositionAndRotation(at, rot);
                piece.transform.localScale = scale;
                piece.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                var r = piece.AddComponent<MeshRenderer>();
                r.sharedMaterials = Lit(look.sharedMaterials);
                foreach (Renderer own in fixture.GetComponentsInChildren<Renderer>(true))
                    if (own != r && !Moves(own.transform, fixture)) own.forceRenderingOff = true;
                Modules++;
            }
        }
    }

    // A module is modelled in its fixture's frame: it stands exactly where the fixture does.
    public static void ModulePose(Transform fixture, out Vector3 at, out Quaternion rot, out Vector3 scale)
    {
        at = fixture.position;
        rot = fixture.rotation;
        scale = fixture.lossyScale;
    }

    // A part that moves (a chiller's door, a hinged leaf) keeps the game's look: the module is the body.
    public static bool Moves(Transform part, Transform fixture)
    {
        for (Transform t = part; t != null && t != fixture.parent; t = t.parent)
            if (t.GetComponent<FurnitureDoor>() != null || t.GetComponent<HingeDoor>() != null) return true;
        foreach (FurnitureDoor door in fixture.GetComponentsInChildren<FurnitureDoor>(true))
            if (door.assembly != null && part.IsChildOf(door.assembly)) return true;
        return false;
    }

    // A fixture's model: its name without its copy number (Retail_Chiller_07 → Retail_Chiller).
    public static string Model(string name) => System.Text.RegularExpressions.Regex.Replace(name, @"(_\d+|\s*\(\d+\))+$", "");

    // One of the store's gondolas of this model, not a part inside one.
    public static bool IsFixture(Transform t, string model) =>
        t.name.StartsWith(model) && (t.parent == null || !t.parent.name.StartsWith(model)) && t.GetComponentInChildren<Renderer>(true) != null;

    // Codex's plain variant of this height: the 4 m gondola with the fewest materials (no overhead sign).
    public static MeshFilter Variant(GameObject art, float height) =>
        art.GetComponentsInChildren<MeshFilter>(true)
            .Where(f => f.name.StartsWith("Bay_") && f.sharedMesh != null && Mathf.Abs(f.sharedMesh.bounds.size.y - height) < 0.2f)
            .OrderBy(f => f.GetComponent<MeshRenderer>() != null ? f.GetComponent<MeshRenderer>().sharedMaterials.Length : 99)
            .FirstOrDefault();

    // The art's turn relative to a gondola: in the mini store the art stands as it is in Codex's
    // file (`art`), on a copy of the model turned `turn` from the store's own rotation (`model`).
    public static Quaternion Relative(float turn, Quaternion model, Quaternion art) =>
        Quaternion.Inverse(Quaternion.Euler(0f, turn, 0f) * model) * art;

    // Where the art goes on a gondola: its middle over the footprint's middle, standing on the
    // gondola's floor.
    public static void Pose(Transform fixture, Bounds footprint, Quaternion relative, Bounds mesh, out Vector3 at, out Quaternion rot)
    {
        rot = fixture.rotation * relative;
        Vector3 centre = new Vector3(footprint.center.x, fixture.position.y + mesh.size.y * 0.5f, footprint.center.z);
        at = centre - rot * mesh.center;
    }

    // The art matches the gondola's size, turned as it will stand: within 25 cm each way.
    public static bool Fits(Bounds footprint, Vector3 meshSize, Quaternion rot)
    {
        Vector3 x = rot * new Vector3(meshSize.x, 0f, 0f), z = rot * new Vector3(0f, 0f, meshSize.z);
        float w = Mathf.Abs(x.x) + Mathf.Abs(z.x), d = Mathf.Abs(x.z) + Mathf.Abs(z.z);
        return Mathf.Abs(footprint.size.x - w) < 0.25f && Mathf.Abs(footprint.size.z - d) < 0.25f;
    }

    public static Bounds Footprint(Transform t)
    {
        var renderers = t.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Bounds(t.position, Vector3.zero);
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        return b;
    }

    // ---- the art's light ----

    // A point in the store, as the matching point of the mini store Codex lit (heights unchanged).
    public static Matrix4x4 HalfFrame =>
        Matrix4x4.Scale(new Vector3(HalfSize, 1f, HalfSize)) * Matrix4x4.Translate(-StoreCentre);

    // A point in the store, as the full store's light reads it (M3): the 160 m square onto the
    // shader's ±47, heights unchanged, nothing turned.
    public static Matrix4x4 StoreLightFrame =>
        Matrix4x4.Scale(new Vector3(ShaderSpan / FieldSize, 1f, ShaderSpan / FieldSize)) * Matrix4x4.Translate(-FieldCentre);

    // Where the shader reads a point's maps (0–1 each way), in a frame like the two above.
    public static Vector2 MapUV(Matrix4x4 frame, Vector3 world)
    {
        Vector3 local = frame.MultiplyPoint3x4(world);
        return new Vector2(local.x / ShaderSpan + .5f, local.z / ShaderSpan + .5f);
    }

    // The middle of a texel of the power field, in the store.
    public static Vector3 FieldPoint(int x, int y, int resolution) =>
        FieldCentre + new Vector3(((x + .5f) / resolution - .5f) * FieldSize, 0f, ((y + .5f) / resolution - .5f) * FieldSize);

    // Which lamps can light a place: those of its own room (StoreShell.Rooms, on the walls).
    // Outside the rooms (the street, the car park, the alleys, the yard, the pavement under the
    // canopy) is one space; the walled backstreet is a room of its own, though open to the sky.
    public const string OutsideGroup = "Outside";
    public static string LightGroup(Vector3 p) => StoreShell.RoomAt(p)?.name ?? OutsideGroup;
    public static bool Outdoors(Vector3 p) => StoreShell.RoomAt(p)?.outdoors ?? true;

    // Each texel's lamp (the nearest of its room's, or of all if its room has none; −1 without
    // lamps) and whether it's outdoors (255), where the shader takes the road's reflection.
    public static void LampField(IList<Vector3> lampsAt, int resolution, out int[] nearestLamp, out byte[] outdoors)
    {
        var groups = new Dictionary<string, int>();
        int Group(Vector3 p)
        {
            string g = LightGroup(p);
            if (!groups.TryGetValue(g, out int id)) groups[g] = id = groups.Count;
            return id;
        }
        int[] lampGroup = lampsAt.Select(Group).ToArray();
        nearestLamp = new int[resolution * resolution];
        outdoors = new byte[resolution * resolution];
        for (int y = 0; y < resolution; y++)
            for (int x = 0; x < resolution; x++)
            {
                int t = y * resolution + x;
                Vector3 p = FieldPoint(x, y, resolution);
                outdoors[t] = Outdoors(p) ? (byte)255 : (byte)0;
                int g = Group(p);
                int best = Nearest(lampsAt, p, i => lampGroup[i] == g);
                nearestLamp[t] = best >= 0 ? best : Nearest(lampsAt, p, i => true);
            }
    }

    static int Nearest(IList<Vector3> lampsAt, Vector3 p, System.Func<int, bool> allowed)
    {
        int best = -1;
        float bestDistance = float.PositiveInfinity;
        for (int i = 0; i < lampsAt.Count; i++)
        {
            if (!allowed(i)) continue;
            float dx = lampsAt[i].x - p.x, dz = lampsAt[i].z - p.z, d = dx * dx + dz * dz;
            if (d < bestDistance) { bestDistance = d; best = i; }
        }
        return best;
    }

    void Lighting()
    {
        if (storeLight != null && BuildingShown)
        {
            StoreLighting();
            return;
        }
        Shader.SetGlobalFloat("_MarketFrame", 0f);
        if (power == null)
            power = new Texture2D(1, 1, TextureFormat.R8, false, true) { name = "Store art power", filterMode = FilterMode.Point };
        Shader.SetGlobalMatrix("_MarketWorldToLocal", HalfFrame);
        Shader.SetGlobalTexture("_MarketPower", power);
        Shader.SetGlobalFloat("_MarketPowerBound", 1f);
        Mains(PowerSystem.PowerOn);
    }

    // The art's indirect light and glow follow the mains: the whole store at once (the mini store
    // follows each lamp; the full store's lamps get that with the building, M3).
    void Mains(bool on)
    {
        if (field != null)
        {
            if (on && lamps.Length == 0) BuildField();
            Refresh(true);
            return;
        }
        if (power == null) return;
        power.SetPixel(0, 0, new Color(on ? 1f : 0f, 0f, 0f));
        power.Apply(false, false);
    }

    // The full store's light (M3): its own maps, read in its own frame, and a lamp-by-lamp power
    // field, so a lamp that goes out darkens the light the bake gave its patch of the store.
    void StoreLighting()
    {
        field = new Texture2D(FieldResolution, FieldResolution, TextureFormat.RG16, false, true)
            { name = "Full store live circuits", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        BuildField();
        Shader.SetGlobalMatrix("_MarketWorldToLocal", StoreLightFrame);
        Shader.SetGlobalFloat("_MarketFrame", 1f);
        Shader.SetGlobalTexture("_MarketPower", field);
        Shader.SetGlobalFloat("_MarketPowerBound", 1f);
        Refresh(true);
    }

    // The lamps the bake was lit by: the store's lights that are on (with the mains on; a store
    // loaded in a blackout has none on, so the field is built again when the power comes back).
    void BuildField()
    {
        lamps = StoreShell.Roots.Select(n => GameObject.Find("/" + n)).Where(g => g != null)
            .SelectMany(g => g.GetComponentsInChildren<Light>(false))
            .Where(l => l.enabled && l.type != LightType.Directional).ToArray();
        LampField(lamps.Select(l => l.transform.position).ToList(), FieldResolution, out nearest, out outside);
        previous = new byte[lamps.Length];
        pixels = new byte[FieldResolution * FieldResolution * 2];
    }

    // Each lamp's state into its texels, when any changed.
    void Refresh(bool force)
    {
        bool changed = force;
        for (int i = 0; i < lamps.Length; i++)
        {
            Light lamp = lamps[i];
            // The lamp's own state: the breakers switch the mains' lamps off (PowerSystem), and a
            // lamp off the mains stays lit through a blackout, its patch with it.
            byte on = (byte)(lamp != null && lamp.isActiveAndEnabled && lamp.intensity > .001f ? 255 : 0);
            if (previous[i] == on) continue;
            previous[i] = on;
            changed = true;
        }
        if (!changed) return;
        byte mains = (byte)(PowerSystem.PowerOn ? 255 : 0);
        for (int t = 0; t < nearest.Length; t++)
        {
            pixels[2 * t] = nearest[t] >= 0 ? previous[nearest[t]] : mains;
            pixels[2 * t + 1] = outside[t];
        }
        field.SetPixelData(pixels, 0);
        field.Apply(false, false);
    }
}
