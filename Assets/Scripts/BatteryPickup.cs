using UnityEngine;

public class BatteryPickup : MonoBehaviour
{
    public float spinSpeed = 100f;

    void Update()
    {
        transform.Rotate(0, spinSpeed * Time.deltaTime, 0);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerController player = other.GetComponent<PlayerController>();
            if (player != null)
            {
                // Only destroy the battery if the player successfully pockets it!
                if (player.AddBattery())
                {
                    Destroy(gameObject);
                }
            }
        }
    }
}