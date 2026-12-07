using System.Collections.Generic;
using System.Linq;
using Kehai.Sandbox;
using NUnit.Framework;
using UnityEngine;

// The store shell export's own logic (the full-store art plan, M3 step 1): openings along a wall,
// the layout's doorways against the scene's, and which renderers are the building.
public class StoreShellExportTests
{
    [Test]
    public void Openings_AreTheGapsBetweenPieces_InAnyOrder_Overlapping()
    {
        var solid = new[] { new Vector2(5f, 10f), new Vector2(0f, 3f), new Vector2(2.5f, 4f), new Vector2(10.2f, 20f) };
        List<Vector2> gaps = StoreShellExport.Openings(solid, 0f, 20f, 0.4f);
        Assert.AreEqual(1, gaps.Count, "the 0.2 m seam at 10 is not a doorway");
        Assert.AreEqual(4f, gaps[0].x, 1e-4f);
        Assert.AreEqual(5f, gaps[0].y, 1e-4f);
    }

    [Test]
    public void Openings_IncludeOpenEnds_AndAnEmptyLineIsOneOpening()
    {
        List<Vector2> gaps = StoreShellExport.Openings(new[] { new Vector2(2f, 8f) }, 0f, 10f, 0.4f);
        Assert.AreEqual(2, gaps.Count);
        Assert.AreEqual(new Vector2(0f, 2f), gaps[0]);
        Assert.AreEqual(new Vector2(8f, 10f), gaps[1]);
        Assert.AreEqual(new Vector2(0f, 10f), StoreShellExport.Openings(new Vector2[0], 0f, 10f, 0.4f).Single());
    }

    [Test]
    public void CompareGaps_MatchingDoorways_SayNothing()
    {
        var found = new List<Vector2> { new Vector2(40.9f, 44.1f), new Vector2(65.9f, 69.1f) };
        Assert.IsEmpty(StoreShellExport.CompareGaps(new[] { 42.5f, 3.2f, 67.5f, 3.2f }, found, 0.35f));
    }

    [Test]
    public void CompareGaps_SaysWhatIsMissing_Different_AndExtra()
    {
        var found = new List<Vector2> { new Vector2(41.5f, 43.5f), new Vector2(80f, 85f) };
        List<string> notes = StoreShellExport.CompareGaps(new[] { 42.5f, 3.2f, 67.5f, 3.2f }, found, 0.35f);
        Assert.AreEqual(3, notes.Count, string.Join("\n", notes));
        Assert.IsTrue(notes.Any(n => n.Contains("42.50") && n.Contains("2.00 m")), "narrower than the layout");
        Assert.IsTrue(notes.Any(n => n.StartsWith("no opening at 67.50")), "missing");
        Assert.IsTrue(notes.Any(n => n.StartsWith("an opening the layout doesn't have: 80.00..85.00")), "extra");
    }

    [Test]
    public void Kinds_FromTheSceneNames()
    {
        Assert.AreEqual(StoreShellExport.Kind.Wall, StoreShellExport.KindOfName("Finished_Wall_Wall_03"));
        Assert.AreEqual(StoreShellExport.Kind.Wall, StoreShellExport.KindOfName("Cream_Wall_Panel_07"));
        Assert.AreEqual(StoreShellExport.Kind.Wall, StoreShellExport.KindOfName("Panel_Rib_12"), "a panel isn't a pane of glass");
        Assert.AreEqual(StoreShellExport.Kind.Wall, StoreShellExport.KindOfName("Original_Walls"), "plurals count");
        Assert.AreEqual(StoreShellExport.Kind.Ceiling, StoreShellExport.KindOfName("Lobby_Lowered_Ceiling"));
        Assert.AreEqual(StoreShellExport.Kind.Ceiling, StoreShellExport.KindOfName("Original_Roof_01"));
        Assert.AreEqual(StoreShellExport.Kind.Floor, StoreShellExport.KindOfName("Backstreet_Floor"));
        Assert.AreEqual(StoreShellExport.Kind.Facade, StoreShellExport.KindOfName("Canopy_Underside_01"), "the canopy before the ceiling");
        Assert.AreEqual(StoreShellExport.Kind.Facade, StoreShellExport.KindOfName("Red_Brand_Fascia"));
        Assert.AreEqual(StoreShellExport.Kind.Glazing, StoreShellExport.KindOfName("Storefront_Glass_02"), "glass before the storefront");
        Assert.AreEqual(StoreShellExport.Kind.None, StoreShellExport.KindOfName("Sales_Floor_Bin_02"), "a bin, whatever floor it's on");
        Assert.AreEqual(StoreShellExport.Kind.None, StoreShellExport.KindOfName("Door_Lining_Header_01"), "the doors' own");
        Assert.AreEqual(StoreShellExport.Kind.None, StoreShellExport.KindOfName("Upright_02"));
        Assert.AreEqual(StoreShellExport.Kind.None, StoreShellExport.KindOfName("Sales_Floor_Security_Antenna_01"), "the security gates at the doors");
        Assert.AreEqual(StoreShellExport.Kind.None, StoreShellExport.KindOfName("Portal_Header_01"), "an automatic door's frame is the door's");
        Assert.AreEqual(StoreShellExport.Kind.None, StoreShellExport.KindOf(new[] { "White_Jamb_01", "White_Automatic_Portal_01", "Doors_And_Wall_Finishes" }));
        Assert.AreEqual(StoreShellExport.Kind.None, StoreShellExport.KindOfName("Portal_Protection_01"), "the bollards");
    }

