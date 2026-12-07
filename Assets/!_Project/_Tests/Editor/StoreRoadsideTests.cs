using System;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// Codex's art on the full store (30 November, the full-store art plan, M1).
public sealed class StoreRoadsideTests
{
    [Test]
    public void TheArt_StandsOnTheGondola_AsTheMiniStorePutsIt()
    {
        // The model's own rotation in the store, and a gondola of it turned a quarter more.
        Quaternion model = Quaternion.Euler(0f, 30f, 0f);
        Quaternion relative = StoreRoadside.Relative(0f, model, Quaternion.identity);
        var go = new GameObject("Shelf_Double_Sided_Tall_44");
        try
        {
            go.transform.SetPositionAndRotation(new Vector3(40f, 0f, -150f), model);
            var footprint = new Bounds(new Vector3(41f, 1f, -149f), new Vector3(4f, 2f, 1.08f));
            var mesh = new Bounds(new Vector3(0f, 0.1f, 0f), new Vector3(4f, 2.01f, 1.08f));
            StoreRoadside.Pose(go.transform, footprint, relative, mesh, out Vector3 at, out Quaternion rot);
            // The same model, turned as it stands in the store: the art stands as in Codex's file.
            Assert.That(Quaternion.Angle(rot, Quaternion.identity), Is.LessThan(0.01f));
            // Its middle over the footprint's, on the gondola's floor.
            Vector3 middle = at + rot * mesh.center;
            Assert.AreEqual(41f, middle.x, 1e-3f);
            Assert.AreEqual(-149f, middle.z, 1e-3f);
            Assert.AreEqual(1.005f, middle.y, 1e-3f);
            // A gondola turned 90° from the model turns the art 90°.
            go.transform.rotation = model * Quaternion.Euler(0f, 90f, 0f);
            StoreRoadside.Pose(go.transform, footprint, relative, mesh, out _, out rot);
            Assert.That(Quaternion.Angle(rot, Quaternion.Euler(0f, 90f, 0f)), Is.LessThan(0.01f));
        }
        finally { UnityEngine.Object.DestroyImmediate(go); }
    }

    [Test]
    public void TheArt_GoesOnlyWhereItFits()
    {
        var size = new Vector3(4f, 2.01f, 1.08f);
        Assert.IsTrue(StoreRoadside.Fits(new Bounds(Vector3.zero, new Vector3(4.05f, 2f, 1.1f)), size, Quaternion.identity));
        Assert.IsTrue(StoreRoadside.Fits(new Bounds(Vector3.zero, new Vector3(1.1f, 2f, 4f)), size, Quaternion.Euler(0f, 90f, 0f)));
        Assert.IsFalse(StoreRoadside.Fits(new Bounds(Vector3.zero, new Vector3(1.1f, 2f, 4f)), size, Quaternion.identity), "turned the wrong way");
        Assert.IsFalse(StoreRoadside.Fits(new Bounds(Vector3.zero, new Vector3(2f, 2f, 1.08f)), size, Quaternion.identity), "a shorter shelf");
    }

    [Test]
    public void TheArtsLight_IsReadAtTheMatchingPointOfTheMiniStore()
    {
        Matrix4x4 half = StoreRoadside.HalfFrame;
        Assert.That(Vector3.Distance(half.MultiplyPoint3x4(StoreRoadside.StoreCentre), Vector3.zero), Is.LessThan(1e-4f));
        Assert.That(Vector3.Distance(half.MultiplyPoint3x4(new Vector3(57.5f, 3f, -140f)), new Vector3(5f, 3f, 5f)), Is.LessThan(1e-4f));
    }

    [Test]
    public void ThePlainVariant_IsTheGondolaOfThatHeightWithFewestMaterials()
    {
        var art = new GameObject("Art");
        try
        {
            Add(art, "Bay_1", 2.01f, 4);
            Add(art, "Bay_2", 2.01f, 3);
            Add(art, "Bay_3", 1.26f, 3);
            Add(art, "Shell_1", 2.01f, 1);
            Assert.AreEqual("Bay_2", StoreRoadside.Variant(art, 2.01f).name);
            Assert.AreEqual("Bay_3", StoreRoadside.Variant(art, 1.26f).name);
            Assert.IsNull(StoreRoadside.Variant(art, 3.5f));
        }
        finally { UnityEngine.Object.DestroyImmediate(art); }
    }

