// ============================================================
// Title:       BobAndSpin
// Version:     1.0
// Written by:  cthullu96
// Description: spins an object and floats it up and down, e.g.
//              the coin over the treasure or the portal swirl.
// ============================================================

using UnityEngine;

public class BobAndSpin : MonoBehaviour
{
    public Vector3 spinAxis = Vector3.up;   //in the object's own space
    public float spinSpeed = 90f;           //degrees a second
    public float bobHeight = 0.2f;
    public float bobSpeed = 2f;

    private Vector3 start;

    void Start()
    {
        start = transform.localPosition;
    }

    void Update()
    {
        transform.Rotate(spinAxis, spinSpeed * Time.deltaTime, Space.Self);
        if (bobHeight != 0f)
            transform.localPosition = start + Vector3.up * Mathf.Sin(Time.time * bobSpeed) * bobHeight;
    }
}
