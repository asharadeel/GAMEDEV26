// ============================================================
// Title:       TurnOnDrag
// Version:     1.0
// Written by:  Ashar
// Description: Put on a picture of a model (e.g. the professor in
//              the Customise menu). Dragging across the picture
//              turns the model.
// ============================================================

using UnityEngine;
using UnityEngine.EventSystems;

public class TurnOnDrag : MonoBehaviour, IDragHandler
{
    public Transform model;
    public float turnPerScreen = 600f;      //degrees for a drag across the whole screen
    public float straightenSpeed = 500f;    //degrees a second

    private float angle;
    private bool straightening;

    //drag
    public void OnDrag(PointerEventData eventData)
    {
        straightening = false;
        Turn(angle - eventData.delta.x / Screen.width * turnPerScreen);
    }

    //back to facing the front
    public void Straighten(bool now)
    {
        straightening = !now;
        if (now)
            Turn(0f);
    }

    void Update()
    {
        if (!straightening)
            return;
        Turn(Mathf.MoveTowardsAngle(angle, 0f, straightenSpeed * Time.unscaledDeltaTime));
        straightening = angle != 0f;
    }

    void Turn(float to)
    {
        angle = Mathf.Repeat(to, 360f);
        model.localRotation = Quaternion.Euler(0f, angle, 0f);
    }
}