    [Test]
    public void AGondola_IsTheFixtureNotItsParts()
    {
        var shelf = GameObject.CreatePrimitive(PrimitiveType.Cube);
        shelf.name = "Shelf_Double_Sided_Tall_3";
        var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = "Shelf_Double_Sided_Tall_Deck";
        part.transform.SetParent(shelf.transform);
        try
        {
            Assert.IsTrue(StoreRoadside.IsFixture(shelf.transform, "Shelf_Double_Sided_Tall"));
            Assert.IsFalse(StoreRoadside.IsFixture(part.transform, "Shelf_Double_Sided_Tall"));
            Assert.IsFalse(StoreRoadside.IsFixture(shelf.transform, "Shelf_Double_Sided_Low"));
        }
        finally { UnityEngine.Object.DestroyImmediate(shelf); }
    }

    [Test]
    public void OnlyAFlaggedBuildOnAScratchCopy_CarriesTheArt()
    {
        Assert.IsFalse(KehaiBuild.WantsRoadsideArt(null, true));
        Assert.IsTrue(KehaiBuild.WantsRoadsideArt("roadside", true));
        Assert.Throws<ArgumentException>(() => KehaiBuild.WantsRoadsideArt("roadside", false), "never in the main folder");
        Assert.Throws<ArgumentException>(() => KehaiBuild.WantsRoadsideArt("codex", true));
    }

    [Test]
    public void AModule_StandsInItsFixturesFrame_AndLeavesTheDoorsAlone()
    {
        // M2: Codex models each fixture model in its own frame; moving parts keep the game's look.
        Assert.AreEqual("Retail_Chiller", StoreRoadside.Model("Retail_Chiller_07"));
        Assert.AreEqual("Shelf_Pillar_I_Tall", StoreRoadside.Model("Shelf_Pillar_I_Tall (3)"));
        Assert.AreEqual("Retail_Chiller", RoadsideArtImport.ModuleModel("Module_Retail_Chiller"));
        Assert.Throws<System.IO.InvalidDataException>(() => RoadsideArtImport.ModuleModel("Chiller"));
        var chiller = new GameObject("Retail_Chiller_02");
        var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
        try
        {
            chiller.transform.SetPositionAndRotation(new Vector3(30f, 0f, -160f), Quaternion.Euler(0f, 180f, 0f));
            chiller.transform.localScale = new Vector3(1f, 1.1f, 1f);
            body.transform.SetParent(chiller.transform);
            var hinge = new GameObject("Door");
            hinge.transform.SetParent(chiller.transform);
            leaf.transform.SetParent(hinge.transform);
            var door = hinge.AddComponent<FurnitureDoor>();
            door.assembly = hinge.transform;
            StoreRoadside.ModulePose(chiller.transform, out Vector3 at, out Quaternion rot, out Vector3 scale);
            Assert.AreEqual(chiller.transform.position, at);
            Assert.That(Quaternion.Angle(rot, chiller.transform.rotation), Is.LessThan(0.01f));
            Assert.AreEqual(1.1f, scale.y, 1e-4f);
            Assert.IsFalse(StoreRoadside.Moves(body.transform, chiller.transform));
            Assert.IsTrue(StoreRoadside.Moves(leaf.transform, chiller.transform));
        }
        finally { UnityEngine.Object.DestroyImmediate(chiller); }
    }

