using System;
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
