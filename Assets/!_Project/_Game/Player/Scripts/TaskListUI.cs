using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shift checklist in the corner of the screen. Redraws only when something actually
// changes rather than every frame; F hides and shows it.
//
// Its canvas (with the crosshair) is set in the scene to constant pixels: 20-pixel text in a
// 340 × 210 panel on any screen, so on a 2880 × 1800 Retina screen it was tiny (the owner, 29
// November). It now grows with the screen's height: 1.25 times its scene size at 1080p, about
// twice it at 1800.
public class TaskListUI : MonoBehaviour
{
    [Header("References")]
    public TaskManager taskManager;
    public ShiftManager shiftManager;
    public CanvasGroup panel;
    public TextMeshProUGUI text;

    [Header("Input")]
    public KeyCode toggleKey = KeyCode.C;

    [Header("Appearance")]
    public string headerWhenIdle = "OFF SHIFT";

    bool visible = true;
    CanvasScaler scaler;
    int scaledFor = -1;

    // The HUD canvas's scale for a screen this tall: 1.25 at 1080, never below 1.
    public static float HudScale(int screenHeight) => Mathf.Max(1f, screenHeight / 1080f * 1.25f);
    public bool Visible => visible;
    readonly StringBuilder builder = new StringBuilder();
    int lastWholeSecond = -1;

    void Awake()
    {
        if (!Edition.ShowUI) { enabled = false; return; }
        if (taskManager == null) taskManager = FindAnyObjectByType<TaskManager>();
        if (shiftManager == null) shiftManager = FindAnyObjectByType<ShiftManager>();
    }

    void OnEnable()
    {
        if (!Edition.ShowUI) return;
        if (taskManager != null) taskManager.Changed += Redraw;
        if (shiftManager != null) shiftManager.ShiftStateChanged += Redraw;
        Redraw();
    }

    void OnDisable()
    {
        if (taskManager != null) taskManager.Changed -= Redraw;
        if (shiftManager != null) shiftManager.ShiftStateChanged -= Redraw;
    }

    void Update()
    {
        FitToScreen();
        if (Input.GetKeyDown(toggleKey) && !GamePause.Paused)
        {
            visible = FirstShiftGuide.WantsTaskList || !visible;
            ApplyVisibility();
            if (visible) GameEvents.RaiseTaskListOpened();
        }

        // The clock is the only thing that needs a periodic redraw, and only once a second.
        if (shiftManager != null && shiftManager.IsShiftActive)
        {
            int whole = Mathf.CeilToInt(shiftManager.TimeRemaining);
            if (whole != lastWholeSecond)
            {
                lastWholeSecond = whole;
                Redraw();
            }
        }
    }

    void FitToScreen()
    {
        if (Screen.height == scaledFor) return;
        scaledFor = Screen.height;
        if (scaler == null) scaler = GetComponentInParent<CanvasScaler>();
        if (scaler == null && panel != null) scaler = panel.GetComponentInParent<CanvasScaler>();
        if (scaler == null || scaler.uiScaleMode != CanvasScaler.ScaleMode.ConstantPixelSize) return;
        scaler.scaleFactor = HudScale(Screen.height);
    }

    void ApplyVisibility()
    {
        if (panel == null) return;
        panel.alpha = visible ? 1f : 0f;
        panel.blocksRaycasts = visible;
    }

    void Redraw()
    {
        if (text == null) return;

        builder.Clear();

        if (shiftManager != null && shiftManager.IsShiftActive)
        {
            int remaining = Mathf.Max(0, Mathf.CeilToInt(shiftManager.TimeRemaining));
            builder.AppendLine($"<b>SHIFT {shiftManager.ShiftNumber}</b>");
            // Karen's overtime (0.3.0): the time clock stopped, and the countdown with it.
            if (shiftManager.IsFrozen)
                builder.AppendLine($"Time left  <b>{remaining / 60:0}:{remaining % 60:00}</b>  <color=#FF6F61>Clock stopped</color>");
            else
                builder.AppendLine($"Time left  <b>{remaining / 60:0}:{remaining % 60:00}</b>");
            if (shiftManager.AwaitingAnnouncement)
                builder.AppendLine("<i>Closing time - announce it on the PA</i>");
            else if (!shiftManager.CustomersAllowed)
                builder.AppendLine("<i>Store closed - clock out</i>");
        }
        else
        {
            builder.AppendLine(shiftManager != null && shiftManager.CareerComplete ? "<b>CAREER COMPLETE — FOUR NIGHTS DONE</b>" : $"<b>{headerWhenIdle}</b>");
            float full = shiftManager != null ? shiftManager.shiftDurationSeconds : 0f;
            int whole = Mathf.CeilToInt(full);
            builder.AppendLine($"Shift length  {whole / 60:0}:{whole % 60:00}");
            builder.AppendLine(shiftManager != null && shiftManager.CareerComplete ? "<i>Return to the main menu for a new career</i>" : "<i>Clock in at the puncher</i>");
        }

        builder.AppendLine();

        if (taskManager == null || !taskManager.HasTasks)
        {
            builder.AppendLine("No tasks");
        }
        else
        {
            foreach (TaskManager.ShiftTask task in taskManager.Tasks)
            {
                // TMP renders <s> as a strikethrough, which is how a finished task reads.
                // Restocking and trash are live states, so they come back if a customer
                // empties a shelf or uses the bin again.
                if (task.IsComplete)
                    builder.AppendLine($"<s>{task}</s>");
                else
                    builder.AppendLine(task.ToString());
            }

            if (shiftManager != null && !shiftManager.CanClockOut)
                builder.AppendLine(taskManager.AllComplete
                    ? "\n<i>Customers are still in the store</i>"
                    : "\n<i>Finish all tasks to clock out</i>");
        }

        builder.Append($"\n<size=70%>[{toggleKey}] hide</size>");
        text.text = builder.ToString();
    }
}
