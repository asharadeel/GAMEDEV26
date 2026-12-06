// ============================================================
// Title:       ProximityHint
// Version:     1.0
// Written by:  cthullu96
// Description: shows a line of text near the bottom of the screen
//              while the player is close to this object, e.g. on
//              a sealed door "this door is sealed". every hint
//              shares one text, so two close together don't
//              overlap.
// ============================================================

using UnityEngine;
using UnityEngine.UI;

public class ProximityHint : MonoBehaviour
{
    [TextArea]
    public string message = "Something to say";
    public float radius = 3.5f;

    private static Text shared;         //one text for every hint in the scene
    private static ProximityHint showing;
    private Transform player;

    //STARTING PROCEDURES
    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null)
            player = p.transform;
    }

    //LISTENERS
    void Update()
    {
        if (player == null)
            return;

        Vector3 d = player.position - transform.position;
        float height = d.y;
        d.y = 0f;
        bool near = d.magnitude <= radius && Mathf.Abs(height) < 3f && !PlayerController.uiEnabled;

        if (near)
        {
            if (shared == null)
                shared = ScreenMessage.MakeText("HintText", new Vector2(0.5f, 0f), new Vector2(0f, 190f), new Vector2(900f, 60f), 26);
            if (shared == null)
                return;
            shared.text = message;
            shared.gameObject.SetActive(true);
            showing = this;
        }
        else if (showing == this)
        {
            Hide();
        }
    }

    void OnDisable()
    {
        if (showing == this)
            Hide();
    }

    void Hide()
    {
        if (shared != null)
            shared.gameObject.SetActive(false);
        showing = null;
    }
}
