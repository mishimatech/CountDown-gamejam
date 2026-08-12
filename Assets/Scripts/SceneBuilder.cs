using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SceneBuilder : MonoBehaviour
{
    [Header("Drop Settings")]
    public float dropHeight = 15f;
    public float dropDuration = 0.6f;
    public float staggerTime = 0.05f;
    public AnimationCurve dropCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Player Settings")]
    [Tooltip("Drag your Player GameObject here")]
    public GameObject player;

    private Dictionary<Transform, Vector3> targetPositions = new Dictionary<Transform, Vector3>();
    private List<Transform> pieces = new List<Transform>();

    void Start()
    {
        // 1. Temporarily disable the camera follow script
        CameraFollow camScript = Camera.main.GetComponent<CameraFollow>();
        if (camScript != null)
        {
            camScript.enabled = false;
        }

        // 2. Temporarily disable the player so they don't fall or move
        if (player != null)
        {
            player.GetComponent<Rigidbody>().useGravity = false;
            player.GetComponent<PlayerController>().enabled = false;

            // Teleport the player up with the rest of the room
            player.transform.position += Vector3.up * dropHeight;
        }

        // 3. Gather all environment pieces
        foreach (Transform child in transform)
        {
            pieces.Add(child);
            targetPositions[child] = child.position;
            child.position += Vector3.up * dropHeight;
        }

        StartCoroutine(BuildScene());
    }

    IEnumerator BuildScene()
    {
        yield return new WaitForSeconds(0.5f);

        // 4. Drop environment pieces first
        foreach (Transform piece in pieces)
        {
            StartCoroutine(DropPiece(piece, targetPositions[piece]));
            yield return new WaitForSeconds(staggerTime);
        }

        // 5. Drop the player in last!
        if (player != null)
        {
            Vector3 playerTargetPos = player.transform.position - (Vector3.up * dropHeight);
            yield return new WaitForSeconds(0.5f);
            yield return StartCoroutine(DropPiece(player.transform, playerTargetPos));

            // 6. Re-enable player movement and gravity
            player.GetComponent<Rigidbody>().useGravity = true;
            player.GetComponent<PlayerController>().enabled = true;
        }

        // 7. Re-enable the camera follow script now that the player has landed
        CameraFollow cam = Camera.main.GetComponent<CameraFollow>();
        if (cam != null)
        {
            cam.enabled = true;
        }
    }

    IEnumerator DropPiece(Transform piece, Vector3 targetPos)
    {
        float timeElapsed = 0f;
        Vector3 startPos = piece.position;

        while (timeElapsed < dropDuration)
        {
            timeElapsed += Time.deltaTime;
            float t = timeElapsed / dropDuration;
            float curveValue = dropCurve.Evaluate(t);
            piece.position = Vector3.LerpUnclamped(startPos, targetPos, curveValue);
            yield return null;
        }
        piece.position = targetPos;
    }
}