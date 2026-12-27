// ============================================================
// Title:       PlayerModel
// Version:     1.2
// Written by:  Ashar
// Updated by:  Ashar (v1.1: holds any HeldGun, not just the raygun)
//              cthullu96 (v1.2: keeps the feet on the floor when the walking clips are missing)
// Description: Moves the professor (Models/Player/Player_Model, a
//              child of the Player). The Player's ball is still
//              there as the hitbox, just not drawn.
//              Turns to the aim in levels, or to where you walk in
//              the Hub, and feeds the Animator (Animations/Player):
//              walking, running, sprinting, jumping, punch, kick,
//              swing and casting. The clips do the moving, this
//              only sets the parameters.
//              While the gun is out the hands reach for its grip.
//              How it looks (hair, coat...) is PlayerLook.
// ============================================================

using UnityEngine;

[RequireComponent(typeof(Animator))]
public class PlayerModel : MonoBehaviour
{
    [Header("Turning")]
    public float turnSpeed = 14f;
    public float gunStance = 38f;        //turns side on so both hands reach the gun

    [Header("Parts")]
    public Transform hand;               //right hand

    [Header("Feet")]
    public float ankleHeight = 0.08f;    //how far the ankles sit above the floor

    //where the gun is held, right, up, forward
    public static readonly Vector3 GunHold = new Vector3(0.15f, 0.5f, 0.3f);

    private Animator animator;
    private PlayerController controller;
    private PlayerCombat combat;
    private Rigidbody body;
    private HeldGun gun;
    private GameObject held;             //melee model in the hand
    private MeleeData heldFor;
    private Vector3 lookDirection = Vector3.forward;
    private float airTime;
    private Vector3 restPosition;        //where the model normally sits
    private Transform leftFoot, rightFoot;
    private float lifted;
    private bool warnedNoClips;

    static readonly int MoveX = Animator.StringToHash("MoveX");
    static readonly int MoveZ = Animator.StringToHash("MoveZ");
    static readonly int MoveRate = Animator.StringToHash("MoveRate");
    static readonly int Grounded = Animator.StringToHash("Grounded");
    static readonly int Rising = Animator.StringToHash("Rising");
    static readonly int Guard = Animator.StringToHash("Guard");
    static readonly int ActionRate = Animator.StringToHash("ActionRate");

    const float FastestClip = 6f;        //speed of the sprint clip

    //starting procedures
    void Awake()
    {
        animator = GetComponent<Animator>();
        controller = GetComponentInParent<PlayerController>();
        combat = GetComponentInParent<PlayerCombat>();
        body = GetComponentInParent<Rigidbody>();
        restPosition = transform.localPosition;
        if (animator.isHuman)
        {
            leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
        }
    }

    //gun for the hands to hold
    public void Hold(HeldGun held)
    {
        gun = held;
    }

    //fast weapons play the clip quicker
    public void Attack(MeleeMove move, float attacksPerSecond)
    {
        animator.SetFloat(ActionRate, Mathf.Clamp(attacksPerSecond * 0.5f, 1f, 3f));
        animator.SetTrigger(move.ToString());
    }

    public void Cast()
    {
        animator.SetFloat(ActionRate, 1f);
        animator.SetTrigger("Cast");
    }

    //movement
    void Update()
    {
        if (controller == null || body == null)
            return;

        Vector3 velocity = body.velocity;
        velocity.y = 0f;

        bool gunOut = gun != null && gun.InHand > 0f;
        if (combat != null && !PlayerController.cutsceneLock)
            lookDirection = combat.AimDirection;
        else if (velocity.sqrMagnitude > 0.05f)
            lookDirection = velocity.normalized;
        Quaternion facing = Quaternion.LookRotation(lookDirection) * Quaternion.Euler(0f, gunOut ? gunStance : 0f, 0f);
        transform.rotation = Quaternion.Slerp(transform.rotation, facing, 1f - Mathf.Exp(-turnSpeed * Time.deltaTime));

        //walking and running
        Vector3 local = Quaternion.Inverse(transform.rotation) * velocity;
        animator.SetFloat(MoveX, local.x, 0.08f, Time.deltaTime);
        animator.SetFloat(MoveZ, local.z, 0.08f, Time.deltaTime);
        animator.SetFloat(MoveRate, Mathf.Clamp(velocity.magnitude / FastestClip, 1f, 2f));

        //jumping, small bumps dont count
        airTime = controller.IsGrounded ? 0f : airTime + Time.deltaTime;
        animator.SetBool(Rising, body.velocity.y > 1.5f);
        animator.SetBool(Grounded, airTime < (body.velocity.y > 1.5f ? 0.02f : 0.15f));

        UpdateMelee();
    }

    //without the walking animations the legs sink into the floor,
    //so this lifts the model until the feet touch the floor
    void LateUpdate()
    {
        if (leftFoot == null || rightFoot == null)
            return;

        float lift = 0f;
        if (animator.GetCurrentAnimatorClipInfoCount(0) == 0)
        {
            if (!warnedNoClips)
            {
                warnedNoClips = true;
                Debug.LogWarning("player walking clips are missing: import Human Basic Motions FREE (PROJECT_NOTES.md > Asset packs). keeping the feet on the floor for now");
            }
            float lowest = Mathf.Min(leftFoot.position.y, rightFoot.position.y) - transform.position.y;
            lift = Mathf.Max(0f, ankleHeight - lowest);
        }

        if (Mathf.Approximately(lift, lifted))
            return;
        lifted = lift;
        transform.localPosition = restPosition + Vector3.up * lift;
    }

    //fists up for punch, bat in the hand for swing
    void UpdateMelee()
    {
        MeleeData melee = combat != null ? combat.SelectedMelee : null;
        animator.SetBool(Guard, melee != null && melee.move != MeleeMove.Kick);

        MeleeData show = melee != null && melee.move == MeleeMove.Swing ? melee : null;
        if (show == heldFor)
            return;
        heldFor = show;
        if (held != null)
            Destroy(held);
        if (show != null && show.model != null && hand != null)
            held = Instantiate(show.model, hand);
    }

    //called by the animator, puts the hands on the gun
    void OnAnimatorIK(int layer)
    {
        if (layer != 0)
            return;

        float hold = gun != null ? gun.InHand : 0f;
        Vector3 look = combat != null ? combat.AimDirection : lookDirection;
        animator.SetLookAtWeight(combat != null ? 0.9f : 0f, 0.1f, 0.8f);
        animator.SetLookAtPosition(transform.position + Vector3.up * 1.5f + look * 6f);

        Reach(AvatarIKGoal.RightHand, AvatarIKHint.RightElbow, hold, hold > 0f ? gun.RightGrip : Vector3.zero, 1f);
        Reach(AvatarIKGoal.LeftHand, AvatarIKHint.LeftElbow, hold > 0f && gun.Steady ? hold : 0f, hold > 0f ? gun.LeftGrip : Vector3.zero, -1f);
    }

    void Reach(AvatarIKGoal goal, AvatarIKHint elbow, float weight, Vector3 fromPlayer, float side)
    {
        animator.SetIKPositionWeight(goal, weight);
        animator.SetIKHintPositionWeight(elbow, weight * 0.8f);
        if (weight <= 0f)
            return;
        animator.SetIKPosition(goal, controller.transform.position + fromPlayer);
        animator.SetIKHintPosition(elbow, transform.position + transform.rotation * new Vector3(side * 0.7f, 0.75f, -0.1f));
    }
}
