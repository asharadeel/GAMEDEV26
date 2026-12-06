// ============================================================
// Title:       LazerBolt
// Version:     1.0
// Written by:  Ali
// Description: What a raygun shot looks like. Projectile.AttachBolt
//              hides the lazer's own model (its collider still does
//              the hitting) and this follows it instead: a low-poly
//              energy bolt with a white-hot core inside a shimmering
//              glow in the lazer's colour, and a light trail behind it.
//              When the shot ends the bolt disappears but the trail
//              fades out on its own.
//              Every lazer uses this same look, tinted to its colour.
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LazerBolt : MonoBehaviour
{
    const float TrailTime = 0.12f;      //seconds of trail behind the bolt
    const float TrailWidth = 0.16f;

    static Mesh coreMesh;
    static Mesh shellMesh;

    private Transform shell;
    private GameObject coreObj;
    private TrailRenderer trail;
    private float size = 1f;
    private bool ended;
    private float destroyAt;

    public Color Colour { get; private set; }
    public float Size
    {
        get { return size; }
    }

    //MAKING IT
    public static LazerBolt Create(Color colour, float size, Vector3 position, Vector3 direction)
    {
        GameObject go = new GameObject("LazerBolt");
        go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction));
        LazerBolt bolt = go.AddComponent<LazerBolt>();
        bolt.Build(colour, Mathf.Max(0.1f, size));
        return bolt;
    }

    void Build(Color colour, float s)
    {
        colour.a = 1f;
        Colour = colour;
        size = s;
        BuildMeshes();

        //glow shell in the lazer's colour, see-through
        Color shellColour = colour;
        shellColour.a = 0.55f;
        Material shellMat = LowPolyFx.Glow(shellColour);
        shellMat.renderQueue = 3000;
        shell = MakeMeshObject("Glow", shellMesh, shellMat).transform;

        //white-hot core, drawn on top of the shell
        Material coreMat = LowPolyFx.Glow(Color.Lerp(colour, Color.white, 0.75f));
        coreMat.renderQueue = 3001;
        coreObj = MakeMeshObject("Core", coreMesh, coreMat);

        transform.localScale = Vector3.one * size;

        //light trail, thins out and fades behind it
        trail = gameObject.AddComponent<TrailRenderer>();
        trail.time = TrailTime;
        trail.minVertexDistance = 0.08f;
        trail.widthMultiplier = TrailWidth * size;
        trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.Lerp(colour, Color.white, 0.4f), 0f), new GradientColorKey(colour, 1f) },
                  new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = g;
        trail.sharedMaterial = LowPolyFx.ParticleMaterial;
        trail.numCapVertices = 0;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.receiveShadows = false;
        trail.Clear();
    }

    GameObject MakeMeshObject(string name, Mesh mesh, Material mat)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return go;
    }

    //pointed hex shapes along z, made once and shared by every bolt
    static void BuildMeshes()
    {
        if (coreMesh != null)
            return;

        LowPolyMesh core = new LowPolyMesh(1);
        core.Prism(6, 0.005f, 0.045f, -0.26f, -0.12f, Vector3.zero, 0);
        core.Prism(6, 0.045f, 0.045f, -0.12f, 0.12f, Vector3.zero, 0);
        core.Prism(6, 0.045f, 0.005f, 0.12f, 0.3f, Vector3.zero, 0);
        coreMesh = core.ToMesh("LazerBoltCore");

        LowPolyMesh glow = new LowPolyMesh(1);
        glow.Prism(6, 0.01f, 0.09f, -0.38f, -0.14f, Vector3.zero, 0, 30f);
        glow.Prism(6, 0.09f, 0.09f, -0.14f, 0.14f, Vector3.zero, 0, 30f);
        glow.Prism(6, 0.09f, 0.01f, 0.14f, 0.4f, Vector3.zero, 0, 30f);
        shellMesh = glow.ToMesh("LazerBoltGlow");
    }

    //FLYING
    //Projectile moves the bolt along with the shot
    public void Follow(Vector3 position)
    {
        if (!ended)
            transform.position = position;
    }

    void Update()
    {
        if (ended)
        {
            if (Time.time >= destroyAt)
                Destroy(gameObject);
            return;
        }

        //glow spins and flickers
        shell.localRotation = Quaternion.Euler(0f, 0f, Time.time * 720f);
        shell.localScale = Vector3.one * (1f + 0.12f * Mathf.Sin(Time.time * 40f));
    }

    //ENDING
    //bolt goes, trail fades out on its own
    public void End()
    {
        if (ended)
            return;
        ended = true;
        shell.gameObject.SetActive(false);
        coreObj.SetActive(false);
        trail.emitting = false;
        destroyAt = Time.time + TrailTime + 0.05f;
    }
}
