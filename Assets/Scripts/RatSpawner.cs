using System.Collections;
using UnityEngine;

public class RatSpawner : MonoBehaviour
{
    [Header("Spawn Settings")]
    public GameObject ratPrefab;
    [Tooltip("Maximum number of rats allowed in the room at once")]
    public int maxRats = 3;

    [Header("Timing")]
    public float minSpawnTime = 4f;
    public float maxSpawnTime = 8f;

    void Start()
    {
        // Start the infinite spawning loop when the game begins
        StartCoroutine(SpawnRoutine());
    }

    IEnumerator SpawnRoutine()
    {
        while (true) // This makes it loop forever
        {
            // Pick a random time to wait before trying to spawn the next rat
            float waitTime = Random.Range(minSpawnTime, maxSpawnTime);
            yield return new WaitForSeconds(waitTime);

            // Count how many rats are currently in the scene
            Rat[] currentRats = FindObjectsOfType<Rat>();

            // Only spawn a new one if we haven't hit our limit
            if (currentRats.Length < maxRats && ratPrefab != null)
            {
                Instantiate(ratPrefab, transform.position, Quaternion.identity);
            }
        }
    }
}