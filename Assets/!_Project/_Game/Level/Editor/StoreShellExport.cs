using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Kehai.Sandbox;
using Kehai.Store;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// The store's shape, for the art (the full-store art plan, M3 step 1, 7 December): Codex rebuilds
// the building at full size in Blender from it ([M3_BRIEF.md](docs/agents/art/M3_BRIEF.md)).
// It reads the store scene as saved and writes two generated files (never edit them by hand):
//   docs/agents/art/store_shell.json   for Codex's layout script
//   docs/agents/art/STORE_SHELL.md     the same in short, for people, with what doesn't match
//
// The layout (the rooms, the wall lines and their doorways) is the one the mini store is built
// from (MiniStore.Rooms and MiniStore.Walls, in the store's metres), so it's the one Codex's mini
// store art already follows, at twice the distance. Everything else is measured in the scene:
//   - each wall's thickness and height, from the colliders on its line (what plays);
//   - each doorway as the scene has it, and its head (the underside of what spans it);
//   - each room's floor and ceiling heights;
//   - the doors, the lamps, the outdoor areas;
//   - every renderer of the building (walls, floors, ceilings, the storefront, the canopy, glass)
//     that M3's art takes over: the list StoreRoadside hides once the art is in.
// Where the scene and the layout differ, the checks say so.
//
//   Kehai → Art → Export store shell
//   -executeMethod StoreShellExport.Run [-kehai-shell-out <folder>]   (batch; opens the store scene)
public static class StoreShellExport
{
    public const string Folder = "docs/agents/art";
    public const string JsonName = "store_shell.json", DocName = "STORE_SHELL.md";
    static readonly string[] Roots = { "Supermarket", "Exterior" };

    // A wall's collider stands across the wall's line (within this), and is no thicker than a wall.
    const float LineSlack = 0.15f, MaxThickness = 0.8f;
    // Where a wall is solid: the colliders at standing height.
    const float StandingHeight = 1.0f;
    // An opening narrower than this is a seam between two pieces, not a doorway.
    const float MinOpening = 0.4f;
    // How far a found doorway may sit from the layout's, or differ in width, and still match.
    const float GapSlack = 0.35f;

    public enum Kind { None, Wall, Floor, Ceiling, Facade, Glazing, Patch }

    [MenuItem("Kehai/Art/Export store shell")]
    static void Menu() => Debug.Log("StoreShellExport: " + Write(Path.Combine(KehaiBuild.ProjectRoot, Folder)));

    public static void Run()
    {
        string[] args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-kehai-shell-out");
        string folder = i >= 0 && i + 1 < args.Length ? args[i + 1] : Path.Combine(KehaiBuild.ProjectRoot, Folder);
        EditorSceneManager.OpenScene(MiniStore.StoreScene, OpenSceneMode.Single);
        Debug.Log("StoreShellExport: " + Write(folder));
        EditorApplication.Exit(0);
    }

    // ---- what a renderer is ----

    static readonly (Kind kind, string[] words)[] Words =
    {
        (Kind.Glazing, new[] { "glass", "glazing", "window", "pane" }),
        (Kind.Facade, new[] { "parapet", "fascia", "canopy", "column", "awning", "storefront", "shopfront", "coping" }),
        (Kind.Ceiling, new[] { "ceiling", "roof", "soffit" }),
        (Kind.Floor, new[] { "floor", "pavement", "ground", "asphalt", "forecourt", "tarmac" }),
        (Kind.Wall, new[] { "wall", "lining", "partition", "panel", "rib", "plinth", "cladding", "infill", "header", "jamb", "lintel", "doorway", "frame" }),
    };

    // Words that make a thing furniture, a sign, a lamp or a road marking, whatever else its name says.
    static readonly HashSet<string> NotBuilding = new HashSet<string>
    {
        "bin", "upright", "sign", "signage", "label", "light", "lighting", "lamp", "mat", "bollard", "planter", "rack",
        "shelf", "shelving", "trolley", "cage", "marking", "mark", "line", "arrow", "stripe", "dash", "hatching",
        "tree", "planting", "greenery", "car", "vehicle", "container", "drain", "grille", "downpipe", "vent", "speaker",
        "clock", "notice", "noticeboard", "board", "banner", "screen", "bench", "bike", "pallet", "bale", "door",
        "recycling", "furnished", "counter", "checkout", "cabinet", "locker", "chiller", "freezer", "fridge", "refrigeration",
        "antenna", "portal", "protection", "finishing",   // the automatic doors' frames are the doors', as the hinged doors' are
    };

    // A name's words: lower case, split at underscores, spaces and brackets, copy numbers and plural s dropped.
    public static IEnumerable<string> WordsOf(string name) =>
        name.Split('_', ' ', '(', ')', '-', '.')
            .Where(w => w.Length > 0 && !char.IsDigit(w[0]))
            .Select(w => w.ToLowerInvariant())
            .Select(w => w.Length > 3 && w.EndsWith("s") && !w.EndsWith("ss") ? w.Substring(0, w.Length - 1) : w);

