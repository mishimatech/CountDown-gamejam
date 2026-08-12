using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Target & Positioning")]
    public Transform playerTarget;

    // An offset that gives you that isometric/2.5D Zelda style look
    // Example: (0, 8, -6) gives a high-angle top-down view
    public Vector3 offset = new Vector3(0f, 8f, -6f);

    [Header("Camera Smoothing")]
    public float smoothSpeed = 5f;

    void LateUpdate()
    {
        if (playerTarget == null) return;

        // Calculate the target position based on player + the fixed offset
        Vector3 targetPosition = playerTarget.position + offset;

        // Smoothly interpolate between current camera position and the target position
        transform.position = Vector3.Lerp(transform.position, targetPosition, smoothSpeed * Time.deltaTime);

        // Always look at the player
        transform.LookAt(playerTarget);
    }
}