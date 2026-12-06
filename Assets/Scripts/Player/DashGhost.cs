// ============================================================
// Title:       DashGhost
// Version:     1.0
// Written by:  cthullu96
// Description: a see-through copy of the ball left behind while
//              dashing, it fades and shrinks away. made from code
//              with DashGhost.Spawn(), nothing goes in a scene.
// ============================================================

using UnityEngine;

public class DashGhost : MonoBehaviour
{
    public float lifetime = 0.25f;

    private static Material shared;
    private Material mat;
    private Color start;
    private Vector3 startScale;
    private float age;

    public static void Spawn(Vector3 position, Vector3 scale, Color colour)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "DashGhost";
        Destroy(go.GetComponent<Collider>());
        go.transform.position = position;
        go.transform.localScale = scale;

        Renderer r = go.GetComponent<Renderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (shared == null)
            shared = new Material(Shader.Find("Sprites/Default"));
        r.sharedMaterial = shared;

        DashGhost ghost = go.AddComponent<DashGhost>();
        ghost.mat = r.material;   //own copy so each one fades on its own
        ghost.start = new Color(colour.r, colour.g, colour.b, 0.45f);
        ghost.mat.color = ghost.start;
        ghost.startScale = scale;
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
        Color c = start;
        c.a = start.a * (1f - k);
        mat.color = c;
        transform.localScale = startScale * (1f - k * 0.5f);
    }

    void OnDestroy()
    {
        if (mat != null)
            Destroy(mat);
    }
}