    // What one name says, or None. "Not building" wins over any building word.
    public static Kind KindOfName(string name)
    {
        var words = WordsOf(name).ToList();
        if (words.Any(NotBuilding.Contains)) return Kind.None;
        foreach (var (kind, list) in Words)
            if (words.Any(w => list.Contains(w))) return kind;
        return Kind.None;
    }

    // What a renderer is: its own name if that says, else the nearest name above it that does
    // (a wall's pieces are often named Body or Mesh). Anything that says "not building" anywhere
    // on the way up (a sign holding a panel, a lamp's frame) makes it not building, except the
    // building's own folders (Doors_And_Wall_Finishes holds walls). Names from the renderer up.
    public static Kind KindOf(IEnumerable<string> namesUp)
    {
        var names = namesUp.ToList();
        if (names.Any(n => !BuildingFolders.Contains(n) && n != "Doors" && WordsOf(n).Any(NotBuilding.Contains))) return Kind.None;
        foreach (string name in names)
        {
            Kind k = KindOfName(name);
            if (k != Kind.None) return k;
        }
        return Kind.None;
    }

    // ---- a wall's openings ----

    // The gaps a line's solid pieces leave between `from` and `to`: (start, end) of each at least
    // `minWidth` wide. Pieces may overlap and come in any order.
    public static List<Vector2> Openings(IEnumerable<Vector2> solid, float from, float to, float minWidth)
    {
        var gaps = new List<Vector2>();
        float reached = from;
        foreach (Vector2 piece in solid.Where(p => p.y > from && p.x < to).OrderBy(p => p.x))
        {
            if (piece.x - reached >= minWidth) gaps.Add(new Vector2(reached, piece.x));
            reached = Mathf.Max(reached, piece.y);
        }
        if (to - reached >= minWidth) gaps.Add(new Vector2(reached, to));
        return gaps;
    }

    // Where the layout's doorways (centre, width pairs) and the found openings disagree, in words.
    // A found opening matches a doorway when it holds the doorway's centre and its width is within
    // `slack`; any found opening no doorway matched is reported too.
    public static List<string> CompareGaps(float[] layout, IList<Vector2> found, float slack)
    {
        var notes = new List<string>();
        var used = new bool[found.Count];
        for (int i = 0; i + 1 < layout.Length; i += 2)
        {
            float centre = layout[i], width = layout[i + 1];
            int match = -1;
            for (int j = 0; j < found.Count; j++)
                if (found[j].x - slack <= centre && centre <= found[j].y + slack) { match = j; break; }
            if (match < 0) { notes.Add($"no opening at {F(centre)} (the layout has a {F(width)} m doorway there)"); continue; }
            used[match] = true;
            float w = found[match].y - found[match].x, mid = (found[match].x + found[match].y) * 0.5f;
            if (Mathf.Abs(w - width) > slack || Mathf.Abs(mid - centre) > slack)
                notes.Add($"the doorway at {F(centre)} is {F(found[match].x)}..{F(found[match].y)} ({F(w)} m) in the scene, {F(width)} m in the layout");
        }
        for (int j = 0; j < found.Count; j++)
            if (!used[j]) notes.Add($"an opening the layout doesn't have: {F(found[j].x)}..{F(found[j].y)} ({F(found[j].y - found[j].x)} m)");
        return notes;
    }

    // ---- reading the scene ----

    sealed class Piece
    {
        public string path;
        public Kind kind;
        public Bounds box;
        public float turn;
        public string mesh;
        public string[] materials;
        public string area;
        public bool hidden;          // its renderer is off or it's inactive (the game may still draw from it)
        public Mesh source;          // for where it actually covers
        public Matrix4x4 toWorld;
    }

    sealed class WallLine
    {
        public Vector2 a, b;
        public float[] gaps;
        public bool alongX;
        public float line, from, to, colliderTop, lookTop;
        public Vector2 colliderFaces, lookFaces;   // the wall's two faces across its line (min, max)
        public List<Vector2> openings = new List<Vector2>();
        public List<float> heads = new List<float>();
        public List<string> doors = new List<string>();
        public List<string> notes = new List<string>();
    }