    [Test]
    public void Kinds_FromAboveWhenTheRendererIsUnnamed_StoppingAtFurniture()
    {
        Assert.AreEqual(StoreShellExport.Kind.Wall, StoreShellExport.KindOf(new[] { "Body", "Walls_01", "Original_Walls" }));
        Assert.AreEqual(StoreShellExport.Kind.None, StoreShellExport.KindOf(new[] { "Panel", "Sign_WELCOME_01", "Signs_And_Notices" }),
            "a sign's panel is the sign's");
        Assert.AreEqual(StoreShellExport.Kind.None, StoreShellExport.KindOf(new[] { "Mesh", "Architecture" }));
        Assert.AreEqual(StoreShellExport.Kind.None, StoreShellExport.KindOf(new[] { "West_Wall_Centre_Pair_North_01", "WC_Finishing_01", "Furniture_And_Props" }), "the WC's fittings");
        Assert.AreEqual(StoreShellExport.Kind.Wall, StoreShellExport.KindOf(new[] { "Finished_Wall_Wall_01", "Doors_And_Wall_Finishes" }),
            "the walls' own folder doesn't make them doors");
        Assert.AreEqual(StoreShellExport.Kind.Facade, StoreShellExport.KindOf(new[] { "Entrance_Canopy_01", "Doors" }), "the canopy over the doors is the building's");
        Assert.AreEqual(StoreShellExport.Kind.None, StoreShellExport.KindOf(new[] { "Panel", "Ceiling_Lamp_Models_01", "Lighting" }));
    }

    [Test]
    public void Heights_FollowTheTriangles_NotTheBox()
    {
        // A roof of two strips, 0..4 and 6..10 in x, at 8 m: the gap between has none, though the box spans it.
        var v = new[]
        {
            new Vector3(0, 8, 0), new Vector3(4, 8, 0), new Vector3(4, 8, 10), new Vector3(0, 8, 10),
            new Vector3(6, 8, 0), new Vector3(10, 8, 0), new Vector3(10, 8, 10), new Vector3(6, 8, 10),
        };
        var t = new[] { 0, 2, 1, 0, 3, 2, 4, 6, 5, 4, 7, 6 };
        Matrix4x4 up = Matrix4x4.Translate(new Vector3(0, 0.5f, 0));
        Assert.AreEqual(8.5f, StoreShellExport.HeightsAt(v, t, up, new Vector2(1f, 7f)).Single(), 1e-4f, "moved by its transform");
        Assert.IsEmpty(StoreShellExport.HeightsAt(v, t, up, new Vector2(5f, 5f)), "the gap");
        Assert.IsEmpty(StoreShellExport.HeightsAt(new[] { new Vector3(0, 0, 0), new Vector3(1, 3, 0), new Vector3(0, 3, 0) }, new[] { 0, 1, 2 }, Matrix4x4.identity, new Vector2(0.2f, 0f)),
            "an upright face is neither floor nor ceiling");
    }

    [Test]
    public void Faces_AreTheOutermostSidesAlongTheWall_NotOnePieceTypical()
    {
        // A 10 m wall: a lining each side along all of it, a thin core, and a rib standing out on 0.5 m.
        var pieces = new[]
        {
            (0f, 10f, -0.10f, -0.08f), (0f, 10f, 0.08f, 0.10f), (0f, 10f, -0.02f, 0.02f), (0f, 10f, -0.02f, 0.02f),
            (4f, 4.5f, 0.10f, 0.25f),
        };
        Vector2 faces = StoreShellExport.Faces(pieces, 0f, 10f);
        Assert.AreEqual(-0.10f, faces.x, 1e-4f);
        Assert.AreEqual(0.10f, faces.y, 1e-4f, "the rib on 5% of the length doesn't move the face");
        Assert.AreEqual(Vector2.zero, StoreShellExport.Faces(new (float, float, float, float)[0], 0f, 10f));
    }

    [Test]
    public void TheLayoutsDoorways_LieOnTheirWalls()
    {
        foreach (var (a, b, gaps) in MiniStore.Walls)
        {
            Assert.IsTrue(Mathf.Approximately(a.x, b.x) || Mathf.Approximately(a.y, b.y), "walls run along x or z");
            bool alongX = Mathf.Approximately(a.y, b.y);
            float from = alongX ? Mathf.Min(a.x, b.x) : Mathf.Min(a.y, b.y), to = alongX ? Mathf.Max(a.x, b.x) : Mathf.Max(a.y, b.y);
            Assert.AreEqual(0, gaps.Length % 2, "centre and width pairs");
            for (int i = 0; i < gaps.Length; i += 2)
                Assert.That(gaps[i] - gaps[i + 1] / 2f >= from && gaps[i] + gaps[i + 1] / 2f <= to, $"doorway {gaps[i]} inside {from}..{to}");
        }
    }
}
