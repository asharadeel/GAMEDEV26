// ============================================================
// Title:       LowPoly
// Version:     1.0
// Written by:  Ali
// Description: Shared helpers for models and effects made in code
//              (the raygun, lazer bolts and their hits), in the
//              MODELS.md style: flat-shaded low-poly parts, solid
//              colours, square particles.
//              LowPolyMesh builds a mesh from boxes, n-sided prisms,
//              rings and icospheres, one submesh per colour.
//              LowPolyFx makes the materials, parts and particle
//              systems. Glow and particles use Sprites/Default, which
//              is always in the build (Graphics settings).
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class LowPolyFx
{
    static Material particleMat;

    public static Material Lit(Color c)
    {
        Material m = new Material(Shader.Find("Standard"));
        m.color = c;
        m.SetFloat("_Glossiness", 0.15f);
        return m;
    }

    //unlit, uses vertex colour: Sprites/Default is always in the build (Graphics settings)
    public static Shader ParticleShader()
    {
        return Shader.Find("Sprites/Default");
    }

    public static GameObject MakePart(string name, Transform parent, LowPolyMesh mesh, Material[] mats)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh.ToMesh(name);
        MeshRenderer r = go.AddComponent<MeshRenderer>();
        r.sharedMaterials = mats;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        return go;
    }

    public static ParticleSystem MakeParticles(string name, Transform parent, Vector3 localPos)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;   //stays behind as the gun moves
        main.maxParticles = 100;
        main.startColor = Color.white;

        var emission = ps.emission;
        emission.rateOverTime = 0f;   //bursts come from Emit()

        //fade out
        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        if (particleMat == null)
            particleMat = new Material(ParticleShader());
        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = particleMat;   //square particles, fits the low-poly look
        r.renderMode = ParticleSystemRenderMode.Billboard;

        ps.Play();
        return ps;
    }

    //shared unlit material for particles and trails (colour comes from the particles / trail)
    public static Material ParticleMaterial
    {
        get
        {
            if (particleMat == null)
                particleMat = new Material(ParticleShader());
            return particleMat;
        }
    }

    //unlit, see-through material that takes a colour (for glowing parts)
    public static Material Glow(Color c)
    {
        Material m = new Material(ParticleShader());
        m.color = c;
        return m;
    }
}

//every face gets its own vertices so it's flat shaded, one submesh per colour
//every face gets its own vertices so it's flat shaded, one submesh per colour
public class LowPolyMesh
{
    readonly List<Vector3> verts = new List<Vector3>();
    readonly List<Vector3> normals = new List<Vector3>();
    readonly List<int>[] tris;

    public LowPolyMesh(int colours)
    {
        tris = new List<int>[colours];
        for (int i = 0; i < colours; i++)
            tris[i] = new List<int>();
    }

