using System.Collections.Generic;
using System.Linq;
using Kehai.Look;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// 28 November: anti-aliasing on, the film look and FPS switches, and stock that stands a little
// off true as if put there by hand.
public sealed class Kehai052LookTests
{
    [Test]
    public void AntiAliasing_IsOnAtEveryQuality()
    {
        Assert.AreEqual(AntialiasingMode.SubpixelMorphologicalAntiAliasing, ScreenExtras.AntialiasingFor(DisplaySettings.Quality.High));
        Assert.AreEqual(AntialiasingMode.SubpixelMorphologicalAntiAliasing, ScreenExtras.AntialiasingFor(DisplaySettings.Quality.Medium));
        Assert.AreEqual(AntialiasingMode.FastApproximateAntialiasing, ScreenExtras.AntialiasingFor(DisplaySettings.Quality.Low));
        Assert.AreEqual(AntialiasingQuality.High, ScreenExtras.SmaaQualityFor(DisplaySettings.Quality.High));
    }

    [Test]
    public void TheFilmLook_SitsUnderTheScenesOwnVolume()
    {
        // The burnout's vignette and the stun's blur are on the scene's volume (priority 0); they win.
        Assert.Less(ScreenExtras.FilmPriority, 0f);
        Assert.IsFalse(ScreenExtras.IsFilmVolume(null));
    }

    [Test]
    public void ABanner_HangsMidAisle_AcrossTheWay_ClearOfSignsAndLamps()
    {
        AisleBanners.Run R(float x, float z) => new AisleBanners.Run { Centre = new Vector3(x, 1f, z), Size = new Vector3(4f, 2f, 1f) };
        // Two facing runs along x, 5 m apart: one banner between them, facing along the aisle.
        var spots = AisleBanners.Spots(new[] { R(0f, 0f), R(0f, 5f) }, new Vector3[0], new Vector3[0]);
        Assert.AreEqual(1, spots.Count);
        Assert.That(spots[0].at.z, Is.EqualTo(2.5f).Within(1e-4f));
        Assert.AreEqual(Vector3.right, spots[0].facing);
        Assert.That(spots[0].shelfTop, Is.EqualTo(2f).Within(1e-4f));
        // A sign over that spot: no banner (sliding along the aisle doesn't clear it).
        Assert.AreEqual(0, AisleBanners.Spots(new[] { R(0f, 0f), R(0f, 5f) }, new[] { new Vector3(1f, 4f, 2.5f) }, new Vector3[0]).Count);
        // A ceiling lamp over the middle: the banner slides along the aisle to clear it.
        var slid = AisleBanners.Spots(new[] { R(0f, 0f), R(0f, 5f) }, new Vector3[0], new[] { new Vector3(0f, 5f, 2.5f) });
        Assert.AreEqual(1, slid.Count);
        Assert.That(Mathf.Abs(slid[0].at.x), Is.EqualTo(1.25f).Within(1e-4f));
        // Something standing between them: not a pathway.
        Assert.IsFalse(AisleBanners.Spots(new[] { R(0f, 0f), R(0f, 5f), R(0f, 2.5f) }, new Vector3[0], new Vector3[0]).Any(s => Mathf.Approximately(s.at.z, 2.5f)));
        // Banners keep apart: three aisles 5 m apart side by side give two, 10 m apart.
        var row = AisleBanners.Spots(new[] { R(0f, 0f), R(0f, 5f), R(0f, 10f), R(0f, 15f) }, new Vector3[0], new Vector3[0]);
        Assert.AreEqual(2, row.Count);
        Assert.GreaterOrEqual(Mathf.Abs(row[1].at.z - row[0].at.z), AisleBanners.Apart);
        Assert.AreEqual("Daikon radish", AisleBanners.Display("a daikon radish"));
        Assert.AreEqual("Pack of croissants", AisleBanners.Display("a pack of croissants"));
        Assert.AreEqual("Koka-Kora", AisleBanners.Display("Koka-Kora"));
    }

