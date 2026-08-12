using UnityEngine;
using UnityEngine.Events;

public class GameTimeManager : MonoBehaviour
{
    [Header("Round Length")]
    [Tooltip("Real-world seconds the round lasts. The minute hand completes exactly one full sweep over this same span.")]
    public float totalRealSeconds = 120f;

    [Tooltip("In-game hours passed during the round. Keep this at 1 so the dial, the hour hand and the digital time all agree.")]
    public float totalInGameHours = 1f;

    [Header("Clock Hands")]
    [Tooltip("The minute hand transform. Drag 'minute' from the Environment here.")]
    public Transform minuteHand;
    [Tooltip("Optional hour hand. Sweeps 1/12th of a circle per in-game hour.")]
    public Transform hourHand;
    [Tooltip("Local axis the hands spin on. The dial art is built on Z.")]
    public Vector3 handRotationAxis = new Vector3(0, 0, 1);
    [Tooltip("Degrees the minute hand sweeps over the whole round. Flip the sign if it runs backwards.")]
    public float handSweepDegrees = 360f;

    [Header("Game End")]
    [Tooltip("Panel shown when the round ends.")]
    public GameObject gameEndUI;
    [Tooltip("Freeze the game when the round ends.")]
    public bool freezeTimeOnEnd = true;
    [Tooltip("Hook score, audio, extra UI, etc. here.")]
    public UnityEvent onGameEnd;

    [Header("Start Time")]
    public int startHour = 12;
    public int startMinute = 0;

    [Header("Current Time (read only)")]
    public int currentHour;
    public int currentMinute;

    // Other scripts can check this the same way they check PauseMenuManager.isPaused
    public static bool gameHasEnded = false;

    private float timeElapsed = 0f;
    private Quaternion minuteHandStart;
    private Quaternion hourHandStart;
    private bool hasEnded = false;

    void Start()
    {
        // Static state survives scene loads, so clear it for the new round
        gameHasEnded = false;
        hasEnded = false;
        timeElapsed = 0f;

        currentHour = startHour;
        currentMinute = startMinute;

        // Remember the authored poses so sweeps are measured from them
        if (minuteHand != null) minuteHandStart = minuteHand.localRotation;
        if (hourHand != null) hourHandStart = hourHand.localRotation;
    }

    void Update()
    {
        if (hasEnded) return;

        timeElapsed += Time.deltaTime;

        float progress = Mathf.Clamp01(timeElapsed / Mathf.Max(totalRealSeconds, 0.0001f));

        ApplyClock(progress);

        if (timeElapsed >= totalRealSeconds)
        {
            TriggerMidnight();
        }
    }

    /// <summary>
    /// Everything the clock shows is derived from one progress value rather than
    /// accumulated per frame, so the hands and the digital time can never drift
    /// apart from each other or from the end of the round.
    /// </summary>
    private void ApplyClock(float progress)
    {
        if (minuteHand != null)
        {
            minuteHand.localRotation = minuteHandStart * Quaternion.AngleAxis(handSweepDegrees * progress, handRotationAxis);
        }

        float inGameHoursElapsed = progress * totalInGameHours;

        if (hourHand != null)
        {
            // A real hour hand covers the full dial once every 12 hours
            hourHand.localRotation = hourHandStart * Quaternion.AngleAxis(handSweepDegrees * (inGameHoursElapsed / 12f), handRotationAxis);
        }

        int totalMinutes = startHour * 60 + startMinute + Mathf.FloorToInt(inGameHoursElapsed * 60f);
        currentMinute = ((totalMinutes % 60) + 60) % 60;
        int h = (totalMinutes / 60) % 12;
        currentHour = (h == 0) ? 12 : h;
    }

    private void TriggerMidnight()
    {
        if (hasEnded) return;
        hasEnded = true;
        gameHasEnded = true;

        // Land the hands exactly on the finish line
        ApplyClock(1f);

        Debug.Log("MIDNIGHT REACHED! The clock survived the night.");

        if (gameEndUI != null)
        {
            gameEndUI.SetActive(true);
        }

        if (onGameEnd != null)
        {
            onGameEnd.Invoke();
        }

        if (freezeTimeOnEnd)
        {
            Time.timeScale = 0f;
        }

        enabled = false;
    }
}