    [Test]
    public void TheFullStoresLight_ReadsItsOwn160MetreSquare()
    {
        // M3_BRIEF.md step 8: the texel at (u, v) is x = 50 + (u − .5)·160, z = −120 + (v − .5)·160.
        foreach (var (u, v) in new[] { (0f, 0f), (.5f, .5f), (1f, 1f), (.25f, .8f) })
        {
            Vector2 uv = StoreRoadside.MapUV(StoreRoadside.StoreLightFrame, new Vector3(50f + (u - .5f) * 160f, 3f, -120f + (v - .5f) * 160f));
            Assert.AreEqual(u, uv.x, 1e-4f);
            Assert.AreEqual(v, uv.y, 1e-4f);
        }
        Assert.AreEqual(3f, StoreRoadside.StoreLightFrame.MultiplyPoint3x4(new Vector3(60f, 3f, -150f)).y, 1e-4f, "heights unchanged");
        // M1 still reads the mini store's bake: the store's middle is the mini store's.
        Vector2 middle = StoreRoadside.MapUV(StoreRoadside.HalfFrame, StoreRoadside.StoreCentre);
        Assert.AreEqual(.5f, middle.x, 1e-4f);
        Assert.AreEqual(.5f, middle.y, 1e-4f);
    }

    [Test]
    public void EachLamp_LightsOnlyItsOwnRoom()
    {
        // The rooms are the ones on the walls (StoreShell.Rooms), not StoreMap.AreaAt's lines, which
        // sit half a metre off the west wall and the stockroom's: there a texel would take the wrong room.
        Assert.AreEqual("Office", StoreRoadside.LightGroup(new Vector3(10.4f, 0f, -130f)));
        Assert.IsFalse(StoreRoadside.Outdoors(new Vector3(10.4f, 0f, -130f)), "inside the west wall");
        Assert.AreEqual("Stockroom", StoreRoadside.LightGroup(new Vector3(40f, 0f, -175.4f)));
        Assert.AreEqual(StoreRoadside.OutsideGroup, StoreRoadside.LightGroup(new Vector3(9.6f, 0f, -130f)), "the west alley");
        Assert.AreEqual(StoreRoadside.OutsideGroup, StoreRoadside.LightGroup(new Vector3(50f, 0f, -108f)), "the pavement");
        Assert.AreEqual("Backstreet", StoreRoadside.LightGroup(new Vector3(17f, 0f, -160f)), "walled: its own");
        Assert.IsTrue(StoreRoadside.Outdoors(new Vector3(17f, 0f, -160f)), "but open to the sky");
        var lamps = new[] { new Vector3(55f, 3f, -147f), new Vector3(17f, 3f, -130f), new Vector3(50f, 5f, -90f) };   // sales floor, office, car park
        const int resolution = StoreRoadside.FieldResolution;
        StoreRoadside.LampField(lamps, resolution, out int[] nearest, out byte[] outdoors);
        int checkedRooms = 0, fellBack = 0;
        for (int y = 0; y < resolution; y++)
            for (int x = 0; x < resolution; x++)
            {
                int t = y * resolution + x;
                Vector3 p = StoreRoadside.FieldPoint(x, y, resolution);
                var room = StoreShell.RoomAt(p);
                Assert.AreEqual(room == null || room.Value.outdoors ? 255 : 0, outdoors[t], $"{room?.name} at {p}");
                string name = room?.name;
                int expected = name == "Sales floor" ? 0 : name == "Office" ? 1 : room == null ? 2 : -1;
                if (expected >= 0) { Assert.AreEqual(expected, nearest[t], $"{name ?? "outside"} at {p}"); checkedRooms++; continue; }
                // A room without lamps (the stockroom, the backstreet): the nearest lamp of all.
                int closest = Enumerable.Range(0, lamps.Length).OrderBy(i => new Vector2(lamps[i].x - p.x, lamps[i].z - p.z).sqrMagnitude).First();
                Assert.AreEqual(closest, nearest[t], $"{name} at {p}");
                fellBack++;
            }
        Assert.Greater(checkedRooms, 0);
        Assert.Greater(fellBack, 0);
        // Beside the office wall, the sales floor takes the sales floor's lamp, not the nearer office one;
        // inside the west wall, the office takes its own, not the alley's.
        Assert.AreEqual(0, nearest[Texel(new Vector3(26f, 0f, -130f), resolution)]);
        Assert.AreEqual(1, nearest[Texel(new Vector3(10.4f, 0f, -130f), resolution)]);
        Assert.AreEqual(0, outdoors[Texel(new Vector3(10.4f, 0f, -130f), resolution)]);
        StoreRoadside.LampField(new Vector3[0], 8, out int[] none, out _);
        Assert.IsTrue(none.All(i => i == -1), "no lamps: the mains alone");
    }