    //triangle facing away from 'inside'
    void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 inside, int colour)
    {
        Vector3 n = Vector3.Cross(b - a, c - a);
        if (Vector3.Dot(n, (a + b + c) / 3f - inside) < 0f)
        {
            Vector3 s = b;
            b = c;
            c = s;
            n = -n;
        }
        n.Normalize();
        int start = verts.Count;
        verts.Add(a);
        verts.Add(b);
        verts.Add(c);
        normals.Add(n);
        normals.Add(n);
        normals.Add(n);
        tris[colour].Add(start);
        tris[colour].Add(start + 1);
        tris[colour].Add(start + 2);
    }

    void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 inside, int colour)
    {
        Tri(a, b, c, inside, colour);
        Tri(a, c, d, inside, colour);
    }

    public void Box(Vector3 centre, Vector3 size, Quaternion rot, int colour)
    {
        Vector3 h = size * 0.5f;
        Vector3[] c = new Vector3[8];
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z);
            c[i] = centre + rot * corner;
        }
        Quad(c[0], c[1], c[3], c[2], centre, colour);   //back
        Quad(c[4], c[5], c[7], c[6], centre, colour);   //front
        Quad(c[0], c[1], c[5], c[4], centre, colour);   //bottom
        Quad(c[2], c[3], c[7], c[6], centre, colour);   //top
        Quad(c[0], c[2], c[6], c[4], centre, colour);   //left
        Quad(c[1], c[3], c[7], c[5], centre, colour);   //right
    }

    //n-sided tube along z from z0 (radius r0) to z1 (radius r1), capped
    public void Prism(int sides, float r0, float r1, float z0, float z1, Vector3 offset, int colour, float spinDeg = 0f)
    {
        Vector3 axisMid = offset + new Vector3(0f, 0f, (z0 + z1) * 0.5f);
        Vector3 c0 = offset + new Vector3(0f, 0f, z0);
        Vector3 c1 = offset + new Vector3(0f, 0f, z1);
        for (int i = 0; i < sides; i++)
        {
            Vector3 a0 = RingPoint(i, sides, r0, z0, offset, spinDeg);
            Vector3 b0 = RingPoint(i + 1, sides, r0, z0, offset, spinDeg);
            Vector3 a1 = RingPoint(i, sides, r1, z1, offset, spinDeg);
            Vector3 b1 = RingPoint(i + 1, sides, r1, z1, offset, spinDeg);
            Quad(a0, b0, b1, a1, axisMid, colour);
            Tri(c0, a0, b0, c0 + Vector3.forward, colour);   //back cap faces -z
            Tri(c1, a1, b1, c1 - Vector3.forward, colour);   //front cap faces +z
        }
    }

    //flat ring (washer) around z between inner and outer radius
    public void Ring(int sides, float inner, float outer, float z0, float z1, Vector3 offset, int colour, float spinDeg = 0f)
    {
        Vector3 mid = offset + new Vector3(0f, 0f, (z0 + z1) * 0.5f);
        for (int i = 0; i < sides; i++)
        {
            Vector3 o0a = RingPoint(i, sides, outer, z0, offset, spinDeg), o0b = RingPoint(i + 1, sides, outer, z0, offset, spinDeg);
            Vector3 o1a = RingPoint(i, sides, outer, z1, offset, spinDeg), o1b = RingPoint(i + 1, sides, outer, z1, offset, spinDeg);
            Vector3 i0a = RingPoint(i, sides, inner, z0, offset, spinDeg), i0b = RingPoint(i + 1, sides, inner, z0, offset, spinDeg);
            Vector3 i1a = RingPoint(i, sides, inner, z1, offset, spinDeg), i1b = RingPoint(i + 1, sides, inner, z1, offset, spinDeg);
            Quad(o0a, o0b, o1b, o1a, mid, colour);                          //outside
            Vector3 innerFace = (i0a + i0b + i1a + i1b) * 0.25f;
            Quad(i0a, i0b, i1b, i1a, innerFace + (innerFace - mid), colour); //inside, faces the axis
            Quad(o0a, o0b, i0b, i0a, mid + Vector3.forward, colour);       //back face
            Quad(o1a, o1b, i1b, i1a, mid - Vector3.forward, colour);       //front face
        }
    }

    //20-face icosphere (subdivision 0), slightly lumpy hand
    public void Ico(Vector3 centre, float radius, int colour)
    {
        float t = (1f + Mathf.Sqrt(5f)) / 2f;
        Vector3[] v =
        {
            new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
            new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
            new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1)
        };
        int[] f =
        {
            0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
            3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1
        };
        for (int i = 0; i < v.Length; i++)
            v[i] = centre + v[i].normalized * radius;
        for (int i = 0; i < f.Length; i += 3)
            Tri(v[f[i]], v[f[i + 1]], v[f[i + 2]], centre, colour);
    }

    static Vector3 RingPoint(int i, int sides, float r, float z, Vector3 offset, float spinDeg)
    {
        float a = (spinDeg + i * 360f / sides) * Mathf.Deg2Rad;
        return offset + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);
    }

    public Mesh ToMesh(string name)
    {
        Mesh m = new Mesh { name = name };
        m.SetVertices(verts);
        m.SetNormals(normals);
        m.subMeshCount = tris.Length;
        for (int i = 0; i < tris.Length; i++)
            m.SetTriangles(tris[i], i);
        m.RecalculateBounds();
        return m;
    }
}
