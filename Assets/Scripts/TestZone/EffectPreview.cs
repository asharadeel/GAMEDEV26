// ============================================================
// Title:       EffectPreview
// Version:     1.0
// Written by:  Ashar
// Description: testZone only. Plays an effect prefab here again and
//              again so you can look at it without fighting anything.
//              Fly Distance over 0 sends it forward like a shot, then
//              plays Hit Effect where it stops (the fireball).
//              Stretch is for the lightning arc, which is 1 m long and
//              gets stretched between two mobs.
// ============================================================

using System.Collections;
using UnityEngine;

public class EffectPreview : MonoBehaviour
{
    public GameObject effect;
    public float every = 2f;          //seconds between plays
    public float seconds = 1.5f;      //how long one play lasts
    public float scale = 1f;
    public float stretch = 1f;        //extra length forwards
    public Vector3 rotation;

    [Header("Shots")]
    public float flyDistance = 0f;
    public float flySpeed = 8f;
    public GameObject hitEffect;
    public float hitScale = 1f;

    IEnumerator Start()
    {
        while (effect != null)
        {
            if (flyDistance > 0f)
                yield return Fly();
            else
            {
                GameObject go = Effects.Play(effect, transform.position, transform.rotation * Quaternion.Euler(rotation), scale, seconds);
                Vector3 s = go.transform.localScale;
                go.transform.localScale = new Vector3(s.x, s.y, s.z * stretch);
            }
            yield return new WaitForSeconds(every);
        }
    }

    IEnumerator Fly()
    {
        GameObject shot = Instantiate(effect, transform.position, transform.rotation * Quaternion.Euler(rotation));
        for (float gone = 0f; gone < flyDistance; gone += flySpeed * Time.deltaTime)
        {
            shot.transform.position = transform.position + transform.forward * gone;
            yield return null;
        }
        Effects.LetFade(shot);
        Effects.Play(hitEffect, shot.transform.position, Quaternion.identity, hitScale, seconds);
        Destroy(shot);
    }
}
