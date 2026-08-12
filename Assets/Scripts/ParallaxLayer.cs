using UnityEngine;

/// <summary>
/// Drifts a background layer with the camera so it reads as further away than it
/// really is. The camera is perspective, so distant geometry already parallaxes on
/// its own - this just lets you push the effect past what the actual Z distance gives,
/// without having to place scenery kilometres away.
/// </summary>
public class ParallaxLayer : MonoBehaviour
{
    [Range(0f, 1f)]
    [Tooltip("0 = fixed in the world like normal scenery. 1 = locked to the camera, reading as infinitely far away.")]
    public float followAmount = 0.5f;

    [Header("Axes")]
    public bool followX = true;
    public bool followY = true;
    public bool followZ = false;

    private Transform cam;
    private Vector3 startPos;
    private Vector3 camStartPos;
    private bool ready;

    void OnEnable()
    {
        startPos = transform.position;

        if (Camera.main != null)
        {
            cam = Camera.main.transform;
            camStartPos = cam.position;
            ready = true;
        }
    }

    // Runs after CameraFollow via the execution order set on this script, so the
    // layer uses this frame's camera position rather than lagging a frame behind.
    void LateUpdate()
    {
        if (!ready)
        {
            if (Camera.main == null) return;
            cam = Camera.main.transform;
            camStartPos = cam.position;
            ready = true;
        }

        Vector3 d = cam.position - camStartPos;

        transform.position = startPos + new Vector3(
            followX ? d.x * followAmount : 0f,
            followY ? d.y * followAmount : 0f,
            followZ ? d.z * followAmount : 0f);
    }
}
