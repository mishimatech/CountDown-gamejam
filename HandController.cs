using UnityEngine;
using static UnityEditor.Searcher.SearcherWindow.Alignment;

public class HandController : MonoBehaviour
{
    public float moveSpeed = 5f;
    // Assign GrabPoint in Inspector
    public Transform grabPoint;
    // Distance to detect the sphere
    public float grabDistance = 0.5f;
    private Rigidbody grabbedObject;

    void Update()
    {
        // Hand movement
        float h = Input.GetAxis("Horizontal");
        float v = Input.GetAxis("Vertical");
        transform.Translate(new Vector3(h, 0, v) * moveSpeed * Time.deltaTime);

        if (Input.GetKey(KeyCode.Q))
            transform.Translate(Vector3.up * moveSpeed * Time.deltaTime);
        if (Input.GetKey(KeyCode.E))
            transform.Translate(Vector3.down * moveSpeed * Time.deltaTime);

        // Grab or Release
        if (Input.GetKeyDown(KeyCode.G))
        {
            if (grabbedObject == null)
                Grab();
            else
                Release();
        }
    }

    void Grab()
    {
        Collider[] hits = Physics.OverlapSphere(grabPoint.position, grabDistance);
        foreach (Collider hit in hits)
        {
            if (hit.CompareTag("Grabbable"))
            {
                grabbedObject = hit.GetComponent<Rigidbody>();
                if (grabbedObject != null)
                {
                    grabbedObject.useGravity = false;
                    grabbedObject.isKinematic = true;
                    grabbedObject.transform.SetParent(grabPoint);
                    grabbedObject.transform.localPosition = Vector3.zero;
                    grabbedObject.transform.localRotation = Quaternion.identity;
                }
                break;
            }
        }
    }

    void Release()
    {
        grabbedObject.transform.SetParent(null);
        grabbedObject.useGravity = true;
        grabbedObject.isKinematic = false;
        grabbedObject = null;
    }
}