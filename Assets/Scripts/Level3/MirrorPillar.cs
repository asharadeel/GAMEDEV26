// ============================================================
// Title:       MirrorPillar
// Version:     1.0
// Written by:  cthullu96
// Description: a stone pillar with a mirror on top for the light
//              beam puzzle. stand next to it and press E to turn
//              the mirror a quarter turn (only once the room's
//              guardian is dead). LightBeamPuzzle bounces its beam
//              off the mirror's collider.
//              PlayerNear stops E using the ability while you're
//              next to a mirror (like doors do).
// ============================================================

using UnityEngine;

public class MirrorPillar : MonoBehaviour
{
    private static int nearCount;
    public static bool PlayerNear
    {
        get { return nearCount > 0; }
    }

    public PuzzleRoom room;
    public Transform turnPart;          //the bit that turns (mirror and its frame)
    public Collider mirrorSurface;      //what the beam bounces off
    public float radius = 2.2f;
    public float turnStep = 90f;
    public float turnTime = 0.35f;

    private ProximityHint hint;
    private Transform player;
    private bool near;
    private float targetYaw;

    //STARTING PROCEDURES
    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null)
            player = p.transform;
        hint = GetComponent<ProximityHint>();
        if (turnPart != null)
            targetYaw = turnPart.localEulerAngles.y;
    }

    //LISTENERS
    void Update()
    {
        bool nowNear = false;
        if (player != null)
        {
            Vector3 d = player.position - transform.position;
            float height = Mathf.Abs(d.y);
            d.y = 0f;
            nowNear = d.magnitude <= radius && height < 2.5f;
        }
        SetNear(nowNear);

        bool unlocked = room == null || room.State == PuzzleRoom.RoomState.Puzzle;
        if (hint != null)
        {
            if (unlocked)
                hint.message = "Press E to turn the mirror";
            else if (room.State == PuzzleRoom.RoomState.Solved)
                hint.message = "The mirrors are locked in place";
            else
                hint.message = "The mirror won't budge... defeat the guardian first";
        }

        if (near && unlocked && GameInput.Interact.WasPressedThisFrame())
            targetYaw += turnStep;

        //turn smoothly towards the target
        if (turnPart != null)
        {
            float yaw = turnPart.localEulerAngles.y;
            float next = Mathf.MoveTowardsAngle(yaw, targetYaw, turnStep / turnTime * Time.deltaTime);
            turnPart.localRotation = Quaternion.Euler(0f, next, 0f);
        }
    }

    public bool IsMirror(Collider c)
    {
        return c == mirrorSurface;
    }

    void SetNear(bool value)
    {
        if (value == near)
            return;
        near = value;
        nearCount += value ? 1 : -1;
        if (nearCount < 0)
            nearCount = 0;
    }

    void OnDisable()
    {
        SetNear(false);
    }
}
