// ============================================================
// Title:       LightBeamPuzzle
// Version:     1.0
// Written by:  cthullu96
// Description: goes on the sun emitter in the light beam room.
//              shines a beam forward that's always on. it bounces
//              off any MirrorPillar mirror it hits and stops at
//              anything else (walls, mobs, the player). keep the
//              beam on the crystal in the middle of the room for a
//              moment (once the guardian is dead) and the room is
//              solved: the beam turns gold and the key appears.
// ============================================================

using System.Collections.Generic;
using UnityEngine;

public class LightBeamPuzzle : MonoBehaviour
{
    public PuzzleRoom room;
    public Transform receiver;          //the crystal, the beam has to hit it or anything under it
    public Light receiverLight;
    public Light endLight;              //glow where the beam lands

    [Header("Beam")]
    public Color beamColour = new Color(1f, 0.55f, 0.2f, 0.9f);
    public Color solvedColour = new Color(1f, 0.9f, 0.4f, 1f);
    public float width = 0.16f;
    public int maxBounces = 10;
    public float maxDistance = 80f;
    public float holdToSolve = 0.6f;    //seconds on the crystal

    public bool Solved { get; private set; }

    private LineRenderer line;
    private readonly List<Vector3> points = new List<Vector3>();
    private float held;

    //STARTING PROCEDURES
    void Start()
    {
        line = gameObject.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.startWidth = width;
        line.endWidth = width;
        line.numCapVertices = 4;
        line.numCornerVertices = 4;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        line.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
        SetColour(beamColour);
    }

    //LISTENERS
    void Update()
    {
        bool onCrystal = Trace();
        line.positionCount = points.Count;
        line.SetPositions(points.ToArray());

        if (endLight != null && points.Count > 1)
        {
            Vector3 last = points[points.Count - 1];
            Vector3 before = points[points.Count - 2];
            endLight.transform.position = last - (last - before).normalized * 0.3f;
        }
        if (receiverLight != null)
            receiverLight.intensity = Solved ? 3f : (onCrystal ? 1.8f : 0.4f);

        if (Solved)
            return;

        bool active = room == null || room.State == PuzzleRoom.RoomState.Puzzle;
        held = onCrystal && active ? held + Time.deltaTime : 0f;
        if (held >= holdToSolve)
        {
            Solved = true;
            SetColour(solvedColour);
            Level3Effects.Burst(Level3Effects.BurstKind.Coins, receiver.position);
            if (room != null)
                room.Solve();
        }
    }

    //follows the beam through the mirrors, true if it ends on the crystal
    bool Trace()
    {
        points.Clear();
        Vector3 pos = transform.position;
        Vector3 dir = transform.forward;
        dir.y = 0f;
        dir.Normalize();
        points.Add(pos);

        for (int i = 0; i <= maxBounces; i++)
        {
            RaycastHit hit;
            if (!Physics.Raycast(pos, dir, out hit, maxDistance, ~0, QueryTriggerInteraction.Ignore))
            {
                points.Add(pos + dir * maxDistance);
                return false;
            }

            points.Add(hit.point);
            if (receiver != null && hit.collider.transform.IsChildOf(receiver))
                return true;

            MirrorPillar mirror = hit.collider.GetComponentInParent<MirrorPillar>();
            if (mirror == null || !mirror.IsMirror(hit.collider))
                return false;

            Vector3 n = hit.normal;
            n.y = 0f;
            dir = Vector3.Reflect(dir, n.normalized);
            dir.y = 0f;
            dir.Normalize();
            pos = hit.point + dir * 0.05f;
        }
        return false;
    }

    void SetColour(Color c)
    {
        line.startColor = c;
        line.endColor = c;
        if (endLight != null)
            endLight.color = c;
    }
}
