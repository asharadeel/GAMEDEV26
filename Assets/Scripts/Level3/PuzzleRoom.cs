// ============================================================
// Title:       PuzzleRoom
// Version:     1.0
// Written by:  cthullu96
// Description: runs one of the key rooms in the level 3 dungeon.
//              1. waiting: nothing happens until the player walks in
//              2. fighting: the gate rises out of the floor behind
//                 them and the guardian spawns (the room's
//                 MobSpawner). kill everything to go on
//              3. puzzle: the gate drops, the puzzle wakes up
//                 (PushBlockPuzzle / LightBeamPuzzle check State)
//              4. solved: the puzzle calls Solve(), the key rises
//                 out of the floor
//              Current = the room the player is standing in, used
//              for the objective text.
// ============================================================

using UnityEngine;

public class PuzzleRoom : MonoBehaviour
{
    public enum RoomState { Waiting, Fighting, Puzzle, Solved }

    public static PuzzleRoom Current { get; private set; }

    [Header("Room")]
    public string roomName = "Room";
    public Vector3 size = new Vector3(22f, 6f, 20f);   //inside of the room, centred on this object
    public MobSpawner[] spawners;

    [Header("Gate")]
    public Transform gate;              //bars over the entrance, rise up while fighting
    public float gateDrop = 4.4f;       //how far below the floor it sits when open
    public float gateSpeed = 6f;

    [Header("Reward")]
    public GameObject key;              //switched on when the puzzle is solved

    [Header("Text")]
    public string fightText = "A guardian awakens!";
    public string puzzleText = "The guardian falls... something in the room stirs";
    [TextArea] public string instructions = "Solve the puzzle";
    public string solvedText = "A key rises from the floor!";

    public RoomState State { get; private set; }

    private Transform player;
    private Vector3 gateOpen;

    //STARTING PROCEDURES
    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null)
            player = p.transform;
        if (gate != null)
        {
            gateOpen = gate.localPosition;
            gate.localPosition = gateOpen + Vector3.down * gateDrop;
        }
        if (key != null)
            key.SetActive(false);
    }

    //LISTENERS
    void Update()
    {
        bool inside = player != null && Inside(player.position, 2f);
        if (inside)
            Current = this;
        else if (Current == this)
            Current = null;

        switch (State)
        {
            case RoomState.Waiting:
                if (inside)
                {
                    State = RoomState.Fighting;
                    Level3Manager.Banner(fightText);
                }
                break;

            case RoomState.Fighting:
                if (AllDead())
                {
                    State = RoomState.Puzzle;
                    Level3Manager.Banner(puzzleText);
                }
                break;
        }

        //bars up while fighting, down otherwise
        if (gate != null)
        {
            Vector3 target = State == RoomState.Fighting ? gateOpen : gateOpen + Vector3.down * gateDrop;
            gate.localPosition = Vector3.MoveTowards(gate.localPosition, target, gateSpeed * Time.deltaTime);
        }
    }

    //the puzzle calls this when it's done
    public void Solve()
    {
        if (State != RoomState.Puzzle)
            return;
        State = RoomState.Solved;
        if (key != null)
            key.SetActive(true);
        Level3Manager.Banner(solvedText);
    }

    //what the objective line should say while the player is in here
    public string Objective()
    {
        switch (State)
        {
            case RoomState.Fighting: return "Defeat the " + roomName + " guardian";
            case RoomState.Puzzle: return instructions;
            case RoomState.Solved: return key != null && key.activeSelf ? "Take the key" : roomName + " cleared";
        }
        return "";
    }

    //every spawner has had all of its mobs killed (counts ones not spawned yet too)
    bool AllDead()
    {
        if (spawners == null)
            return true;
        foreach (MobSpawner s in spawners)
        {
            if (s == null)
                continue;
            foreach (MobData mob in s.MobTypes())
                if (s.Remaining(mob) > 0)
                    return false;
        }
        return true;
    }

    public bool Inside(Vector3 p, float margin)
    {
        Vector3 local = transform.InverseTransformPoint(p);
        return Mathf.Abs(local.x) <= size.x / 2f - margin && Mathf.Abs(local.z) <= size.z / 2f - margin;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.8f, 0.3f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(Vector3.up * size.y / 2f, size);
    }
}
