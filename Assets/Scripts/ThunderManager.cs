using UnityEngine;
using System.Collections;

/// <summary>
/// Drives a lightning flash on the Light attached to this GameObject and fires a
/// thunder clip to match. Put this on a dedicated lightning light rather than the
/// sun: DayNightCycle keeps rotating the sun, so at night it points away from the
/// room and spiking its intensity barely registers.
/// </summary>
[RequireComponent(typeof(Light))]
public class ThunderManager : MonoBehaviour
{
    [System.Serializable]
    public struct FlashStep
    {
        [Tooltip("Multiplier applied to Flash Intensity for this step. 0 = back to resting.")]
        public float intensity;
        [Tooltip("How long this step is held, in seconds.")]
        public float duration;
    }

    [Header("Timing")]
    public float minTimeBetweenFlashes = 8f;
    public float maxTimeBetweenFlashes = 25f;

    [Header("Flash")]
    [Tooltip("Intensity the light sits at between strikes. Read from the Light on Start if left negative.")]
    public float restIntensity = -1f;
    [Tooltip("Peak intensity of a strike. Steps below are multipliers of this.")]
    public float flashIntensity = 3f;

    [Tooltip("The flicker sequence. Defaults to bright -> off -> softer -> off.")]
    public FlashStep[] flashPattern = new FlashStep[]
    {
        new FlashStep { intensity = 1.00f, duration = 0.06f },
        new FlashStep { intensity = 0.00f, duration = 0.05f },
        new FlashStep { intensity = 0.55f, duration = 0.09f },
        new FlashStep { intensity = 0.00f, duration = 0.04f },
    };

    [Header("Audio")]
    public AudioSource thunderSource;
    [Tooltip("A clip is picked at random each strike. Leave empty to run silent.")]
    public AudioClip[] thunderClips;
    [Tooltip("Delay from the first flash to the thunder. 0 fires during the flash; raise it to push the storm further away.")]
    public float thunderDelay = 0.1f;
    [Range(0f, 0.5f)]
    [Tooltip("Random pitch variation so repeated clips don't sound identical.")]
    public float pitchVariation = 0.15f;

    private Light lightning;

    void Start()
    {
        lightning = GetComponent<Light>();

        if (restIntensity < 0f)
        {
            restIntensity = lightning.intensity;
        }
        lightning.intensity = restIntensity;

        if (thunderSource == null)
        {
            thunderSource = GetComponent<AudioSource>();
        }

        StartCoroutine(StormRoutine());
    }

    IEnumerator StormRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(minTimeBetweenFlashes, maxTimeBetweenFlashes));
            yield return StartCoroutine(Strike());
        }
    }

    /// <summary>
    /// Runs one flicker sequence. Public so a scripted story beat can force a strike.
    /// </summary>
    public IEnumerator Strike()
    {
        if (thunderClips != null && thunderClips.Length > 0 && thunderSource != null)
        {
            StartCoroutine(PlayThunder());
        }

        if (flashPattern != null)
        {
            for (int i = 0; i < flashPattern.Length; i++)
            {
                lightning.intensity = restIntensity + flashIntensity * flashPattern[i].intensity;
                yield return new WaitForSeconds(flashPattern[i].duration);
            }
        }

        lightning.intensity = restIntensity;
    }

    IEnumerator PlayThunder()
    {
        if (thunderDelay > 0f)
        {
            yield return new WaitForSeconds(thunderDelay);
        }

        thunderSource.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
        thunderSource.PlayOneShot(thunderClips[Random.Range(0, thunderClips.Length)]);
    }
}
