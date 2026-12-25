// ============================================================
// Title:       LazerImpact
// Version:     1.1
// Written by:  Ali
// Updated by:  Ashar (v1.1: clears up its materials, fast guns make a lot of these)
// Description: The effect when a raygun shot (LazerBolt) hits something,
//              in the lazer's colour:
//              Mob    - sparks spraying back towards the shooter, light flash
//              Wall   - sparks, light flash, an expanding hex ring and a
//                       scorch mark left on the wall that fades away
//              Fizzle - out of range: a small puff of sparks
//              Blast  - shots with an explosion radius: lots of sparks,
//                       big flash and ring
//              Cleans itself up. At most MaxScorches scorch marks at once.
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LazerImpact : MonoBehaviour
{
    public enum Kind { Mob, Wall, Fizzle, Blast }

    const int MaxScorches = 25;
    const float ScorchLife = 6f;        //seconds a scorch mark stays (fades over the last 2)
    const float FlashTime = 0.12f;
    const float RingTime = 0.22f;

    static Mesh ringMesh;
    static Mesh scorchMesh;
    static readonly Queue<GameObject> scorches = new Queue<GameObject>();

    private Light flash;
    private float flashPower;
    private Transform ring;
    private Material ringMat;
    private float ringSize;
    private Color colour;
    private float start;
    private bool isScorch;
    private Material scorchMat;

    //MAKING ONE
    public static void Spawn(Kind kind, Vector3 point, Vector3 normal, Color colour, float size)
    {
        if (normal.sqrMagnitude < 0.0001f)
            normal = Vector3.up;
        normal.Normalize();
        colour.a = 1f;
        size = Mathf.Max(0.1f, size);
        BuildMeshes();

        GameObject go = new GameObject("LazerHit");
        go.transform.SetPositionAndRotation(point + normal * 0.03f, Quaternion.LookRotation(normal));
        LazerImpact fx = go.AddComponent<LazerImpact>();
        fx.colour = colour;
        fx.start = Time.time;

        //sparks spray out along the normal
        int count = kind == Kind.Blast ? 30 : kind == Kind.Wall ? 16 : kind == Kind.Mob ? 12 : 6;
        float speed = kind == Kind.Blast ? 7f : kind == Kind.Fizzle ? 2f : 4.5f;
        ParticleSystem sparks = LowPolyFx.MakeParticles("Sparks", go.transform, Vector3.zero);
        var m = sparks.main;
        m.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
        m.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        m.startSize = new ParticleSystem.MinMaxCurve(0.03f * size, 0.08f * size);
        m.gravityModifier = 0.8f;
        m.startColor = new ParticleSystem.MinMaxGradient(colour, Color.Lerp(colour, Color.white, 0.7f));
        var shape = sparks.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = kind == Kind.Blast ? 80f : 55f;
        shape.radius = 0.02f;
        var shrink = sparks.sizeOverLifetime;
        shrink.enabled = true;
        shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
        sparks.Emit(count);

        //light flash
        if (kind != Kind.Fizzle)
        {
            fx.flash = go.AddComponent<Light>();
            fx.flash.type = LightType.Point;
            fx.flash.color = colour;
            fx.flash.range = (kind == Kind.Blast ? 7f : 3.5f) * size;
            fx.flashPower = kind == Kind.Blast ? 5f : 3f;
            fx.flash.intensity = fx.flashPower;
            fx.flash.shadows = LightShadows.None;
        }

        //hex ring that grows and fades
        if (kind == Kind.Wall || kind == Kind.Blast)
        {
            fx.ringSize = (kind == Kind.Blast ? 1.6f : 0.6f) * size;
            fx.ringMat = LowPolyFx.Glow(colour);
            GameObject r = new GameObject("Ring");
            r.transform.SetParent(go.transform, false);
            r.AddComponent<MeshFilter>().sharedMesh = ringMesh;
            MeshRenderer mr = r.AddComponent<MeshRenderer>();
            mr.sharedMaterial = fx.ringMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            fx.ring = r.transform;
            fx.ring.localScale = Vector3.one * 0.1f;
        }

        if (kind == Kind.Wall)
            SpawnScorch(point, normal, size);

        Destroy(go, 1f);
    }

    //dark burn mark on the wall, slightly turned so they don't all look the same
    static void SpawnScorch(Vector3 point, Vector3 normal, float size)
    {
        GameObject go = new GameObject("Scorch");
        go.transform.SetPositionAndRotation(point + normal * 0.012f,
            Quaternion.LookRotation(normal) * Quaternion.Euler(0f, 0f, Random.Range(0f, 60f)));
        go.transform.localScale = Vector3.one * size * Random.Range(0.85f, 1.15f);
        go.AddComponent<MeshFilter>().sharedMesh = scorchMesh;
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        LazerImpact fx = go.AddComponent<LazerImpact>();
        fx.isScorch = true;
        fx.start = Time.time;
        fx.scorchMat = LowPolyFx.Glow(new Color(0.08f, 0.07f, 0.06f, 0.75f));
        mr.sharedMaterial = fx.scorchMat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        scorches.Enqueue(go);
        while (scorches.Count > MaxScorches)
        {
            GameObject old = scorches.Dequeue();
            if (old != null)
                Destroy(old);
        }
        Destroy(go, ScorchLife);
    }

    static void BuildMeshes()
    {
        if (ringMesh != null)
            return;

        LowPolyMesh r = new LowPolyMesh(1);
        r.Ring(6, 0.8f, 1f, -0.01f, 0.01f, Vector3.zero, 0, 30f);
        ringMesh = r.ToMesh("LazerHitRing");

        LowPolyMesh s = new LowPolyMesh(1);
        s.Prism(6, 0.16f, 0.16f, -0.002f, 0.002f, Vector3.zero, 0);
        s.Prism(6, 0.09f, 0.09f, -0.003f, 0.003f, Vector3.zero, 0, 30f);
        scorchMesh = s.ToMesh("LazerScorch");
    }

    void OnDestroy()
    {
        if (ringMat != null)
            Destroy(ringMat);
        if (scorchMat != null)
            Destroy(scorchMat);
    }

    //ANIMATION
    void Update()
    {
        float age = Time.time - start;

        if (isScorch)
        {
            //fade over the last 2 seconds
            float fade = Mathf.Clamp01((ScorchLife - age) / 2f);
            scorchMat.color = new Color(0.08f, 0.07f, 0.06f, 0.75f * fade);
            return;
        }

        if (flash != null)
        {
            flash.intensity = flashPower * Mathf.Clamp01(1f - age / FlashTime);
            flash.enabled = flash.intensity > 0.01f;
        }

        if (ring != null)
        {
            float k = Mathf.Clamp01(age / RingTime);
            ring.localScale = Vector3.one * Mathf.Lerp(0.1f, ringSize, 1f - (1f - k) * (1f - k));
            Color c = colour;
            c.a = 1f - k;
            ringMat.color = c;
            ring.gameObject.SetActive(k < 1f);
        }
    }
}
