using UnityEngine;

public class WireNode : MonoBehaviour
{
    [Header("Node Status")]
    public bool isBroken = false;
    [Tooltip("How much extra energy per second this broken wire drains")]
    public float energyPenalty = 3f;

    [Header("Visuals")]
    [Tooltip("Drag your Sparks Particle System here")]
    public ParticleSystem sparkParticles; // Changed from GameObject to ParticleSystem

    private ClockManager clockManager;

    void Start()
    {
        clockManager = FindObjectOfType<ClockManager>();

        // Ensure sparks are stopped at the start
        if (sparkParticles != null)
        {
            sparkParticles.Stop();
        }
    }

    public void BreakNode()
    {
        if (!isBroken)
        {
            isBroken = true;

            if (clockManager != null)
            {
                clockManager.IncreaseDepletionRate(energyPenalty);
            }

            // Explicitly tell the particles to play
            if (sparkParticles != null)
            {
                sparkParticles.Play();
            }

            Debug.Log(gameObject.name + " Short Circuited! Energy draining faster!");
        }
    }

    public void RepairNode()
    {
        if (isBroken)
        {
            isBroken = false;

            if (clockManager != null)
            {
                clockManager.DecreaseDepletionRate(energyPenalty);
            }

            // Explicitly tell the particles to stop
            if (sparkParticles != null)
            {
                sparkParticles.Stop();
            }

            Debug.Log(gameObject.name + " Repaired!");
        }
    }
}