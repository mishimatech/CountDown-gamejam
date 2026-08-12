using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    private bool isKicking = false;
    [Header("Inventory")]
    public int batteryCount = 0;
    public int maxBatteries = 5;
    public float repairEnergyRestore = 15f;
    public LayerMask enemyLayer;
    [Header("Movement Physics")]
    public float maxSpeed = 8f;
    [Tooltip("How fast the player reaches max speed")]
    public float acceleration = 10f;
    [Tooltip("How fast the player slides to a stop when letting go of the keys")]
    public float deceleration = 10f;

    [Header("Visual Flair")]
    public float turnSpeed = 15f;
    [Tooltip("How far the capsule leans forward when running (degrees)")]
    public float maxTiltAngle = 15f;
    public float tiltSpeed = 10f;
    public ParticleSystem runParticles;

    [Header("Mechanics")]
    [Tooltip("How close the player needs to be to fix a wire or hit a rat")]
    public float interactionRange = 2.0f;

    private Rigidbody rb;
    private Vector3 inputDir;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        // Crucial: Keep physics from making the capsule fall over
        rb.freezeRotation = true;
    }

    void Update()
    {
        // 1. Gather Input
        float moveX = Input.GetAxisRaw("Horizontal");
        float moveZ = Input.GetAxisRaw("Vertical");
        inputDir = new Vector3(moveX, 0f, moveZ).normalized;

        // 2. Handle Particle System
        if (runParticles != null)
        {
            // Play particles if we are pressing movement keys
            if (inputDir.sqrMagnitude > 0.1f && !runParticles.isPlaying)
            {
                runParticles.Play();
            }
            // Stop particles if we let go
            else if (inputDir.sqrMagnitude <= 0.1f && runParticles.isPlaying)
            {
                runParticles.Stop();
            }
        }

        // 3. Handle Interactions (Pressing E to fix things)
        // Fix things
        if (Input.GetKeyDown(KeyCode.E))
        {
            InteractWithClock();
        }

        // Kick Rats!
        if (Input.GetKeyDown(KeyCode.Space) && !isKicking)
        {
            AttackRats();
            StartCoroutine(KickVisualRoutine());
        }
    }

    void FixedUpdate()
    {
        // 4. Physics Movement Setup
        Vector3 targetVelocity = inputDir * maxSpeed;
        Vector3 currentVelocityXZ = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

        // 5. Apply Forces
        if (inputDir.magnitude > 0.1f)
        {
            // Accelerating
            Vector3 velocityDiff = targetVelocity - currentVelocityXZ;
            rb.AddForce(velocityDiff * acceleration, ForceMode.Acceleration);
        }
        else
        {
            // Decelerating (Sliding to a stop)
            Vector3 velocityDiff = -currentVelocityXZ;
            rb.AddForce(velocityDiff * deceleration, ForceMode.Acceleration);
        }

        // 6. Handle Rotation and Tilting
        HandleRotationAndTilt(currentVelocityXZ);
    }

    private void HandleRotationAndTilt(Vector3 currentVelocityXZ)
    {
        if (isKicking) return;
        // Only rotate and tilt if we are actually moving
        if (currentVelocityXZ.sqrMagnitude > 0.1f)
        {
            Quaternion targetLook = Quaternion.LookRotation(currentVelocityXZ.normalized, Vector3.up);
            float speedPercent = currentVelocityXZ.magnitude / maxSpeed;
            float currentTilt = maxTiltAngle * speedPercent;
            Quaternion tilt = Quaternion.Euler(currentTilt, 0, 0);
            Quaternion finalRotation = targetLook * tilt;
            transform.rotation = Quaternion.Slerp(transform.rotation, finalRotation, turnSpeed * Time.fixedDeltaTime);
        }
        else
        {
            Vector3 euler = transform.rotation.eulerAngles;
            Quaternion uprightRotation = Quaternion.Euler(0, euler.y, 0);
            transform.rotation = Quaternion.Slerp(transform.rotation, uprightRotation, tiltSpeed * Time.fixedDeltaTime);
        }
    }

    private void InteractWithClock()
    {
        // 1. Scan for nearby interactables
        Collider[] hitInteractables = Physics.OverlapSphere(transform.position, interactionRange);

        foreach (Collider item in hitInteractables)
        {
            WireNode wire = item.GetComponent<WireNode>();

            // 2. If we found a wire (REGARDLESS of whether it is broken or not!)
            if (wire != null)
            {
                // 3. Check if we have a battery to use
                if (batteryCount > 0)
                {
                    batteryCount--; // Consume the battery

                    // 4. If it was broken, fix it. Otherwise, just accept the power.
                    if (wire.isBroken)
                    {
                        wire.RepairNode();
                        Debug.Log("Wire Repaired! Batteries left: " + batteryCount);
                    }
                    else
                    {
                        Debug.Log("Fed a battery directly to the working clock! Batteries left: " + batteryCount);
                    }

                    // 5. Give the clock a burst of power either way!
                    ClockManager clock = FindObjectOfType<ClockManager>();
                    if (clock != null)
                    {
                        clock.AddEnergy(repairEnergyRestore);
                    }
                }
                else
                {
                    Debug.Log("You need a battery to do that!");
                }

                // 6. Stop after interacting with one wire
                break;
            }
        }
    }

    public bool AddBattery()
    {
        if (batteryCount < maxBatteries)
        {
            batteryCount++;
            Debug.Log("Picked up a battery! Inventory: " + batteryCount + "/" + maxBatteries);
            return true; // Tells the battery to destroy itself
        }
        else
        {
            Debug.Log("Pockets are full! Can't carry more than " + maxBatteries + ".");
            return false; // Tells the battery to stay on the floor
        }
    }

    private void AttackRats()
    {
        Vector3 kickPosition = transform.position + (transform.forward * 1.5f);
        Collider[] hitRats = Physics.OverlapSphere(kickPosition, 1.5f, enemyLayer);

        foreach (Collider hit in hitRats)
        {
            Rat ratScript = hit.GetComponent<Rat>();
            if (ratScript != null)
            {
                // 1. Get the direction from the rat to the Main Camera
                Vector3 cameraPos = Camera.main.transform.position;
                Vector3 towardCamera = (cameraPos - hit.transform.position).normalized;

                // 2. Add randomness so they fly in slightly different arcs toward the screen
                float randomX = Random.Range(-0.6f, 0.6f);
                float randomY = Random.Range(-0.2f, 0.4f);
                float randomZ = Random.Range(-0.6f, 0.6f);

                towardCamera += new Vector3(randomX, randomY, randomZ);
                towardCamera.Normalize(); // Ensure the force stays consistent

                // 3. Send them flying!
                ratScript.GetKicked(towardCamera);
            }
        }
    }
    private System.Collections.IEnumerator KickVisualRoutine()
    {
        isKicking = true;
        Quaternion startRot = transform.rotation;

        // Pitch the player 45 degrees forward to simulate a kick lunge
        Quaternion kickRot = transform.rotation * Quaternion.Euler(45f, 0, 0);

        // Lunge down fast (0.1 seconds)
        float t = 0;
        while (t < 0.1f)
        {
            t += Time.deltaTime;
            transform.rotation = Quaternion.Slerp(startRot, kickRot, t / 0.1f);
            yield return null;
        }

        // Snap back up a little slower (0.15 seconds)
        t = 0;
        while (t < 0.15f)
        {
            t += Time.deltaTime;
            transform.rotation = Quaternion.Slerp(kickRot, startRot, t / 0.15f);
            yield return null;
        }

        isKicking = false;
    }
}