using System.Collections.Generic;
using System.Linq;
using Kehai;
using Kehai.Karen;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

// Ad banners over the aisles (28 November, the owner's ask): double-sided boards hung on wires
// from the ceiling, each in the middle of a pathway between two facing shelf runs, across the
// way so people walking down the aisle read it. They keep clear of the aisle signs and the ceiling
// lamps, stand above the shelves and below the signs, and are spread out. Visual only: no
// collider, nothing about who can pass or see changes. Quick pass art: a coloured board with a
// promo line, a product and its price, until the redesign.
//
// Built once the store has its shelves (a few frames after the scene loads, after the layout),
// in the store and in the mini store; an art layer with its own screens (the roadside art) marks
// its area off with SkipArea.
public sealed class AisleBanners : MonoBehaviour
{
    public const string RootName = "Aisle banners";
    public static readonly Vector2 Board = new Vector2(1.5f, 0.75f);   // across the aisle, tall
    public const float AboveShelves = 0.9f;      // board's bottom above the highest shelf near it
    public const float Apart = 7f;               // metres between two banners
    public const float ClearOfSigns = 2.6f;      // from an aisle sign's middle, flat
    public const float ClearOfLamps = 1.0f;      // from a ceiling lamp, flat
    public const int MaxBanners = 16;
    // Along the aisle from its middle, tried in turn (within the 4 m the facing runs share).
    static readonly float[] Slides = { 0f, 1.25f, -1.25f };
    public const float CeilingLampAbove = 3f;   // lights higher than this are the ceiling's

    static readonly List<Bounds> skipped = new List<Bounds>();
    public static void SkipArea(Bounds area) => skipped.Add(area);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reset() => skipped.Clear();

    int frames;

    public static void Ensure()
    {
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;   // nobody looks
        if (FindAnyObjectByType<AisleBanners>() != null) return;
        new GameObject(RootName).AddComponent<AisleBanners>();
    }

    void Update()
    {
        // The layout places its shelves on load, and the mini store builds itself on load too.
        if (++frames < 4) return;
        enabled = false;
        Build();
    }

    // A shelf run seen from above: its middle and its size (x, z), and whether it runs along x.
    public struct Run
    {
        public Vector3 Centre, Size;
        public bool AlongX => Size.x >= Size.z;
        public float Length => AlongX ? Size.x : Size.z;
    }

    // Where banners go, and which way each faces (the aisle's direction): the middle of the gap
    // between two facing runs of the same orientation and place along the aisle, with nothing in
    // between; kept apart from each other, the signs and the lamps. Deterministic for a layout.
    public static List<(Vector3 at, Vector3 facing, float shelfTop)> Spots(IReadOnlyList<Run> runs, IReadOnlyList<Vector3> signs, IReadOnlyList<Vector3> lamps, IReadOnlyList<Bounds> skip = null)
    {
        var candidates = new List<(Vector3 at, Vector3 facing, float top)>();
        var longRuns = runs.Where(r => r.Length >= 3f && Mathf.Min(r.Size.x, r.Size.z) <= 1.6f).ToList();
        for (int i = 0; i < longRuns.Count; i++)
            for (int j = i + 1; j < longRuns.Count; j++)
            {
                Run a = longRuns[i], b = longRuns[j];
                if (a.AlongX != b.AlongX) continue;
                bool x = a.AlongX;
                float along = x ? Mathf.Abs(a.Centre.x - b.Centre.x) : Mathf.Abs(a.Centre.z - b.Centre.z);
                float across = x ? Mathf.Abs(a.Centre.z - b.Centre.z) : Mathf.Abs(a.Centre.x - b.Centre.x);
                if (along > 0.6f || across < 2.0f || across > 6.5f) continue;
                Vector3 mid = (a.Centre + b.Centre) * 0.5f;
                // Nothing standing between them.
                bool blocked = false;
                foreach (Run r in runs)
                {
                    if (r.Equals(a) || r.Equals(b)) continue;
                    float rAlong = x ? Mathf.Abs(r.Centre.x - mid.x) : Mathf.Abs(r.Centre.z - mid.z);
                    float rAcross = x ? Mathf.Abs(r.Centre.z - mid.z) : Mathf.Abs(r.Centre.x - mid.x);
                    if (rAlong < 1.5f && rAcross < across * 0.5f - 0.6f) { blocked = true; break; }
                }
                if (blocked) continue;
                float top = Mathf.Max(a.Centre.y + a.Size.y * 0.5f, b.Centre.y + b.Size.y * 0.5f);
                candidates.Add((new Vector3(mid.x, 0f, mid.z), x ? Vector3.right : Vector3.forward, top));
            }
        candidates.Sort((p, q) => p.at.x != q.at.x ? p.at.x.CompareTo(q.at.x) : p.at.z.CompareTo(q.at.z));
        var chosen = new List<(Vector3, Vector3, float)>();
        foreach (var c in candidates)
        {
            if (chosen.Count >= MaxBanners) break;
            if (skip != null && skip.Any(s => s.Contains(new Vector3(c.at.x, s.center.y, c.at.z)))) continue;
            // The store hangs its lamps over the aisles' middles: slide along the aisle to clear one.
            bool placed = false;
            foreach (float slide in Slides)
            {
                Vector3 at = c.at + c.facing * slide;
                if (chosen.Any(k => Flat(k.Item1, at) < Apart)) continue;
                if (signs.Any(s => Flat(s, at) < ClearOfSigns)) continue;
                if (lamps.Any(l => Flat(l, at) < ClearOfLamps)) continue;
                chosen.Add((at, c.facing, c.top));
                placed = true;
                break;
            }
            if (!placed) continue;
        }
        return chosen;
    }

