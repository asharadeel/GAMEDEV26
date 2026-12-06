// ============================================================
// Title:       PushBlockPuzzle
// Version:     1.0
// Written by:  cthullu96
// Description: the stone block puzzle. the block can't move until
//              the room's guardian is dead (PuzzleRoom state).
//              then the player pushes it by rolling into it. get it
//              onto the sun plate and it slides into place, the
//              plate lights up and the room's key appears.
//              stuck in a corner? stand on the reset plate and the
//              block goes back to where it started.
// ============================================================

using System.Collections;
using UnityEngine;

public class PushBlockPuzzle : MonoBehaviour
{
    public PuzzleRoom room;
    public Rigidbody block;

    [Header("Goal")]
    public Transform target;            //middle of the sun plate
    public float snapRadius = 0.9f;
    public GameObject plateLit;         //switched on when solved
    public Light plateLight;

    [Header("Reset")]
    public Transform resetPlate;
    public float resetRadius = 1.2f;

    private bool solved;
    private bool wasOnReset;
    private Vector3 blockStart;
    private Quaternion blockStartRotation;
    private Transform player;

    //STARTING PROCEDURES
    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null)
            player = p.transform;

        blockStart = block.position;
        blockStartRotation = block.rotation;
        block.isKinematic = true;

        //a little slippery so a rolling ball can shove it about
        PhysicMaterial slide = new PhysicMaterial("BlockSlide")
        {
            dynamicFriction = 0.15f,
            staticFriction = 0.2f,
            frictionCombine = PhysicMaterialCombine.Minimum
        };
        foreach (Collider c in block.GetComponentsInChildren<Collider>())
            c.sharedMaterial = slide;

        if (plateLit != null)
            plateLit.SetActive(false);
    }

    //LISTENERS
    void Update()
    {
        if (solved || block == null)
            return;

        bool active = room == null || room.State == PuzzleRoom.RoomState.Puzzle;
        if (block.isKinematic == active)
            block.isKinematic = !active;
        if (!active)
            return;

        if (FlatDistance(block.position, target.position) <= snapRadius)
        {
            StartCoroutine(SlideIntoPlace());
            return;
        }

        //reset when the player steps onto the plate (once per step)
        bool onReset = resetPlate != null && player != null && FlatDistance(player.position, resetPlate.position) <= resetRadius;
        if (onReset && !wasOnReset)
            ResetBlock();
        wasOnReset = onReset;
    }

    public void ResetBlock()
    {
        if (solved)
            return;
        block.velocity = Vector3.zero;
        block.angularVelocity = Vector3.zero;
        block.position = blockStart;
        block.rotation = blockStartRotation;
        block.transform.SetPositionAndRotation(blockStart, blockStartRotation);
        Level3Effects.Burst(Level3Effects.BurstKind.Sand, blockStart);
        Level3Manager.Banner("The block slides back to where it started");
    }

    //settles the block onto the plate, then lights it up
    IEnumerator SlideIntoPlace()
    {
        solved = true;
        block.isKinematic = true;
        Vector3 from = block.position;
        Vector3 to = new Vector3(target.position.x, from.y, target.position.z);
        Quaternion fromRot = block.rotation;
        Quaternion toRot = Quaternion.Euler(0f, Mathf.Round(block.rotation.eulerAngles.y / 90f) * 90f, 0f);
        float t = 0f;
        while (t < 1f)
        {
            t = Mathf.Min(1f, t + Time.deltaTime * 2.5f);
            block.transform.SetPositionAndRotation(Vector3.Lerp(from, to, t), Quaternion.Slerp(fromRot, toRot, t));
            yield return null;
        }

        if (plateLit != null)
            plateLit.SetActive(true);
        if (plateLight != null)
            plateLight.intensity = 3f;
        Level3Effects.Burst(Level3Effects.BurstKind.Coins, to + Vector3.up);
        if (room != null)
            room.Solve();
    }

    float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }
}
