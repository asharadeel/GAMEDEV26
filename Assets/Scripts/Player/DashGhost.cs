// ============================================================
// Title:       DashGhost
// Version:     1.1
// Written by:  cthullu96
// Updated by:  Ashar (v1.1: copies the player model's pose instead of the ball)
// Description: a see-through copy of the player left behind while
//              dashing, it fades away. made from code with
//              DashGhost.Spawn(), nothing goes in a scene.
// ============================================================

using System.Collections.Generic;
using UnityEngine;

public class DashGhost : MonoBehaviour
{
    public float lifetime = 0.25f;

    static readonly Color tint = new Color(0.75f, 0.9f, 1f, 0.3f);

    private static Material shared;
    private Material mat;
    private readonly List<Mesh> meshes = new List<Mesh>();   //the frozen pose, only used by this ghost
    private float age;

    //model = the player model, every part of it that's showing gets copied how it's posed right now
    public static void Spawn(GameObject model)
    {
        if (shared == null)
            shared = new Material(Shader.Find("Sprites/Default"));

        DashGhost ghost = new GameObject("DashGhost").AddComponent<DashGhost>();
        ghost.mat = new Material(shared);   //own copy so each one fades on its own
        ghost.mat.color = tint;

        foreach (SkinnedMeshRenderer part in model.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            Mesh pose = new Mesh();
            part.BakeMesh(pose, true);
            ghost.meshes.Add(pose);

            GameObject go = new GameObject(part.name);
            go.transform.SetParent(ghost.transform, false);
            go.transform.SetPositionAndRotation(part.transform.position, part.transform.rotation);
            go.transform.localScale = part.transform.lossyScale;
            go.AddComponent<MeshFilter>().sharedMesh = pose;

            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Material[] mats = new Material[pose.subMeshCount];
            for (int i = 0; i < mats.Length; i++)
                mats[i] = ghost.mat;
            r.sharedMaterials = mats;
        }
    }

    void Update()
    {
        age += Time.deltaTime;
        float k = age / lifetime;
        if (k >= 1f)
        {
            Destroy(gameObject);
            return;
        }
        Color c = tint;
        c.a = tint.a * (1f - k);
        mat.color = c;
    }

    void OnDestroy()
    {
        foreach (Mesh m in meshes)
            Destroy(m);
        if (mat != null)
            Destroy(mat);
    }
}
