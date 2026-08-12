using System.Drawing;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;

public class GestureSimulator : MonoBehaviour
{
    public GameObject hand;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            hand.transform.localScale = new Vector3(1f, 1f, 1f);
            Debug.Log(" Open Hand");
        }
        if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            hand.transform.localScale = new Vector3(0.5f, 0.5f, 0.5f);
            Debug.Log(" Closed Hand");
        }
        if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            Debug.Log(" Point Gesture");
        }
    }
}