using System.Collections.Generic;
using UnityEngine;

public class SeeThroughWalls : MonoBehaviour
{
    [Header("Setup")]
    public Transform player;
    public LayerMask obstructingLayer;

    [Header("Effectiveness Upgrades")]
    [Tooltip("How thick the detection laser should be. Prevents flickering!")]
    public float detectionRadius = 1.5f;
    [Tooltip("Optional: Drag a transparent material here to make walls ghostly instead of invisible")]
    public Material transparentMaterial;

    private HashSet<MeshRenderer> hiddenRenderers = new HashSet<MeshRenderer>();
    private HashSet<MeshRenderer> currentlyHitRenderers = new HashSet<MeshRenderer>();

    // This dictionary remembers what the walls looked like before we made them transparent
    private Dictionary<MeshRenderer, Material[]> originalMaterials = new Dictionary<MeshRenderer, Material[]>();

    void LateUpdate()
    {
        if (player == null) return;

        Vector3 direction = player.position - transform.position;
        float distance = direction.magnitude;

        // UPGRADE 1: SphereCast creates a thick tube of detection instead of a thin line
        RaycastHit[] hits = Physics.SphereCastAll(transform.position, detectionRadius, direction.normalized, distance, obstructingLayer);

        currentlyHitRenderers.Clear();

        // Hide or fade objects we are hitting
        foreach (RaycastHit hit in hits)
        {
            MeshRenderer rend = hit.collider.GetComponent<MeshRenderer>();
            if (rend != null)
            {
                currentlyHitRenderers.Add(rend);
                if (!hiddenRenderers.Contains(rend))
                {
                    hiddenRenderers.Add(rend);

                    // Save the object's original materials if we haven't yet
                    if (!originalMaterials.ContainsKey(rend))
                    {
                        originalMaterials[rend] = rend.materials;
                    }

                    // UPGRADE 2: Apply the transparent material, OR just turn it off if no material is assigned
                    if (transparentMaterial != null)
                    {
                        // Create an array of transparent materials to replace all materials on the object
                        Material[] transparentMats = new Material[rend.materials.Length];
                        for (int i = 0; i < transparentMats.Length; i++) transparentMats[i] = transparentMaterial;
                        rend.materials = transparentMats;
                    }
                    else
                    {
                        rend.enabled = false; // Fallback to making it completely invisible
                    }
                }
            }
        }

        // Restore objects we are no longer hitting
        List<MeshRenderer> toRestore = new List<MeshRenderer>();
        foreach (MeshRenderer hidden in hiddenRenderers)
        {
            if (!currentlyHitRenderers.Contains(hidden))
            {
                if (hidden != null)
                {
                    if (transparentMaterial != null && originalMaterials.ContainsKey(hidden))
                    {
                        // Put the original colors and textures back
                        hidden.materials = originalMaterials[hidden];
                    }
                    else
                    {
                        hidden.enabled = true;
                    }
                }
                toRestore.Add(hidden);
            }
        }

        // Clean up our list
        foreach (MeshRenderer restored in toRestore)
        {
            hiddenRenderers.Remove(restored);
        }
    }
}