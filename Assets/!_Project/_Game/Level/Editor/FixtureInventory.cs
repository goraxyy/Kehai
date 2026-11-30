using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Every shelf fixture model in the store, for the art (30 November, the full-store art plan, M2):
// how many of each, their size in their own frame, which sections use them, and which Codex's art
// already covers. Codex models one module per model in that frame (docs/agents/art/M2_BRIEF.md).
// Writes docs/agents/art/FIXTURES.md (generated: never edit it by hand).
//   Kehai → Art → Export fixture inventory
//   -executeMethod FixtureInventory.Run [-kehai-inventory-out <file>]   (batch; opens the store scene)
public static class FixtureInventory
{
    public const string Doc = "docs/agents/art/FIXTURES.md";
    const string StoreScene = "Assets/!_Project/_Core/Scenes/SampleScene.unity";

    // A model's name: the fixture's name without its copy number.
    public static string Model(string name) => Regex.Replace(name, @"(_\d+|\s*\(\d+\))+$", "");

    [MenuItem("Kehai/Art/Export fixture inventory")]
    static void Menu() => Debug.Log("FixtureInventory: " + Write(Path.Combine(KehaiBuild.ProjectRoot, Doc)));

    public static void Run()
    {
        string[] args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-kehai-inventory-out");
        string file = i >= 0 && i + 1 < args.Length ? args[i + 1] : Path.Combine(KehaiBuild.ProjectRoot, Doc);
        EditorSceneManager.OpenScene(StoreScene, OpenSceneMode.Single);
        Debug.Log("FixtureInventory: " + Write(file));
        EditorApplication.Exit(0);
    }

    static string Write(string file)
    {
        var groups = Object.FindObjectsByType<ShelfUnit>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID)
            .Where(u => u.transform.root.name != "Mini store")
            .GroupBy(u => Model(u.name))
            .OrderByDescending(g => g.Count()).ThenBy(g => g.Key).ToList();
        var md = new StringBuilder();
        md.AppendLine("# The store's shelf fixtures, for the art");
        md.AppendLine();
        md.AppendLine("**Generated** by `Kehai → Art → Export fixture inventory` (`FixtureInventory.cs`) from the store scene: do not");
        md.AppendLine("edit by hand. What Codex models for M2, one module per model: [`M2_BRIEF.md`](M2_BRIEF.md).");
        md.AppendLine();
        md.AppendLine($"**{groups.Sum(g => g.Count())} fixtures of {groups.Count} models.** Sizes are in the fixture's own frame, metres, Unity axes");
        md.AppendLine("(x right, y up, z forward); \"centre\" is the middle of its look from its pivot. Blender: x = x, y = z, z = y.");
        md.AppendLine();
        md.AppendLine("| Model | Count | Size x × y × z (m) | Centre from pivot (x, y, z) | Turns in the store | Sections | Codex today |");
        md.AppendLine("|---|---|---|---|---|---|---|");
        var json = new StringBuilder("[\n");
        foreach (var g in groups)
        {
            ShelfUnit first = g.First();
            Bounds b = LocalBounds(first.transform);
            string turns = string.Join(", ", g.Select(u => Mathf.RoundToInt(Mathf.Repeat(u.transform.eulerAngles.y, 360f))).Distinct().OrderBy(a => a).Select(a => a + "°"));
            string sections = string.Join(", ", g.Select(u => u.section).Where(s => !string.IsNullOrEmpty(s)).Distinct().OrderBy(s => s));
            bool scaled = g.Any(u => (u.transform.lossyScale - Vector3.one).sqrMagnitude > 1e-4f);
            string codex = StoreRoadside.Gondolas.Any(x => x.model == g.Key) ? "✅ gondola (M1)" : "—";
            md.AppendLine($"| `{g.Key}` | {g.Count()} | {F(b.size.x)} × {F(b.size.y)} × {F(b.size.z)}{(scaled ? " (some scaled)" : "")} | {F(b.center.x)}, {F(b.center.y)}, {F(b.center.z)} | {turns} | {sections} | {codex} |");
            json.Append($"  {{\"model\":\"{g.Key}\",\"count\":{g.Count()},\"size\":[{F(b.size.x)},{F(b.size.y)},{F(b.size.z)}],\"centre\":[{F(b.center.x)},{F(b.center.y)},{F(b.center.z)}],\"covered\":{(codex == "—" ? "false" : "true")}}},\n");
        }
        if (json.Length > 2) json.Length -= 2;
        json.Append("\n]");
        md.AppendLine();
        md.AppendLine("The same, for tools:");
        md.AppendLine();
        md.AppendLine("```json");
        md.AppendLine(json.ToString());
        md.AppendLine("```");
        Directory.CreateDirectory(Path.GetDirectoryName(file) ?? ".");
        File.WriteAllText(file, md.ToString());
        return $"{groups.Count} models, {groups.Sum(g => g.Count())} fixtures → {file}";
    }

    // The fixture's look in its own frame: every renderer's box, carried into the fixture's space.
    public static Bounds LocalBounds(Transform fixture)
    {
        Matrix4x4 toLocal = fixture.worldToLocalMatrix;
        bool any = false;
        Bounds b = default;
        foreach (Renderer r in fixture.GetComponentsInChildren<Renderer>(true))
        {
            Bounds own = r.localBounds;
            Matrix4x4 m = toLocal * r.localToWorldMatrix;
            for (int c = 0; c < 8; c++)
            {
                Vector3 p = m.MultiplyPoint3x4(own.center + Vector3.Scale(own.extents, new Vector3((c & 1) * 2 - 1, ((c >> 1) & 1) * 2 - 1, ((c >> 2) & 1) * 2 - 1)));
                if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
            }
        }
        return b;
    }

    static string F(float v) => v.ToString("0.00", CultureInfo.InvariantCulture);
}
