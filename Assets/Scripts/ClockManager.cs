using UnityEngine;
using UnityEngine.UI; // Required for the Slider UI
using UnityEngine.SceneManagement;

public class ClockManager : MonoBehaviour
{
    [Header("Energy Settings")]
    public float maxEnergy = 100f;
    public float currentEnergy;
    [Tooltip("How much energy is lost per second")]
    public float baseDepletionRate = 2f;

    [Header("UI References")]
    public Slider energySlider;

    [Header("Gear Visuals")]
    [Tooltip("Drag the 3D gears from your environment here")]
    public Transform[] clockGears;
    [Tooltip("Which axis the gears should spin on (X, Y, or Z)")]
    public Vector3 rotationAxis = new Vector3(0, 0, 1);
    public float maxGearSpeed = 100f;

    void Start()
    {
        currentEnergy = maxEnergy;

        // Initialize the UI slider
        if (energySlider != null)
        {
            energySlider.maxValue = maxEnergy;
            energySlider.value = currentEnergy;
        }
    }

    void Update()
    {
        // Update still runs while timeScale is 0, so without this the "out of energy"
        // reload below would fire straight over the end-of-round screen.
        if (GameTimeManager.gameHasEnded) return;

        // 1. Drain Energy
        if (currentEnergy > 0)
        {
            currentEnergy -= baseDepletionRate * Time.deltaTime;
            currentEnergy = Mathf.Clamp(currentEnergy, 0, maxEnergy);

            // Update the UI Bar
            if (energySlider != null)
            {
                energySlider.value = currentEnergy;
            }

            // 2. Rotate the physical gears in the room
            RotateGears();
        }
        else if(currentEnergy <= 0f)
        {
            // Reset time before reloading or the fresh scene comes up frozen
            Time.timeScale = 1f;
            PauseMenuManager.isPaused = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

    }

    private void RotateGears()
    {
        // The less energy we have, the slower the gears turn
        float speedPercent = currentEnergy / maxEnergy;
        float currentRotationSpeed = maxGearSpeed * speedPercent;

        foreach (Transform gear in clockGears)
        {
            // Spin the gear. 
            // Note: If you have interlocking gears, you can make every other gear 
            // spin in reverse by multiplying by -1, but we'll keep it simple for now!
            gear.Rotate(rotationAxis * currentRotationSpeed * Time.deltaTime);
        }
    }

    private void TriggerGameOver()
    {
        Debug.Log("ENERGY DEPLETED! The clock has stopped. Game Over.");

        // Stop the gears and this script from running
        this.enabled = false;
    }

    // We will call this method later when the player fixes a wire or cranks the clock
    public void AddEnergy(float amount)
    {
        currentEnergy += amount;
        currentEnergy = Mathf.Clamp(currentEnergy, 0, maxEnergy);
    }
    public void IncreaseDepletionRate(float penalty)
    {
        baseDepletionRate += penalty;
    }

    public void DecreaseDepletionRate(float penalty)
    {
        baseDepletionRate -= penalty;
        // Ensure it doesn't go below the normal drain speed
        if (baseDepletionRate < 2f) baseDepletionRate = 2f;
    }
}