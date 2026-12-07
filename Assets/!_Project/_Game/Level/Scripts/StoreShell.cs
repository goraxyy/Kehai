using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Which of the store's renderers are its building: walls, floors, ceilings, the storefront and
// canopy, glass (the full-store art plan, M3, 7 December). Codex's building art takes their place
// in the full store (StoreRoadside hides them, their colliders stay), and StoreShellExport lists
// them for Codex (docs/agents/art/STORE_SHELL.md). One rule for both, read from the scene's names,
// which are stable (SceneHierarchyOrganizer) and the same in play as saved.
public static class StoreShell
{
    public enum Kind { None, Wall, Floor, Ceiling, Facade, Glazing, Patch }

    // The store's rooms on its walls, in its metres (StoreMap.AreaAt's lines, which sit half a metre
    // off some walls, moved onto them); the backstreet is outdoors. The mini store is built from
    // these, the export measures the walls on them, and the full store's light keeps to them.
    public static readonly (string name, Rect store, bool outdoors)[] Rooms =
    {
        ("Lobby", Rect.MinMaxRect(25f, -120f, 85f, -110f), false),
        ("Sales floor", Rect.MinMaxRect(25f, -175f, 85f, -120f), false),
        ("WC", Rect.MinMaxRect(10f, -123.33f, 25f, -110f), false),
        ("Office", Rect.MinMaxRect(10f, -136.67f, 25f, -123.33f), false),
        ("Staff room", Rect.MinMaxRect(10f, -150f, 25f, -136.67f), false),
        ("Backstreet", Rect.MinMaxRect(10f, -175f, 25f, -150f), true),
        ("Stockroom", Rect.MinMaxRect(10f, -190f, 55f, -175f), false),
        ("Cold storage", Rect.MinMaxRect(55f, -190f, 85f, -175f), false),
    };

    // The room a point is in, or null outside them all.
    public static (string name, Rect store, bool outdoors)? RoomAt(Vector3 p)
    {
        foreach (var room in Rooms)
            if (room.store.Contains(new Vector2(p.x, p.z))) return room;
        return null;
    }

    // The two roots the building is under (the rest: the model island, systems, references).
    public static readonly string[] Roots = { "Supermarket", "Exterior" };

    // The folders the building's pieces are kept in (SceneHierarchyOrganizer).
    public static readonly string[] BuildingFolders = { "Architecture", "Doors_And_Wall_Finishes", "Wall_Finishes", "Original_Walls", "Original_Surfaces" };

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

    public static Kind KindOf(Transform t) => KindOf(NamesUp(t));

    // The names from a thing up to its kind of folder (Architecture, Wall_Finishes), not the root
    // and room folders above that (Supermarket/Sales_Floor, Exterior/Storefront), whose names say
    // nothing about what's in them.
    public static IEnumerable<string> NamesUp(Transform t)
    {
        var chain = new List<string>();
        for (; t != null; t = t.parent) chain.Add(t.name);
        return chain.Take(Mathf.Max(0, chain.Count - 2));
    }

    // Doors, a chiller's glass, anything with a rigidbody: the game's own, never the building.
    public static bool Moving(Transform t) =>
        t.GetComponentInParent<AutoDoubleDoor>() != null || t.GetComponentInParent<HingeDoor>() != null ||
        t.GetComponentInParent<FurnitureDoor>() != null || t.GetComponentInParent<Rigidbody>() != null;

    // Every renderer the building art replaces in the loaded store: the building's own pieces
    // that draw (on and active), and the rooms' floor and ceiling patches RoomLighting cut at load.
    public static List<Renderer> Renderers()
    {
        var found = new List<Renderer>();
        foreach (string name in Roots)
        {
            GameObject root = GameObject.Find("/" + name);
            if (root == null) continue;
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>(false))
                if (r.enabled && !Moving(r.transform) && KindOf(r.transform) != Kind.None) found.Add(r);
        }
        GameObject patches = SceneObjectNames.Find(RoomLighting.PatchesName);
        if (patches != null) found.AddRange(patches.GetComponentsInChildren<Renderer>(false));
        return found;
    }
}
