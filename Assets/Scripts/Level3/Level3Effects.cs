// ============================================================
// Title:       Level3Effects
// Version:     1.0
// Written by:  cthullu96
// Description: particle effects for level 3, built in code so
//              they don't need particle assets. put it on an
//              object and pick a kind (drifting sand, embers,
//              falling sand, dust, sparkles, sand aura), or call
//              Level3Effects.Burst() for one-off puffs like the
//              sand exploding when the trap goes off.
// ============================================================

using UnityEngine;

public class Level3Effects : MonoBehaviour
{
    public enum Kind { DriftingSand, Embers, FallingSand, Dust, Sparkles, SandAura }
    public enum BurstKind { Sand, Coins, Slash }

    public Kind kind = Kind.Embers;
    public Vector3 area = new Vector3(1f, 0.2f, 1f);   //box the particles start in
    public float amount = 1f;                           //x the normal amount

    static Material softMaterial;

    //STARTING PROCEDURES
    void Start()
    {
        ParticleSystem ps = Make(gameObject);
        var main = ps.main;
        var emission = ps.emission;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = area;

        switch (kind)
        {
            case Kind.DriftingSand:
                //grains blowing across the desert
                main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
                main.startColor = new Color(0.95f, 0.85f, 0.62f, 0.7f);
                main.maxParticles = 600;
                emission.rateOverTime = 60f * amount;
                Velocity(ps, new Vector2(2f, 4.5f), new Vector2(-0.1f, 0.3f), new Vector2(0.5f, 1.5f));
                FadeInOut(ps);
                break;

            case Kind.Embers:
                //sparks floating up off a fire
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.2f), new Color(1f, 0.35f, 0.05f));
                main.maxParticles = 80;
                emission.rateOverTime = 9f * amount;
                Velocity(ps, new Vector2(-0.25f, 0.25f), new Vector2(0.8f, 1.8f), new Vector2(-0.25f, 0.25f));
                FadeInOut(ps);
                break;

            case Kind.FallingSand:
                //sand trickling down through the hole the player fell through
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 1.8f);
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
                main.startColor = new Color(0.93f, 0.8f, 0.55f, 0.9f);
                main.gravityModifier = 0.8f;
                main.maxParticles = 200;
                emission.rateOverTime = 35f * amount;
                break;

            case Kind.Dust:
                //dust hanging in a beam of light
                main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 6f);
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
                main.startColor = new Color(1f, 0.95f, 0.8f, 0.55f);
                main.maxParticles = 60;
                emission.rateOverTime = 8f * amount;
                Velocity(ps, new Vector2(-0.12f, 0.12f), new Vector2(-0.08f, 0.08f), new Vector2(-0.12f, 0.12f));
                FadeInOut(ps);
                break;

            case Kind.SandAura:
                //sand whirling round something (the boss), moves with it
                main.simulationSpace = ParticleSystemSimulationSpace.Local;
                main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.5f);
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.95f, 0.8f, 0.5f, 0.8f), new Color(0.7f, 0.5f, 0.3f, 0.6f));
                main.maxParticles = 300;
                emission.rateOverTime = 70f * amount;
                var orbit = ps.velocityOverLifetime;
                orbit.enabled = true;
                orbit.space = ParticleSystemSimulationSpace.Local;
                orbit.x = new ParticleSystem.MinMaxCurve(0f, 0f);
                orbit.y = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
                orbit.z = new ParticleSystem.MinMaxCurve(0f, 0f);
                orbit.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);    //all three set the same way or unity complains
                orbit.orbitalY = new ParticleSystem.MinMaxCurve(2.5f, 3.5f);
                orbit.orbitalZ = new ParticleSystem.MinMaxCurve(0f, 0f);
                FadeInOut(ps);
                break;

            case Kind.Sparkles:
                //glints around treasure
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
                main.startColor = new Color(1f, 0.92f, 0.45f, 1f);
                main.maxParticles = 40;
                emission.rateOverTime = 7f * amount;
                Velocity(ps, new Vector2(-0.1f, 0.1f), new Vector2(0.2f, 0.6f), new Vector2(-0.1f, 0.1f));
                FadeInOut(ps);
                break;
        }

        ps.Play();
    }

    //ONE-OFF BURSTS
    public static void Burst(BurstKind burst, Vector3 position)
    {
        GameObject go = new GameObject("Burst");
        go.transform.position = position;
        go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);   //the hemisphere points along z, turn it to point up
        ParticleSystem ps = Make(go);
        var main = ps.main;
        main.loop = false;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;

        int count;
        if (burst == BurstKind.Slash)
        {
            shape.radius = 0.6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.25f, 0.1f), new Color(1f, 0.8f, 0.4f));
            main.gravityModifier = 0.3f;
            main.maxParticles = 100;
            count = 60;
        }
        else if (burst == BurstKind.Sand)
        {
            shape.radius = 1.5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1f, 1.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.95f, 0.82f, 0.55f), new Color(0.8f, 0.64f, 0.4f));
            main.gravityModifier = 1.4f;
            main.maxParticles = 300;
            count = 220;
        }
        else
        {
            shape.radius = 0.4f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 4.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.startColor = new Color(1f, 0.85f, 0.25f, 1f);
            main.gravityModifier = 0.6f;
            main.maxParticles = 80;
            count = 50;
        }

        FadeInOut(ps);
        ps.Play();
        ps.Emit(count);
        Destroy(go, 3f);
    }

    //HELPERS
    //a particle system with a soft round particle, ready to set up
    static ParticleSystem Make(GameObject go)
    {
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.playOnAwake = false;

        ParticleSystemRenderer rend = go.GetComponent<ParticleSystemRenderer>();
        rend.sharedMaterial = SoftMaterial();
        rend.renderMode = ParticleSystemRenderMode.Billboard;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;
        return ps;
    }

    //velocity needs x, y and z set the same way or unity complains
    static void Velocity(ParticleSystem ps, Vector2 x, Vector2 y, Vector2 z)
    {
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(x.x, x.y);
        vel.y = new ParticleSystem.MinMaxCurve(y.x, y.y);
        vel.z = new ParticleSystem.MinMaxCurve(z.x, z.y);
    }

    //fades each particle in at the start and out at the end so they don't pop
    static void FadeInOut(ParticleSystem ps)
    {
        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
        col.color = new ParticleSystem.MinMaxGradient(g);
    }

    //sprites/default with a little soft circle texture made in code
    static Material SoftMaterial()
    {
        if (softMaterial != null)
            return softMaterial;

        const int size = 32;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        }
        tex.Apply();

        softMaterial = new Material(Shader.Find("Sprites/Default"));
        softMaterial.mainTexture = tex;
        return softMaterial;
    }
}
