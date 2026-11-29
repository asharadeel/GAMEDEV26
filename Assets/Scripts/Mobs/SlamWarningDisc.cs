using UnityEngine;

// fills the boss's slam warning ring with see-through red so the whole landing area reads as danger
// playtesters thought the inside of the old thin ring was a safe zone
// goes on the SlamWarning object (BossMob adds it if it's missing)
// the disc is 1 unit wide like RingLine so the boss's scaling to the slam radius still works
public class SlamWarningDisc : MonoBehaviour
{
    public Color colour = new Color(1f, 0.1f, 0.1f, 0.45f);
    public float pulseSpeed = 6f;      // how fast it flashes
    public float pulseAmount = 0.2f;   // how much the alpha goes up and down

    const int points = 48;

    private Material mat;

    void Awake()
    {
        GameObject disc = new GameObject("Fill");
        disc.transform.SetParent(transform, false);

        MeshFilter filter = disc.AddComponent<MeshFilter>();
        filter.mesh = MakeDisc();

        MeshRenderer rend = disc.AddComponent<MeshRenderer>();
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;

        // sprites/default is see-through and draws both sides
        mat = new Material(Shader.Find("Sprites/Default"));
        mat.color = colour;
        mat.renderQueue = 2999;   // just under the ring line so the edge stays on top
        rend.sharedMaterial = mat;
    }

    void Update()
    {
        if (mat == null)
            return;

        Color c = colour;
        c.a = Mathf.Clamp01(colour.a + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount);
        mat.color = c;
    }

    void OnDestroy()
    {
        if (mat != null)
            Destroy(mat);
    }

    // flat circle in the local xy plane, same plane as the ring line
    static Mesh MakeDisc()
    {
        Vector3[] verts = new Vector3[points + 1];
        int[] tris = new int[points * 3];

        verts[0] = Vector3.zero;
        for (int i = 0; i < points; i++)
        {
            float a = i * Mathf.PI * 2f / points;
            verts[i + 1] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.5f;

            tris[i * 3] = 0;
            tris[i * 3 + 1] = i + 1;
            tris[i * 3 + 2] = i + 1 == points ? 1 : i + 2;
        }

        Mesh mesh = new Mesh();
        mesh.name = "SlamWarningDisc";
        mesh.vertices = verts;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