    static int Texel(Vector3 p, int resolution)
    {
        int x = Mathf.FloorToInt(((p.x - StoreRoadside.FieldCentre.x) / StoreRoadside.FieldSize + .5f) * resolution);
        int y = Mathf.FloorToInt(((p.z - StoreRoadside.FieldCentre.z) / StoreRoadside.FieldSize + .5f) * resolution);
        return y * resolution + x;
    }

    [Test]
    public void TheFullStoresLight_GoesOnCopies_AndLeavesTheMiniStoresAlone()
    {
        var shader = UnityEditor.AssetDatabase.LoadAssetAtPath<Shader>("Assets/!_Project/_Game/Sandbox/Shaders/RoadsideArt.shader");
        Assert.IsNotNull(shader);
        Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(shader), "the art's shader compiles (the full store's frame, M3)");
        var miniLight = new Texture2D(2, 2);
        var storeLight = new Texture2D(2, 2);
        var shop = new Texture2D(2, 2);
        var road = new Texture2D(2, 2);
        var art = new Material(shader);
        var other = new Material(Shader.Find("Hidden/InternalErrorShader"));
        var made = new System.Collections.Generic.Dictionary<Material, Material>();
        try
        {
            art.SetTexture("_Irradiance", miniLight);
            Material[] lit = StoreRoadside.StoreMaterials(new[] { art, other, null, art }, storeLight, shop, road, made);
            Assert.AreNotSame(art, lit[0]);
            Assert.AreSame(lit[0], lit[3], "one copy per material");
            Assert.AreSame(other, lit[1], "not Codex's: as it is");
            Assert.IsNull(lit[2]);
            Assert.AreSame(storeLight, lit[0].GetTexture("_Irradiance"));
            Assert.AreSame(shop, lit[0].GetTexture("_ShopReflection"));
            Assert.AreSame(road, lit[0].GetTexture("_RoadReflection"));
            Assert.AreSame(miniLight, art.GetTexture("_Irradiance"), "the asset keeps the mini store's light");
            Assert.AreSame(lit[0], StoreRoadside.StoreMaterials(new[] { art }, storeLight, shop, road, made)[0], "and keeps its copy");
        }
        finally
        {
            foreach (Material m in made.Values) UnityEngine.Object.DestroyImmediate(m);
            foreach (UnityEngine.Object o in new UnityEngine.Object[] { art, other, miniLight, storeLight, shop, road }) UnityEngine.Object.DestroyImmediate(o);
        }
    }

    [Test]
    public void TheStoresShell_IsReadFromWhereThePiecesHang()
    {
        var root = new GameObject("Supermarket");
        try
        {
            Transform room = new GameObject("Sales_Floor").transform;
            room.SetParent(root.transform);
            Transform folder = new GameObject("Architecture").transform;
            folder.SetParent(room);
            Transform wall = new GameObject("Finished_Wall_03").transform;
            wall.SetParent(folder);
            Transform body = new GameObject("Body").transform;
            body.SetParent(wall);
            Transform loose = new GameObject("Mesh").transform;
            loose.SetParent(room);
            Assert.AreEqual(StoreShell.Kind.Wall, StoreShell.KindOf(body), "from the wall it's part of");
            Assert.AreEqual(StoreShell.Kind.None, StoreShell.KindOf(loose), "the room's own folder says nothing");
            Assert.IsFalse(StoreShell.Moving(body));
            Transform door = new GameObject("Office_Door").transform;
            door.SetParent(room);
            door.gameObject.AddComponent<Rigidbody>();
            Transform panel = new GameObject("Panel").transform;
            panel.SetParent(door);
            Assert.IsTrue(StoreShell.Moving(panel), "what moves is the game's");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }

    static void Add(GameObject art, string name, float height, int materials)
    {
        var go = new GameObject(name);
        go.transform.SetParent(art.transform);
        var mesh = new Mesh { vertices = new[] { new Vector3(-2f, 0f, -0.5f), new Vector3(2f, height, 0.5f), new Vector3(0f, 0f, 0f) }, triangles = new[] { 0, 1, 2 } };
        mesh.RecalculateBounds();
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterials = new Material[materials];
    }
}
