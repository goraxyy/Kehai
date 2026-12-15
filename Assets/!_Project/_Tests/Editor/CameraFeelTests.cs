using Kehai.Karen;
using NUnit.Framework;
using UnityEngine;

// The camera's feel (CameraFeel): the bob's shape, the switch, and that Karen's view of your
// head leaves the bob out.
public class CameraFeelTests
{
    const string Key = "Kehai.CameraFeel";
    bool hadKey;
    int before;

    [SetUp]
    public void Save()
    {
        hadKey = PlayerPrefs.HasKey(Key);
        before = PlayerPrefs.GetInt(Key, 1);
    }

    [TearDown]
    public void Restore()
    {
        if (hadKey) PlayerPrefs.SetInt(Key, before); else PlayerPrefs.DeleteKey(Key);
    }

    [Test]
    public void TheSwitch_IsOnByDefault_AndRemembered()
    {
        PlayerPrefs.DeleteKey(Key);
        Assert.IsTrue(CameraFeel.On);
        CameraFeel.On = false;
        Assert.IsFalse(CameraFeel.On);
        CameraFeel.On = true;
        Assert.IsTrue(CameraFeel.On);
    }

    [Test]
    public void TheHead_IsLowestAsTheFootLands_AndBackUpMidStep()
    {
        const float amp = 0.04f;
        Assert.That(CameraFeel.BobOffset(0f, 0, amp).y, Is.EqualTo(-amp).Within(1e-5f));
        Assert.That(CameraFeel.BobOffset(0.5f, 0, amp).y, Is.EqualTo(0f).Within(1e-5f));
        for (float p = 0f; p < 1f; p += 0.05f)
        {
            Vector3 o = CameraFeel.BobOffset(p, 1, amp);
            Assert.That(o.y, Is.InRange(-amp - 1e-5f, 1e-5f));
            Assert.That(Mathf.Abs(o.x), Is.LessThanOrEqualTo(amp * 0.5f + 1e-5f));
            Assert.That(o.z, Is.EqualTo(0f));
        }
    }

    [Test]
    public void TheSway_IsContinuousFromOneStepToTheNext()
    {
        const float amp = 0.04f;
        Vector3 endOfFirst = CameraFeel.BobOffset(0.9999f, 0, amp);
        Vector3 startOfSecond = CameraFeel.BobOffset(0f, 1, amp);
        Assert.That(Vector3.Distance(endOfFirst, startOfSecond), Is.LessThan(1e-3f));
        Assert.That(CameraFeel.BobOffset(0.5f, 0, amp).x, Is.EqualTo(-CameraFeel.BobOffset(0.5f, 1, amp).x).Within(1e-5f));
    }

    [Test]
    public void TheBob_GrowsWithPace_AndStopsWhenYouStop()
    {
        Assert.That(CameraFeel.BobFor(false, false, 0f, 4f), Is.EqualTo(0f));
        float crouch = CameraFeel.BobFor(false, true, 2.5f, 4f);
        float walk = CameraFeel.BobFor(false, false, 4f, 4f);
        float sprint = CameraFeel.BobFor(true, false, 6.5f, 4f);
        Assert.That(crouch, Is.LessThan(walk));
        Assert.That(walk, Is.LessThan(sprint));
        Assert.That(sprint, Is.EqualTo(CameraFeel.SprintBob).Within(1e-6f));
    }

    [Test]
    public void Easing_DoesNotDependOnTheFrameRate()
    {
        float a = 0f;
        for (int i = 0; i < 60; i++) a = CameraFeel.Ease(a, 6f, CameraFeel.FovRate, 1f / 60f);
        float b = 0f;
        for (int i = 0; i < 30; i++) b = CameraFeel.Ease(b, 6f, CameraFeel.FovRate, 1f / 30f);
        Assert.That(a, Is.EqualTo(b).Within(1e-3f));
        Assert.That(CameraFeel.Ease(2f, 6f, CameraFeel.FovRate, 0f), Is.EqualTo(2f), "a paused frame changes nothing");
    }

    [Test]
    public void TheMouseSmoothing_KeepsTheWholeTurn()
    {
        // One frame of a 10° flick, then stillness: the smoothed deltas add up to the same 10°.
        float smoothed = 0f, total = 0f;
        for (int i = 0; i < 120; i++)
        {
            smoothed = CameraFeel.SmoothLook(smoothed, i == 0 ? 10f : 0f, 1f / 60f);
            total += smoothed;
        }
        Assert.That(total, Is.EqualTo(10f).Within(0.75f));
        Assert.That(smoothed, Is.LessThan(1e-3f), "it settles within two seconds");
    }

    [Test]
    public void HerViewOfYourHead_LeavesTheBobOut()
    {
        const System.Reflection.BindingFlags Private = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var player = new GameObject("camera feel test player");
        try
        {
            player.AddComponent<CharacterController>();
            var root = new GameObject("root").transform;
            root.SetParent(player.transform, false);
            root.localPosition = new Vector3(0f, 1.6f, 0f);
            var eye = new GameObject("eye");
            eye.transform.SetParent(root, false);
            Camera view = eye.AddComponent<Camera>();
            // EditMode runs no Awake: wire what Awake would.
            var feel = player.AddComponent<CameraFeel>();
            typeof(CameraFeel).GetField("pose", Private).SetValue(feel, eye.transform);
            var presence = player.AddComponent<PlayerPresence>();
            typeof(PlayerPresence).GetField("view", Private).SetValue(presence, view);
            Vector3 still = presence.Head;

            Vector3 bob = new Vector3(0.01f, -0.04f, 0f);
            typeof(CameraFeel).GetField("applied", Private).SetValue(feel, bob);
            eye.transform.localPosition += bob;

            Assert.That(Vector3.Distance(eye.transform.position, still), Is.GreaterThan(0.03f), "the camera moved");
            Assert.That(Vector3.Distance(presence.Head, still), Is.LessThan(1e-5f), "her view of your head didn't");
        }
        finally
        {
            Object.DestroyImmediate(player);
        }
    }
}
