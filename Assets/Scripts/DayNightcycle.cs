using UnityEngine;

public class DayNightCycle : MonoBehaviour
{
    [Header("Time Settings")]
    [Tooltip("Total time in minutes for a full 24-hour cycle. If night to day is 12 mins, set this to 24.")]
    public float fullDayLengthInMinutes = 24f;

    [Tooltip("Check this to automatically start the scene at midnight")]
    public bool startAtMidnight = true;

    void Start()
    {
        if (startAtMidnight)
        {
            // X = -90 degrees points the light straight up from below the ground (Pitch Black / Midnight)
            transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
        }
    }

    void Update()
    {
        // 1. Calculate how many degrees to rotate per second based on your 24-minute timer
        float degreesPerSecond = 360f / (fullDayLengthInMinutes * 60f);

        // 2. Rotate the light slowly around the X axis (pitch)
        transform.Rotate(Vector3.right * degreesPerSecond * Time.deltaTime);
    }
}