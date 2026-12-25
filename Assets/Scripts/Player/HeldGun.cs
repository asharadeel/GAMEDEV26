// ============================================================
// Title:       HeldGun
// Version:     1.0
// Written by:  Ashar
// Description: What PlayerCombat and PlayerModel need from any gun
//              the player holds, so they don't care which one it is:
//              RaygunView - the EM Raygun, built in code
//              GunView    - guns with a model prefab (AK67, Deathmachine)
// ============================================================

using UnityEngine;

public abstract class HeldGun : MonoBehaviour
{
    //for the hands
    public abstract float InHand { get; }             //0 put away, 1 in hand
    public abstract bool Steady { get; }              //false lets go with the left hand
    public abstract Vector3 RightGrip { get; }        //from the player
    public abstract Vector3 LeftGrip { get; }

    //for shooting
    public abstract bool Ready { get; }               //out and not reloading
    public abstract Vector3 MuzzlePoint(float height);
    public abstract void OnFire(Color shotColour, float timeBetweenShots);
    public abstract void OnReload(float seconds);

    //called every frame, ammoLeft is 0 to 1
    public abstract void SetState(bool show, Vector3 aimDirection, float ammoLeft, Color shotColour);

    //barrel speed, 0 still, 1 full
    public virtual void SetSpin(float amount) { }
}