    static string Write(string folder)
    {
        var scene = EditorSceneManager.GetActiveScene();
        var roots = scene.GetRootGameObjects().Where(g => Roots.Contains(g.name)).Select(g => g.transform).ToList();
        if (roots.Count == 0) return "not the store scene: no Supermarket or Exterior";

        // Every active renderer of the building, and what it is.
        var pieces = new List<Piece>();
        var skipped = new Dictionary<string, int>();   // in a building folder, but not taken as building
        foreach (Transform root in roots)
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(false))
            {
                if (!r.enabled || Moving(r.transform)) continue;
                Kind kind = KindOf(NamesUp(r.transform));
                if (kind == Kind.None)
                {
                    string path = PathOf(r.transform);
                    if (BuildingFolders.Any(f => path.Contains("/" + f + "/")))
                    {
                        string model = StoreRoadside.Model(r.name);
                        skipped[model] = skipped.TryGetValue(model, out int n) ? n + 1 : 1;
                    }
                    continue;
                }
                pieces.Add(Describe(r, kind));
            }
        // Building pieces whose renderer is off or that are inactive (not the kept-for-reference
        // originals): the game may still draw from them (RoomLighting cuts the rooms' floor and
        // ceiling patches from the whole floor and roof at load).
        foreach (Transform root in roots)
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true))
            {
                if ((r.enabled && r.gameObject.activeInHierarchy) || Moving(r.transform)) continue;
                string path = PathOf(r.transform);
                if (path.Contains("/Inactive_Originals/")) continue;
                Kind kind = KindOf(NamesUp(r.transform));
                if (kind == Kind.None) continue;
                Piece hidden = Describe(r, kind);
                hidden.hidden = true;
                pieces.Add(hidden);
            }
        GameObject patches = GameObject.Find(RoomLighting.PatchesName);
        if (patches != null)
            foreach (Renderer r in patches.GetComponentsInChildren<Renderer>(false))
                pieces.Add(Describe(r, Kind.Patch));

        // The colliders that stand still: what the walls are made of where it counts.
        var colliders = roots.SelectMany(t => t.GetComponentsInChildren<Collider>(false))
            .Where(c => c.enabled && !c.isTrigger && !Moving(c.transform) && c.GetComponentInParent<ShelfUnit>() == null)
            .Select(c => c.bounds).Where(b => b.size.sqrMagnitude > 1e-6f).ToList();

        var doors = new List<(string path, string kind, Bounds box, float turn, string[] rooms)>();
        foreach (Transform root in roots)
        {
            foreach (var d in root.GetComponentsInChildren<AutoDoubleDoor>(false)) doors.Add(Door(d.transform, "automatic"));
            foreach (var d in root.GetComponentsInChildren<HingeDoor>(false)) doors.Add(Door(d.transform, "hinged"));
        }

        var walls = MiniStore.Walls.Select(w => Measure(w.a, w.b, w.gaps, colliders, pieces, doors)).ToList();

        var lamps = roots.SelectMany(t => t.GetComponentsInChildren<Light>(false)).Where(l => l.enabled).ToList();
        Light sun = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).FirstOrDefault(l => l.type == LightType.Directional && l.enabled);

        var rooms = MiniStore.Rooms.Select(r => (r.name, r.store, r.outdoors, floor: FloorAt(r.store, pieces), ceilings: CeilingsOver(r.store, pieces),
            lamps: lamps.Count(l => r.store.Contains(new Vector2(l.transform.position.x, l.transform.position.z))))).ToList();

        // Outside: each ground piece that isn't an indoor room's floor (the car park, the road, the backstreet).
        var indoor = new HashSet<string>(MiniStore.Rooms.Where(r => !r.outdoors).Select(r => r.name));
        var outdoors = pieces.Where(p => !p.hidden && p.kind == Kind.Floor && !indoor.Contains(p.area))
            .Select(p => (p.path.Substring(p.path.LastIndexOf('/') + 1), p.box)).ToList();

        // Wall pieces near none of the layout's lines: walls (or openings) the layout doesn't have.
        var offLayout = pieces.Where(p => !p.hidden && p.kind == Kind.Wall && !walls.Any(w => NearLine(w, p.box))).OrderBy(p => p.path).ToList();

        string sceneSaved = File.GetLastWriteTime(Path.Combine(KehaiBuild.ProjectRoot, MiniStore.StoreScene)).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, JsonName), Json(sceneSaved, rooms, walls, doors, lamps, sun, outdoors, pieces, offLayout));
        File.WriteAllText(Path.Combine(folder, DocName), Doc(sceneSaved, rooms, walls, doors, lamps, outdoors, pieces, skipped, offLayout));
        int notes = walls.Sum(w => w.notes.Count);
        return $"{rooms.Count} rooms, {walls.Count} walls ({notes} differences, {offLayout.Count} wall pieces off them), {doors.Count} doors, {lamps.Count} lamps, " +
               $"{pieces.Count(p => !p.hidden)} building renderers ({pieces.Count(p => p.hidden)} hidden) → {folder}";
    }

    // Doors, a chiller's glass, anything with a rigidbody: the game's own, never the building.
    static bool Moving(Transform t) =>
        t.GetComponentInParent<AutoDoubleDoor>() != null || t.GetComponentInParent<HingeDoor>() != null ||
        t.GetComponentInParent<FurnitureDoor>() != null || t.GetComponentInParent<Rigidbody>() != null;

    // The folders the building's pieces are kept in (SceneHierarchyOrganizer).
    static readonly string[] BuildingFolders = { "Architecture", "Doors_And_Wall_Finishes", "Wall_Finishes", "Original_Walls", "Original_Surfaces" };

    // The names from a thing up to its kind of folder (Architecture, Wall_Finishes), not the room
    // folders above that (Sales_Floor, Storefront), whose names say nothing about what's in them.
    static IEnumerable<string> NamesUp(Transform t)
    {
        var chain = new List<string>();
        for (; t != null; t = t.parent) chain.Add(t.name);
        return chain.Take(Mathf.Max(0, chain.Count - 2));
    }

    static string PathOf(Transform t)
    {
        var names = new List<string>();
        for (; t != null; t = t.parent) names.Add(t.name);
        names.Reverse();
        return string.Join("/", names);
    }


    static Piece Describe(Renderer r, Kind kind)
    {
        var filter = r.GetComponent<MeshFilter>();
        return new Piece
        {
            path = PathOf(r.transform),
            kind = kind,
            box = r.bounds,
            turn = Mathf.Repeat(r.transform.eulerAngles.y, 360f),
            mesh = filter != null && filter.sharedMesh != null ? filter.sharedMesh.name : "",
            materials = r.sharedMaterials.Where(m => m != null).Select(m => m.name).ToArray(),
            area = StoreMap.AreaAt(r.bounds.center),
            source = filter != null ? filter.sharedMesh : null,
            toWorld = r.transform.localToWorldMatrix,
        };
    }

    static (string, string, Bounds, float, string[]) Door(Transform door, string kind)
    {
        var rs = door.GetComponentsInChildren<Renderer>(false);
        Bounds b = rs.Length > 0 ? rs[0].bounds : new Bounds(door.position, Vector3.zero);
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        // The rooms each side: across the door's thin way.
        Vector3 across = b.size.x < b.size.z ? Vector3.right : Vector3.forward;
        string one = StoreMap.AreaAt(b.center - across * 1.2f), two = StoreMap.AreaAt(b.center + across * 1.2f);
        return (PathOf(door), kind, b, Mathf.Repeat(door.eulerAngles.y, 360f), new[] { one, two });
    }

    static WallLine Measure(Vector2 a, Vector2 b, float[] gaps, List<Bounds> colliders, List<Piece> pieces,
                            List<(string path, string kind, Bounds box, float turn, string[] rooms)> doors)
    {
        var w = new WallLine { a = a, b = b, gaps = gaps, alongX = Mathf.Approximately(a.y, b.y) };
        w.line = w.alongX ? a.y : a.x;
        w.from = w.alongX ? Mathf.Min(a.x, b.x) : Mathf.Min(a.y, b.y);
        w.to = w.alongX ? Mathf.Max(a.x, b.x) : Mathf.Max(a.y, b.y);

        float Across(Vector3 v) => w.alongX ? v.z : v.x;
        float Along(Vector3 v) => w.alongX ? v.x : v.z;
        bool OnLine(Bounds c) => Across(c.min) <= w.line + LineSlack && Across(c.max) >= w.line - LineSlack &&
                                 Across(c.size) <= MaxThickness && Along(c.max) > w.from && Along(c.min) < w.to;

        var mine = colliders.Where(OnLine).ToList();
        var standing = mine.Where(c => c.min.y <= StandingHeight && c.max.y >= StandingHeight).ToList();
        w.openings = Openings(standing.Select(c => new Vector2(Along(c.min), Along(c.max))), w.from, w.to, MinOpening);
        w.colliderFaces = Faces(standing.Select(c => (Along(c.min), Along(c.max), Across(c.min), Across(c.max))), w.from, w.to);
        w.colliderTop = mine.Count > 0 ? mine.Max(c => c.max.y) : 0f;
        var looks = pieces.Where(p => !p.hidden && (p.kind == Kind.Wall || p.kind == Kind.Facade)).Select(p => p.box).Where(OnLine).ToList();
        w.lookTop = looks.Count > 0 ? looks.Max(c => c.max.y) : 0f;
        // The look's faces: the outermost faces of the pieces at standing height (linings both sides).
        var lookStanding = looks.Where(c => c.min.y <= StandingHeight && c.max.y >= StandingHeight).ToList();
        w.lookFaces = Faces(lookStanding.Select(c => (Along(c.min), Along(c.max), Across(c.min), Across(c.max))), w.from, w.to);

        foreach (Vector2 o in w.openings)
        {
            // The head: the lowest underside of what spans the opening, above standing height.
            var over = mine.Where(c => c.min.y > StandingHeight && Along(c.min) < o.y - 0.05f && Along(c.max) > o.x + 0.05f).ToList();
            w.heads.Add(over.Count > 0 ? over.Min(c => c.min.y) : -1f);
            var door = doors.FirstOrDefault(d => Mathf.Abs(Across(d.box.center) - w.line) < 0.6f && Along(d.box.center) > o.x - 0.2f && Along(d.box.center) < o.y + 0.2f);
            w.doors.Add(door.path ?? "");
        }
        w.notes = CompareGaps(gaps, w.openings, GapSlack);
        if (standing.Count == 0) w.notes.Insert(0, "no wall colliders on this line at all");
        return w;
    }

    // A wall's two faces: every 25 cm along it, the outermost sides of whatever stands there (a
    // wall of a lining each side has its faces on the linings), then the median along the wall.
    // Pieces as (along from, along to, across min, across max). Zero where nothing stands.
    public static Vector2 Faces(IEnumerable<(float a0, float a1, float c0, float c1)> pieces, float from, float to)
    {
        var list = pieces.ToList();
        var lows = new List<float>();
        var highs = new List<float>();
        for (float at = from + 0.125f; at < to; at += 0.25f)
        {
            var here = list.Where(p => p.a0 <= at && p.a1 >= at).ToList();
            if (here.Count == 0) continue;
            lows.Add(here.Min(p => p.c0));
            highs.Add(here.Max(p => p.c1));
        }
        return lows.Count == 0 ? Vector2.zero : new Vector2(Median(lows), Median(highs));
    }

    static bool NearLine(WallLine w, Bounds b)
    {
        float across = w.alongX ? b.center.z : b.center.x, lo = w.alongX ? b.min.x : b.min.z, hi = w.alongX ? b.max.x : b.max.z;
        return Mathf.Abs(across - w.line) < 0.6f && hi > w.from - 0.6f && lo < w.to + 0.6f;
    }

    static float Median(IEnumerable<float> values)
    {
        var v = values.OrderBy(x => x).ToList();
        return v.Count == 0 ? 0f : v[v.Count / 2];
    }

    static IEnumerable<Vector2> Samples(Rect r)
    {
        foreach (float fx in new[] { 0.25f, 0.5f, 0.75f })
            foreach (float fz in new[] { 0.25f, 0.5f, 0.75f })
                yield return new Vector2(Mathf.Lerp(r.xMin, r.xMax, fx), Mathf.Lerp(r.yMin, r.yMax, fz));
    }

    static bool Over(Bounds b, Vector2 p) => p.x >= b.min.x && p.x <= b.max.x && p.y >= b.min.z && p.y <= b.max.z;

    // The heights at which a piece's own triangles lie over a point (x, z), not just its box: a
    // roof with a hole over the yard has a box that spans the yard. A mesh that can't be read
    // falls back to its box's bottom and top.
    public static List<float> HeightsAt(Vector3[] vertices, int[] triangles, Matrix4x4 toWorld, Vector2 p)
    {
        var heights = new List<float>();
        for (int i = 0; i + 2 < triangles.Length; i += 3)
        {
            Vector3 a = toWorld.MultiplyPoint3x4(vertices[triangles[i]]), b = toWorld.MultiplyPoint3x4(vertices[triangles[i + 1]]), c = toWorld.MultiplyPoint3x4(vertices[triangles[i + 2]]);
            float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
            if (Mathf.Abs(d) < 1e-8f) continue;   // edge-on: a wall's face, not a floor or a ceiling
            float u = ((b.z - c.z) * (p.x - c.x) + (c.x - b.x) * (p.y - c.z)) / d;
            float v = ((c.z - a.z) * (p.x - c.x) + (a.x - c.x) * (p.y - c.z)) / d;
            if (u < -1e-4f || v < -1e-4f || u + v > 1f + 1e-4f) continue;
            heights.Add(u * a.y + v * b.y + (1f - u - v) * c.y);
        }
        return heights;
    }

    static List<float> HeightsAt(Piece piece, Vector2 p)
    {
        if (!Over(piece.box, p)) return new List<float>();
        if (piece.source != null)   // the editor reads any mesh
        {
            Vector3[] vertices = piece.source.vertices;
            if (vertices.Length > 0) return HeightsAt(vertices, piece.source.triangles, piece.toWorld, p);
        }
        return new List<float> { piece.box.min.y, piece.box.max.y };
    }

    // The floor in a room: the highest floor surface under its middle, below a metre, from a
    // drawn floor if there is one, else from a hidden one the game draws patches of (where).
    static (float? y, string from) FloorAt(Rect room, List<Piece> pieces)
    {
        Vector2 mid = room.center;
        foreach (bool hidden in new[] { false, true })
        {
            var found = pieces.Where(p => p.kind == Kind.Floor && p.hidden == hidden)
                .SelectMany(p => HeightsAt(p, mid).Where(y => y < 1f).Select(y => (y, p.path))).ToList();
            if (found.Count > 0)
            {
                var top = found.OrderByDescending(f => f.y).First();
                return (top.y, top.path + (hidden ? " (hidden: the game draws the room's floor patch from it at load)" : ""));
            }
        }
        return (null, "");
    }

    // The ceiling heights over a room (the lowest ceiling surface above 2 m, at nine points),
    // distinct to 5 cm; none where it's open to the sky.
    static List<float> CeilingsOver(Rect room, List<Piece> pieces)
    {
        var heights = new SortedSet<float>();
        foreach (Vector2 p in Samples(room))
        {
            var over = pieces.Where(x => x.kind == Kind.Ceiling && !x.hidden).SelectMany(x => HeightsAt(x, p)).Where(y => y > 2f).ToList();
            if (over.Count > 0) heights.Add(Mathf.Round(over.Min() * 20f) / 20f);
        }
        return heights.ToList();
    }

    // ---- writing ----

    static string F(float v) => v.ToString("0.00", CultureInfo.InvariantCulture);
    static string Q(string s) => "\"" + (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
    static string V2(float x, float z) => $"[{F(x)},{F(z)}]";
    static string V3(Vector3 v) => $"[{F(v.x)},{F(v.y)},{F(v.z)}]";
    static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
    static string Name(Kind k) => k.ToString().ToLowerInvariant();

    static string Json(string sceneSaved,
        List<(string name, Rect store, bool outdoors, (float? y, string from) floor, List<float> ceilings, int lamps)> rooms,
        List<WallLine> walls, List<(string path, string kind, Bounds box, float turn, string[] rooms)> doors,
        List<Light> lamps, Light sun, List<(string name, Bounds box)> outdoors, List<Piece> pieces, List<Piece> offLayout)
    {
        var j = new StringBuilder();
        j.Append("{\n");
        j.Append($"  \"generated_by\": \"StoreShellExport.cs (Kehai → Art → Export store shell); never edit by hand\",\n");
        j.Append($"  \"scene\": {Q(MiniStore.StoreScene)},\n  \"scene_saved\": {Q(sceneSaved)},\n");
        j.Append("  \"frame\": \"Unity world metres: x east, y up, z north (the street is north). Blender: X = x, Y = z, Z = y. A turn is degrees about y, clockwise seen from above; in Blender it is minus that about Z.\",\n");
        Rect bld = MiniStore.StoreBuilding;
        j.Append($"  \"building\": {{\"min\": {V2(bld.xMin, bld.yMin)}, \"max\": {V2(bld.xMax, bld.yMax)}, \"pavement_edge_z\": {F(MiniStore.StorePavementEdge)}}},\n");

        j.Append("  \"rooms\": [\n");
        j.Append(string.Join(",\n", rooms.Select(r =>
            $"    {{\"name\": {Q(r.name)}, \"min\": {V2(r.store.xMin, r.store.yMin)}, \"max\": {V2(r.store.xMax, r.store.yMax)}, \"outdoors\": {(r.outdoors ? "true" : "false")}, " +
            $"\"floor_y\": {(r.floor.y.HasValue ? F(r.floor.y.Value) : "null")}, \"floor_from\": {Q(r.floor.from)}, \"ceiling_y\": [{string.Join(",", r.ceilings.Select(F))}], \"lamps\": {r.lamps}}}")));
        j.Append("\n  ],\n");

        j.Append("  \"walls\": [\n");
        j.Append(string.Join(",\n", walls.Select(w =>
        {
            var openings = w.openings.Select((o, i) =>
                $"{{\"from\": {F(o.x)}, \"to\": {F(o.y)}, \"head_y\": {F(w.heads[i])}, \"door\": {Q(w.doors[i])}}}");
            var layout = Enumerable.Range(0, w.gaps.Length / 2).Select(i => $"{{\"centre\": {F(w.gaps[2 * i])}, \"width\": {F(w.gaps[2 * i + 1])}}}");
            return $"    {{\"from\": {V2(w.a.x, w.a.y)}, \"to\": {V2(w.b.x, w.b.y)}, \"along\": {Q(w.alongX ? "x" : "z")}, " +
                   $"\"collider_faces\": [{F(w.colliderFaces.x)},{F(w.colliderFaces.y)}], \"look_faces\": [{F(w.lookFaces.x)},{F(w.lookFaces.y)}], \"collider_top_y\": {F(w.colliderTop)}, \"look_top_y\": {F(w.lookTop)},\n" +
                   $"     \"layout_doorways\": [{string.Join(", ", layout)}],\n" +
                   $"     \"openings\": [{string.Join(", ", openings)}],\n" +
                   $"     \"differences\": [{string.Join(", ", w.notes.Select(Q))}]}}";
        })));
        j.Append("\n  ],\n");

        j.Append("  \"doors\": [\n");
        j.Append(string.Join(",\n", doors.Select(d =>
            $"    {{\"path\": {Q(d.path)}, \"kind\": {Q(d.kind)}, \"centre\": {V3(d.box.center)}, \"size\": {V3(d.box.size)}, \"turn\": {F(d.turn)}, \"rooms\": [{Q(d.rooms[0])}, {Q(d.rooms[1])}]}}")));
        j.Append("\n  ],\n");

        j.Append("  \"lamps\": [\n");
        j.Append(string.Join(",\n", lamps.Select(l =>
            $"    {{\"path\": {Q(PathOf(l.transform))}, \"area\": {Q(StoreMap.AreaAt(l.transform.position))}, \"at\": {V3(l.transform.position)}, \"aim\": {V3(l.transform.forward)}, " +
            $"\"type\": {Q(l.type.ToString().ToLowerInvariant())}, \"range\": {F(l.range)}, \"spot_angle\": {F(l.spotAngle)}, \"intensity\": {F(l.intensity)}, \"intensity_in_play\": {F(l.intensity * PowerSystem.LampBoost)}, \"colour\": {Q(Hex(l.color))}}}")));
        j.Append("\n  ],\n");
        j.Append(sun != null
            ? $"  \"sun\": {{\"aim\": {V3(sun.transform.forward)}, \"intensity\": {F(sun.intensity)}, \"intensity_in_play\": 0.00, \"colour\": {Q(Hex(sun.color))}}},\n"
            : "  \"sun\": null,\n");

        j.Append("  \"outdoor_areas\": [\n");
        j.Append(string.Join(",\n", outdoors.Select(o => $"    {{\"name\": {Q(o.name)}, \"min\": {V3(o.box.min)}, \"max\": {V3(o.box.max)}}}")));
        j.Append("\n  ],\n");

        j.Append("  \"off_layout_walls\": [\n");
        j.Append(string.Join(",\n", offLayout.Select(p => $"    {{\"path\": {Q(p.path)}, \"area\": {Q(p.area)}, \"centre\": {V3(p.box.center)}, \"size\": {V3(p.box.size)}}}")));
        j.Append("\n  ],\n");

        j.Append("  \"building_renderers\": [\n");
        j.Append(string.Join(",\n", pieces.OrderBy(p => p.kind).ThenBy(p => p.path).Select(p =>
            $"    {{\"path\": {Q(p.path)}, \"kind\": {Q(Name(p.kind))}, \"area\": {Q(p.area)}, \"centre\": {V3(p.box.center)}, \"size\": {V3(p.box.size)}, " +
            $"\"turn\": {F(p.turn)}, \"hidden\": {(p.hidden ? "true" : "false")}, \"mesh\": {Q(p.mesh)}, \"materials\": [{string.Join(",", p.materials.Select(Q))}]}}")));
        j.Append("\n  ]\n}\n");
        return j.ToString();
    }

    static string Doc(string sceneSaved,
        List<(string name, Rect store, bool outdoors, (float? y, string from) floor, List<float> ceilings, int lamps)> rooms,
        List<WallLine> walls, List<(string path, string kind, Bounds box, float turn, string[] rooms)> doors,
        List<Light> lamps, List<(string name, Bounds box)> outdoors, List<Piece> pieces, Dictionary<string, int> skipped, List<Piece> offLayout)
    {
        var md = new StringBuilder();
        md.AppendLine("# The store's shell, for the art");
        md.AppendLine();
        md.AppendLine("**Generated** by `Kehai → Art → Export store shell` (`StoreShellExport.cs`) from the store scene as saved on");
        md.AppendLine($"{sceneSaved}: do not edit by hand. Everything here, and more, is in [`{JsonName}`]({JsonName}), for tools.");
        md.AppendLine("What Codex builds from it (M3): [`M3_BRIEF.md`](M3_BRIEF.md).");
        md.AppendLine();
        md.AppendLine("Metres, Unity axes: x east, y up, z north (the street). Blender: X = x, Y = z, Z = y.");
        md.AppendLine("The rooms and wall lines are the layout the mini store is built from (`MiniStore.cs`), so Codex's mini store follows");
        md.AppendLine("them at half the distance. Heights, thicknesses, doorways, doors and lamps are measured in the scene.");
        md.AppendLine();

        md.AppendLine("## Rooms");
        md.AppendLine();
        md.AppendLine("| Room | x | z | Size (m) | Outdoors | Floor y | Ceiling y | Lamps |");
        md.AppendLine("|---|---|---|---|---|---|---|---|");
        foreach (var r in rooms)
            md.AppendLine($"| {r.name} | {F(r.store.xMin)}..{F(r.store.xMax)} | {F(r.store.yMin)}..{F(r.store.yMax)} | {F(r.store.width)} × {F(r.store.height)} | " +
                          $"{(r.outdoors ? "yes" : "")} | {(r.floor.y.HasValue ? F(r.floor.y.Value) + (r.floor.from.Contains("(hidden") ? " ¹" : "") : "none found")} | {(r.ceilings.Count > 0 ? string.Join(", ", r.ceilings.Select(F)) : "open to the sky")} | {r.lamps} |");
        md.AppendLine();
        md.AppendLine("¹ No floor is drawn there in the scene as saved: the game cuts the room's floor patch at load from a hidden piece");
        md.AppendLine("(`floor_from` in the JSON). Ceilings are where the pieces' own triangles are, not their boxes.");
        md.AppendLine();

        md.AppendLine("## Walls");
        md.AppendLine();
        md.AppendLine("Faces are where the wall's two sides are across its line (x for a wall along z, z for one along x): every 25 cm along it, the");
        md.AppendLine("outermost sides of what stands there at 1 m, then the median. From the colliders (what plays) and the renderers (the look).");
        md.AppendLine("Tops are the highest piece on the line, parapets included.");
        md.AppendLine("Openings are where nothing stands at 1 m: (from..to along the wall, the head's height, the door in it).");
        md.AppendLine();
        md.AppendLine("| Wall | Faces (collider / look) | Top (collider / look) | Openings |");
        md.AppendLine("|---|---|---|---|");
        foreach (var w in walls)
        {
            var openings = w.openings.Select((o, i) =>
                $"{F(o.x)}..{F(o.y)}, head {(w.heads[i] < 0 ? "open" : F(w.heads[i]))}{(w.doors[i].Length > 0 ? ", `" + w.doors[i].Substring(w.doors[i].LastIndexOf('/') + 1) + "`" : "")}");
            md.AppendLine($"| ({F(w.a.x)}, {F(w.a.y)}) → ({F(w.b.x)}, {F(w.b.y)}) | {F(w.colliderFaces.x)}..{F(w.colliderFaces.y)} / {F(w.lookFaces.x)}..{F(w.lookFaces.y)} | {F(w.colliderTop)} / {F(w.lookTop)} | {(w.openings.Count > 0 ? string.Join("; ", openings) : "none")} |");
        }
        md.AppendLine();

        md.AppendLine("## Where the scene and the layout differ");
        md.AppendLine();
        var diff = walls.Where(w => w.notes.Count > 0).ToList();
        if (diff.Count == 0) md.AppendLine("Nowhere: every doorway in the layout is open in the scene, and nothing else is.");
        foreach (var w in diff)
            foreach (string n in w.notes)
                md.AppendLine($"- Wall ({F(w.a.x)}, {F(w.a.y)}) → ({F(w.b.x)}, {F(w.b.y)}): {n}.");
        md.AppendLine();

        md.AppendLine("Wall pieces on none of the layout's lines (walls, or the sides of openings, the layout doesn't have):");
        md.AppendLine();
        md.AppendLine(offLayout.Count == 0 ? "none." : string.Join("\n", offLayout.GroupBy(p => StoreRoadside.Model(p.path.Substring(p.path.LastIndexOf('/') + 1)) + " in " + p.area)
            .Select(g => $"- `{g.Key.Split(' ')[0]}`{g.Key.Substring(g.Key.IndexOf(' '))} ({g.Count()}): " + string.Join("; ", g.Take(4).Select(p => $"at ({F(p.box.center.x)}, {F(p.box.center.z)}), {F(p.box.size.x)} × {F(p.box.size.y)} × {F(p.box.size.z)} m")) + (g.Count() > 4 ? "; …" : ""))));
        md.AppendLine();

        md.AppendLine("## Doors, lamps, outside");
        md.AppendLine();
        md.AppendLine($"- **Doors:** {doors.Count(d => d.kind == "automatic")} automatic pairs and {doors.Count(d => d.kind == "hinged")} hinged doors. They stay the game's.");
        md.AppendLine($"- **Lamps:** {lamps.Count} lights in the building and outside. The game plays each {PowerSystem.LampBoost}× as bright as the scene saves it, and the sun off (`PowerSystem`); `intensity_in_play` has that. By area: " +
                      string.Join(", ", lamps.GroupBy(l => StoreMap.AreaAt(l.transform.position)).OrderByDescending(g => g.Count()).Select(g => $"{g.Key} {g.Count()}")) + ".");
        foreach (var o in outdoors)
            md.AppendLine($"- **{o.name}:** x {F(o.box.min.x)}..{F(o.box.max.x)}, z {F(o.box.min.z)}..{F(o.box.max.z)}.");
        md.AppendLine();

        md.AppendLine("## The building's renderers (what M3's art takes over)");
        md.AppendLine();
        md.AppendLine("| Kind | Renderers | By area |");
        md.AppendLine("|---|---|---|");
        foreach (var g in pieces.Where(p => !p.hidden).GroupBy(p => p.kind).OrderBy(g => g.Key))
            md.AppendLine($"| {Name(g.Key)} | {g.Count()} | {string.Join(", ", g.GroupBy(p => p.area).OrderByDescending(a => a.Count()).Select(a => $"{a.Key} {a.Count()}"))} |");
        md.AppendLine();
        md.AppendLine("Each one's path, box, turn, mesh and materials are in the JSON's `building_renderers`. \"patch\" is the rooms' floor and");
        md.AppendLine($"ceiling patches (`RoomLighting`), which the game builds at load ({pieces.Count(p => p.kind == Kind.Patch)} in the scene as saved).");
        md.AppendLine();
        var hiddenPieces = pieces.Where(p => p.hidden).ToList();
        md.AppendLine("Building pieces that draw nothing themselves (renderer off or inactive; `\"hidden\": true` in the JSON): " +
                      (hiddenPieces.Count == 0 ? "none." : string.Join(", ", hiddenPieces.GroupBy(p => StoreRoadside.Model(p.path.Substring(p.path.LastIndexOf('/') + 1))).OrderByDescending(g => g.Count()).Select(g => $"`{g.Key}` {g.Count()}")) + "."));
        md.AppendLine();
        md.AppendLine("Kept in the building's folders but not taken as building (they stay the game's look), by count:");
        md.AppendLine(skipped.Count == 0 ? "none." : string.Join(", ", skipped.OrderByDescending(k => k.Value).ThenBy(k => k.Key).Select(k => $"`{k.Key}` {k.Value}")) + ".");
        return md.ToString();
    }
}
