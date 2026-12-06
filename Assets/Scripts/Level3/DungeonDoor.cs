// ============================================================
// Title:       DungeonDoor
// Version:     1.0
// Written by:  cthullu96
// Description: a double door whose two halves swing open on their
//              hinges. with no key slots it opens when the player
//              walks up to it. with key slots it stays shut until
//              every slot has a key in it, and its hint text says
//              how many keys are in.
// ============================================================

using UnityEngine;

public class DungeonDoor : MonoBehaviour
{
    [Header("Parts")]
    public Transform leftLeaf;          //pivots on the hinge, the half sticks out along +x
    public Transform rightLeaf;         //pivots on the hinge, the half sticks out along -x
    public float openAngle = 100f;
    public float openTime = 1.4f;

    [Header("Opening")]
    public KeySlot[] slots;             //empty = opens when the player is close
    public float openRadius = 4f;
    public ProximityHint hint;          //optional, kept up to date with the keys
    public string openedMessage = "";   //banner when it opens

    public bool IsOpen { get; private set; }

    private float t;
    private Quaternion leftStart;
    private Quaternion rightStart;
    private Transform player;

    //STARTING PROCEDURES
    //awake so the closed rotations are known even if OpenInstant() is called before Start
    void Awake()
    {
        if (leftLeaf != null)
            leftStart = leftLeaf.localRotation;
        if (rightLeaf != null)
            rightStart = rightLeaf.localRotation;
    }

    void Start()
    {
        GameObject p = GameObject.FindWithTag("Player");
        if (p != null)
            player = p.transform;
    }

    //LISTENERS
    void Update()
    {
        if (!IsOpen)
        {
            if (slots == null || slots.Length == 0)
            {
                if (player != null && FlatDistance(player.position, transform.position) <= openRadius)
                    Open();
            }
            else
            {
                int placed = Placed();
                UpdateHint(placed);
                if (placed == slots.Length)
                    Open();
            }
            return;
        }

        //swing open
        if (t < 1f)
        {
            t = Mathf.Min(1f, t + Time.deltaTime / openTime);
            float k = t * t * (3f - 2f * t);
            if (leftLeaf != null)
                leftLeaf.localRotation = leftStart * Quaternion.Euler(0f, -openAngle * k, 0f);
            if (rightLeaf != null)
                rightLeaf.localRotation = rightStart * Quaternion.Euler(0f, openAngle * k, 0f);
        }
    }

    public void Open()
    {
        if (IsOpen)
            return;
        IsOpen = true;
        if (hint != null)
            hint.enabled = false;
        if (!string.IsNullOrEmpty(openedMessage))
            Level3Manager.Banner(openedMessage);
    }

    //straight to open with no swing, for the boss checkpoint
    public void OpenInstant()
    {
        Open();
        t = 1f;
        if (leftLeaf != null)
            leftLeaf.localRotation = leftStart * Quaternion.Euler(0f, -openAngle, 0f);
        if (rightLeaf != null)
            rightLeaf.localRotation = rightStart * Quaternion.Euler(0f, openAngle, 0f);
    }

    int Placed()
    {
        int n = 0;
        foreach (KeySlot s in slots)
            if (s != null && s.Filled)
                n++;
        return n;
    }

    void UpdateHint(int placed)
    {
        if (hint == null)
            return;
        string carry = DungeonKeys.Held > 0 ? "walk up to a keyhole to put a key in" : "find the keys in the rooms either side of the corridor";
        hint.message = "A great door with " + slots.Length + " keyholes. Keys in: " + placed + "/" + slots.Length + ", " + carry;
    }

    float FlatDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }
}
