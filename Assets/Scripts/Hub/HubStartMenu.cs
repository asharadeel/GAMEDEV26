// ============================================================
// Title:       HubStartMenu
// Version:     1.1
// Written by:  Ashar
// Description: The start screen over the Hub: blurred background,
//              the game icon as the title, Play and Exit.
//              While it shows, the player hangs in the air above
//              where they spawn and the camera slowly circles the
//              Hub around them. Play lets go: the camera swings
//              back to where it started, they drop into the Hub
//              and can move. Shown once per run of the game
//              (not again when you come back from a level).
//              Goes on the StartMenu container, Frame = its Frame
//              (which has OverlayUI, so controls are off).
// ============================================================

using System.Collections;
using UnityEngine;

public class HubStartMenu : MonoBehaviour
{
    public GameObject frame;             // the menu's Frame (shown/hidden)
    public float dropHeight = 5f;        // how far above the spawn the player hangs
    public float spinSpeed = 12f;        // degrees a second the camera circles while the menu shows
    public float returnTime = 0.8f;      // seconds for the camera to swing back after Play

    public static bool played;           // Play was pressed this run (admin panel can clear it)

    private Rigidbody body;
    private bool holding;
    private PlayerController controller;
    private float startYaw;
    private bool spinning;

    IEnumerator Start()
    {
        if (played)
        {
            frame.SetActive(false);
            yield break;
        }

        yield return null;   // after the player has been put on its spawn
        GameObject p = GameObject.FindWithTag("Player");
        if (p == null || played)
            yield break;

        body = p.GetComponent<Rigidbody>();
        controller = p.GetComponent<PlayerController>();
        if (controller != null)
        {
            startYaw = controller.cameraSettings.yaw;
            spinning = true;
        }
        Vector3 up = p.transform.position + Vector3.up * dropHeight;
        p.transform.position = up;
        if (body != null)
        {
            body.velocity = Vector3.zero;
            body.position = up;
            body.isKinematic = true;   // hangs there until Play
        }
        holding = true;
    }

    void Update()
    {
        // the camera circles the hanging player
        if (spinning && controller != null)
            controller.cameraSettings.yaw = Mathf.Repeat(controller.cameraSettings.yaw + spinSpeed * Time.unscaledDeltaTime, 360f);
    }

    // the Play button
    public void Play()
    {
        played = true;
        if (holding && body != null)
            body.isKinematic = false;   // drop
        holding = false;
        frame.SetActive(false);
        if (spinning && controller != null)
            StartCoroutine(SwingBack());
        spinning = false;
    }

    // camera back to the angle it had before the menu
    IEnumerator SwingBack()
    {
        float from = controller.cameraSettings.yaw;
        for (float t = 0f; t < returnTime; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / returnTime);
            controller.cameraSettings.yaw = Mathf.Repeat(Mathf.LerpAngle(from, startYaw, k), 360f);
            yield return null;
        }
        controller.cameraSettings.yaw = startYaw;
    }
}
