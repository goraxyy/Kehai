using UnityEngine;

// The camera's feel (release plan, milestone 1): a head bob timed to your footsteps, a slightly
// wider view while you sprint, and a light smoothing of the mouse. One switch in Settings
// (Mouse → Camera motion) turns all three on or off; it's on by default.
//
// Presentation only:
// - it never runs in batch mode or in an edition without UI, so ablations and batch checks are
//   untouched (a bot in a built game, like the frame bench's walk, does get it);
// - Karen's eye-to-eye sight reads the player's head without the bob (PlayerPresence.Head), so
//   the switch can't change what she sees;
// - it follows PlayerScreenFx's pattern: last frame's offset comes off in Update, this frame's
//   goes on in LateUpdate, so the camera never drifts and crouching keeps its height. The view's
//   widening is added and taken off the same way, so anything else that sets the camera's field
//   of view (the F2 replay borrows Camera.main) keeps its own value.
[DefaultExecutionOrder(-50), DisallowMultipleComponent]
public sealed class CameraFeel : MonoBehaviour
{
    const string Key = "Kehai.CameraFeel";

    public static bool On
    {
        get => PlayerPrefs.GetInt(Key, 1) == 1;
        set => PlayerPrefs.SetInt(Key, value ? 1 : 0);
    }

    // How far the head dips at each pace (metres), at full speed.
    public const float WalkBob = 0.028f, SprintBob = 0.045f, CrouchBob = 0.012f;
    // How fast the bob fades in and out (metres a second): about a fifth of a second at a sprint.
    public const float BobFade = 0.25f;
    // Degrees added to the view while sprinting, and how quickly it eases there (per second).
    public const float SprintFovGain = 6f, FovRate = 6f;
    // The mouse smoothing's sharpness (per second): about 30 ms of lag, a light touch.
    public const float LookSharpness = 35f;

    PlayerMotor motor;
    PlayerEffects effects;
    CharacterController controller;
    Camera view;
    Transform pose;
    Vector3 applied;
    float amplitude, progress, fovBoost, appliedFov;
    int parity;

    // The bob as it stands this frame, in world space: PlayerPresence takes it off her view of you.
    public Vector3 WorldOffset => pose != null && pose.parent != null ? pose.parent.TransformVector(applied) : applied;

    public static bool Wanted(GameObject player) =>
        !Application.isBatchMode && Edition.ShowUI && player.GetComponentInChildren<Camera>() != null;

    void Awake()
    {
        motor = GetComponent<PlayerMotor>();
        effects = GetComponent<PlayerEffects>();
        controller = GetComponent<CharacterController>();
        view = GetComponentInChildren<Camera>();
        if (motor == null || view == null) { enabled = false; return; }
        pose = view.transform;
    }

    void OnDisable()
    {
        RemoveOffset();
        fovBoost = 0f;
    }

    void Update() => RemoveOffset();

    void RemoveOffset()
    {
        if (pose != null) pose.localPosition -= applied;
        applied = Vector3.zero;
        if (view != null && appliedFov != 0f) view.fieldOfView -= appliedFov;
        appliedFov = 0f;
    }

    void LateUpdate()
    {
        if (motor == null || view == null) return;
        float dt = Time.deltaTime;   // 0 while the Esc menu pauses the game
        bool on = On;
        bool grounded = controller == null || controller.isGrounded;
        bool stunned = effects != null && effects.Stunned;
        bool sprinting = motor.IsSprinting() && motor.IsMoving;

        // Keep the last step's phase when you stop, so the bob fades out instead of jumping.
        if (motor.IsMoving && grounded)
        {
            progress = motor.StepProgress;
            parity = motor.Steps & 1;
        }
        float target = on && grounded && !stunned
            ? BobFor(sprinting, motor.IsCrouching, motor.PlanarSpeed, motor.walkSpeed)
            : 0f;
        amplitude = Mathf.MoveTowards(amplitude, target, dt * BobFade);
        applied = BobOffset(progress, parity, amplitude);
        pose.localPosition += applied;

        float fovTarget = on && sprinting && !stunned ? SprintFovGain : 0f;
        fovBoost = Ease(fovBoost, fovTarget, FovRate, dt);
        if (fovBoost > 0.001f)
        {
            view.fieldOfView += fovBoost;
            appliedFov = fovBoost;
        }
    }

    // The dip at full speed for the pace, scaled down when you're slower than a walk.
    public static float BobFor(bool sprinting, bool crouching, float speed, float walkSpeed)
    {
        if (speed < 0.1f) return 0f;
        float full = sprinting ? SprintBob : crouching ? CrouchBob : WalkBob;
        return full * Mathf.Clamp01(speed / Mathf.Max(0.01f, walkSpeed));
    }

    // progress: how far through the current step (0 = the foot lands). The head is lowest as the
    // foot lands and back up mid-step; it sways a little to the side of the foot, once per two steps.
    public static Vector3 BobOffset(float progress, int parity, float amplitude)
    {
        float p = Mathf.Repeat(progress, 1f);
        float y = -amplitude * (0.5f + 0.5f * Mathf.Cos(2f * Mathf.PI * p));
        float x = 0.5f * amplitude * Mathf.Sin(Mathf.PI * (p + (parity & 1)));
        return new Vector3(x, y, 0f);
    }

    // Frame-rate independent easing towards a target.
    public static float Ease(float from, float to, float rate, float dt) =>
        from + (to - from) * (1f - Mathf.Exp(-rate * Mathf.Max(0f, dt)));

    // The mouse's smoothed delta: an easing of each frame's delta, so the total turn is kept.
    public static float SmoothLook(float smoothed, float raw, float dt) => Ease(smoothed, raw, LookSharpness, dt);
}