    [Test]
    public void ARetinaScreen_IsDrawnSmallerAndScaledUp_ASmallOneIsnt()
    {
        // 2880 x 1688 on High: drawn at about 1440p's pixel count (the balanced High, 30 November).
        float s = DisplaySettings.PixelCapScale(2880, 1688, DisplaySettings.Quality.High);
        Assert.That(2880f * 1688f * s * s, Is.EqualTo(DisplaySettings.MaxPixels[2]).Within(1e3f));
        Assert.AreEqual(1f, DisplaySettings.PixelCapScale(1920, 1080, DisplaySettings.Quality.High));
        Assert.Less(DisplaySettings.PixelCapScale(1920, 1080, DisplaySettings.Quality.Low), 1f);
        // High stretches plainly (30 November); Medium and Low keep FSR.
        Assert.AreEqual(UpscalingFilterSelection.Linear, DisplaySettings.UpscalerFor(DisplaySettings.Quality.High));
        Assert.AreEqual(UpscalingFilterSelection.FSR, DisplaySettings.UpscalerFor(DisplaySettings.Quality.Medium));
        // Ambient occlusion on Very High only.
        Assert.IsTrue(DisplaySettings.AmbientOcclusionFor(DisplaySettings.Quality.VeryHigh));
        Assert.IsFalse(DisplaySettings.AmbientOcclusionFor(DisplaySettings.Quality.High));
    }

    [Test]
    public void Outlines_AreDrawnOnlyInViewAndNear()
    {
        // 29 November: every lit shelf unit was drawn every frame, wherever it was (6 fps).
        var go = new GameObject("eye");
        try
        {
            var eye = go.AddComponent<Camera>();
            Plane[] planes = GeometryUtility.CalculateFrustumPlanes(eye);
            Assert.IsTrue(HighlightOutlines.CanShow(new Bounds(new Vector3(0f, 0f, 5f), Vector3.one), Vector3.zero, planes));
            Assert.IsFalse(HighlightOutlines.CanShow(new Bounds(new Vector3(0f, 0f, -5f), Vector3.one), Vector3.zero, planes), "behind you");
            Assert.IsFalse(HighlightOutlines.CanShow(new Bounds(new Vector3(0f, 0f, HighlightOutlines.MaxDistance + 5f), Vector3.one), Vector3.zero, planes), "too far");
        }
        finally { Object.DestroyImmediate(go); }
    }

    [Test]
    public void AShelfUnitsOutline_IsOneBoxRoundIt()
    {
        // 29 November: a dozen boards and tags at about 3 ms each, so a BoundingBox outline is one box.
        var root = new GameObject("unit");
        var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var tag = GameObject.CreatePrimitive(PrimitiveType.Cube);
        try
        {
            board.transform.SetParent(root.transform, false);
            board.transform.localScale = new Vector3(2f, 0.02f, 0.5f);
            tag.transform.SetParent(root.transform, false);
            tag.transform.localPosition = new Vector3(0f, 1f, 0f);
            root.transform.SetPositionAndRotation(new Vector3(10f, 0f, 5f), Quaternion.Euler(0f, 90f, 0f));
            var outline = root.AddComponent<OutlineHighlight>();
            outline.shape = OutlineHighlight.OutlineShape.BoundingBox;
            Assert.IsTrue(HighlightOutlines.BoxOf(outline, out Matrix4x4 box));
            Bounds world = HighlightOutlines.WorldBounds(box);
            // Turned 90°: the 2 m board runs along z, the tag lifts the top to 1.5 m.
            Assert.AreEqual(2f, world.size.z, 0.01f);
            Assert.AreEqual(1f, world.size.x, 0.01f);
            Assert.AreEqual(1.5f, world.max.y, 0.01f);
            Assert.AreEqual(10f, world.center.x, 0.01f);
        }
        finally { Object.DestroyImmediate(root); }
    }

