// ============================================================
// Title:       MobAnimator
// Version:     1.0
// Written by:  Ashar
// Description: On the root of a mob prefab that has a rigged model
//              (Grunt, Zombie, Tank). Tells the Animator
//              (Animations/Mobs) how fast the mob is walking and
//              when it attacks, the clips do the moving.
//              When the mob dies its model stays behind to fall
//              over and sink into the ground.
//              Muzzle = where a shooter's shots come out.
// ============================================================

using UnityEngine;

public class MobAnimator : MonoBehaviour
{
    public Animator animator;
    public Transform muzzle;         //shooters only
    public float walkSpeed = 2f;     //speed the walk clip looks right at
    public float fallTime = 1.6f;    //length of the die clip

    private Rigidbody body;

    static readonly int Walking = Animator.StringToHash("Walking");
    static readonly int WalkRate = Animator.StringToHash("WalkRate");

    void Update()
    {
        if (body == null)
            body = GetComponent<Rigidbody>();   //FollowMob adds this on spawn

        Vector3 velocity = body != null ? body.velocity : Vector3.zero;
        velocity.y = 0f;
        float speed = velocity.magnitude;
        animator.SetBool(Walking, speed > 0.2f);
        animator.SetFloat(WalkRate, Mathf.Clamp(speed / walkSpeed, 0.4f, 2.5f));
    }

    //actions
    public void Attack()
    {
        animator.SetTrigger("Attack");
    }

    //leaves the model behind to fall over
    public void Die()
    {
        animator.transform.SetParent(null, true);
        animator.SetTrigger("Die");
        Destroy(animator.gameObject, fallTime);
    }
}