    static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

    void Build()
    {
        var runs = new List<Run>();
        foreach (ShelfUnit shelf in FindObjectsByType<ShelfUnit>())
        {
            Bounds b = Footprint(shelf.gameObject);
            if (b.size == Vector3.zero) continue;
            runs.Add(new Run { Centre = b.center, Size = b.size });
        }
        var signs = new List<Vector3>();
        foreach (Transform t in FindObjectsByType<Transform>())
            if (t.name.StartsWith("Sign_Aisle") || t.name.StartsWith("Sign_")) signs.Add(t.position);
        var lamps = new List<Vector3>();
        foreach (Light l in FindObjectsByType<Light>())
            if (l.type != LightType.Directional && l.transform.position.y > CeilingLampAbove) lamps.Add(l.transform.position);

        int n = 0;
        var products = ProductCatalog.All;
        foreach (var (at, facing, top) in Spots(runs, signs, lamps, skipped))
        {
            float bottom = top + AboveShelves;
            Hang(at, facing, bottom, n, products.Count > 0 ? products[(n * 7 + 3) % products.Count] : null);
            n++;
        }
        Debug.Log($"AisleBanners: {n} banners over the aisles ({runs.Count} shelf units, {signs.Count} signs, {lamps.Count} lamps)");
    }

    static readonly Color[] Boards = { new Color(0.78f, 0.12f, 0.12f), new Color(0.98f, 0.78f, 0.12f), new Color(0.12f, 0.36f, 0.72f), new Color(0.10f, 0.55f, 0.32f) };
    static readonly string[] Promos = { "本日特価  TODAY'S DEAL", "新発売  NEW", "2個で割引  2 FOR LESS", "期間限定  LIMITED TIME" };

    void Hang(Vector3 at, Vector3 facing, float bottom, int index, ProductDef product)
    {
        var banner = new GameObject("Aisle banner " + (index + 1));
        banner.transform.SetParent(transform, false);
        banner.transform.SetPositionAndRotation(new Vector3(at.x, bottom + Board.y * 0.5f, at.z), Quaternion.LookRotation(facing, Vector3.up));
        Color board = Boards[index % Boards.Length];
        bool light = board.grayscale > 0.55f;
        KarenProps.Box("Board", banner.transform.position, new Vector3(Board.x, Board.y, 0.04f), board, banner.transform, collider: false).transform.localRotation = Quaternion.identity;
        KarenProps.Box("Rail", banner.transform.position + Vector3.up * (Board.y * 0.5f + 0.015f), new Vector3(Board.x + 0.06f, 0.03f, 0.05f), new Color(0.15f, 0.15f, 0.16f), banner.transform, collider: false).transform.localRotation = Quaternion.identity;
        // Wires up to the ceiling (or a short drop when there's none to find).
        Vector3 topCentre = banner.transform.position + Vector3.up * Board.y * 0.5f;
        float drop = Physics.Raycast(topCentre + Vector3.up * 0.05f, Vector3.up, out RaycastHit hit, 12f, ~0, QueryTriggerInteraction.Ignore) ? hit.distance + 0.05f : 0.8f;
        foreach (float side in new[] { -0.6f, 0.6f })
        {
            Vector3 wireAt = topCentre + banner.transform.right * side + Vector3.up * (drop * 0.5f);
            KarenProps.Box("Wire", wireAt, new Vector3(0.008f, drop, 0.008f), new Color(0.2f, 0.2f, 0.2f), banner.transform, collider: false).transform.localRotation = Quaternion.identity;
        }
        string promo = Promos[index % Promos.Length];
        string what = product != null ? $"{Display(product.Name)}\n¥{Mathf.RoundToInt(product.Price * (index % 2 == 0 ? 0.8f : 1f))}" : "KEHAI";
        foreach (float side in new[] { 1f, -1f })
            Words(banner.transform, side, promo, what, light ? new Color(0.08f, 0.08f, 0.08f) : Color.white);
    }

    // "a daikon radish" (as a customer says it) → "Daikon radish" (as a sign prints it).
    public static string Display(string spoken)
    {
        if (string.IsNullOrEmpty(spoken)) return spoken;
        string s = spoken.Trim();
        foreach (string article in new[] { "a ", "an ", "the " })
            if (s.StartsWith(article, System.StringComparison.OrdinalIgnoreCase)) { s = s.Substring(article.Length); break; }
        return s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
    }

    static void Words(Transform banner, float side, string promo, string what, Color ink)
    {
        var go = new GameObject(side > 0 ? "Front" : "Back");
        go.transform.SetParent(banner, false);
        go.transform.localPosition = new Vector3(0f, 0f, -0.025f * side);
        go.transform.localRotation = side > 0 ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);   // read from −z, as a quad
        var text = go.AddComponent<TextMeshPro>();
        string body = $"<size=60%>{promo}</size>\n{what}";
        text.font = GameFonts.ForText(body, GameFonts.Heading);
        text.fontSize = 2.2f;
        text.enableAutoSizing = true;
        text.fontSizeMin = 0.6f;
        text.fontSizeMax = 2.4f;
        text.alignment = TextAlignmentOptions.Center;
        text.rectTransform.sizeDelta = new Vector2(Board.x - 0.1f, Board.y - 0.08f);
        text.color = ink;
        text.text = body;
    }

    static Bounds Footprint(GameObject go)
    {
        bool any = false;
        Bounds b = default;
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        return any ? b : new Bounds(go.transform.position, Vector3.zero);
    }
}