    [Test]
    public void TheTaskList_GrowsWithTheScreen()
    {
        // 29 November: constant pixels made it tiny on a Retina screen.
        Assert.AreEqual(1.25f, TaskListUI.HudScale(1080), 1e-4f);
        Assert.AreEqual(1800f / 1080f * 1.25f, TaskListUI.HudScale(1800), 1e-4f);
        Assert.AreEqual(1f, TaskListUI.HudScale(600));
    }

    [Test]
    public void VeryHigh_DrawsEveryPixel_WithHighsAntialiasing()
    {
        // 29 November: the Retina screen at its full size, nothing scaled up; and a 4K one too.
        Assert.AreEqual(1f, DisplaySettings.PixelCapScale(2880, 1800, DisplaySettings.Quality.VeryHigh));
        Assert.AreEqual(1f, DisplaySettings.PixelCapScale(3840, 2160, DisplaySettings.Quality.VeryHigh));
        Assert.AreEqual(AntialiasingQuality.High, ScreenExtras.SmaaQualityFor(DisplaySettings.Quality.VeryHigh));
        Assert.AreEqual(AntialiasingMode.SubpixelMorphologicalAntiAliasing, ScreenExtras.AntialiasingFor(DisplaySettings.Quality.VeryHigh));
        Assert.Less(DisplaySettings.SmallMeshPercent[3], DisplaySettings.SmallMeshPercent[2]);
        Assert.AreEqual("Very High", DisplaySettings.Label(DisplaySettings.Quality.VeryHigh));
        // Saved as a number: the older three keep theirs.
        Assert.AreEqual(2, (int)DisplaySettings.Quality.High);
        Assert.AreEqual(3, (int)DisplaySettings.Quality.VeryHigh);
    }

    [Test]
    public void AStoreDoor_GetsTrimRoundItsLeaf_UpToItsOpening()
    {
        // A 1.84 m leaf (0.03 to 2.43 m) in a 2 m opening 2.5 m tall: a strip each side, one on top.
        var pieces = KarenFixtures.TrimPieces(0.92f, -1.2f, 1.2f, -1f, 1f, 1.27f);
        Assert.AreEqual(3, pieces.Count);
        Assert.That(pieces[0].size.x, Is.EqualTo(0.08f).Within(1e-4f));
        Assert.That(pieces[0].centre.x, Is.EqualTo(-0.96f).Within(1e-4f));
        Assert.That(pieces[1].centre.x, Is.EqualTo(0.96f).Within(1e-4f));
        Assert.That(pieces[2].size.y, Is.EqualTo(0.07f).Within(1e-4f));
        Assert.AreEqual(0, KarenFixtures.TrimPieces(1f, -1f, 1f, -1f, 1f, 1f).Count, "a leaf that fills its opening: nothing");
    }

    [Test]
    public void Stock_StandsALittleOffTrue_TheSameEveryTime()
    {
        var yaws = new HashSet<int>();
        for (int i = 0; i < 200; i++)
        {
            var at = new Vector3(12.34f + i * 0.31f, 1.2f + (i % 4) * 0.4f, -56.7f - i * 0.17f);
            ShelfSlot.Jitter(at, out Vector2 offset, out float yaw);
            Assert.LessOrEqual(Mathf.Abs(offset.x), ShelfSlot.JitterSide + 1e-6f);
            Assert.LessOrEqual(Mathf.Abs(offset.y), ShelfSlot.JitterDepth + 1e-6f);
            Assert.LessOrEqual(Mathf.Abs(yaw), ShelfSlot.JitterYaw + 1e-4f);
            ShelfSlot.Jitter(at, out Vector2 again, out float yawAgain);
            Assert.AreEqual(offset, again, "the same place, the same look");
            Assert.AreEqual(yaw, yawAgain);
            yaws.Add(Mathf.RoundToInt(yaw));
        }
        Assert.GreaterOrEqual(yaws.Count, 7, "turns spread over the range (-4..4 degrees), not all one way");
    }
}
