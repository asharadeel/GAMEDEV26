// ============================================================
// Title:       AttackTelegraph
// Version:     1.0
// Written by:  cthullu96
// Description: red warning shapes on the floor that show where a
//              boss attack is about to land. a see-through outline
//              of the whole area appears, then a brighter fill grows
//              across it, when the fill reaches the edge the attack
//              hits. three shapes: a line (dashes), a cone (slashes)
//              and a circle (ambushes). made from code:
//              AttackTelegraph.Line(from, to, width, time) etc.
//              Follow() keeps a circle under something until Lock().
// ============================================================

using UnityEngine;

public class AttackTelegraph : MonoBehaviour
{
    public enum Shape { Line, Cone, Circle }

    public static Color outlineColour = new Color(1f, 0.1f, 0.05f, 0.28f);
    public static Color fillColour = new Color(1f, 0.15f, 0.05f, 0.55f);
    public const float FloorHeight = 0.08f;     //just above the arena mosaic

    private static Material shared;

    private Shape shape;
    private float time;
    private float age;
    private Transform fill;
    private Material outlineMat;
    private Material fillMat;
    private Transform follow;

    public float Progress
    {
        get { return Mathf.Clamp01(age / time); }
    }

    //MAKING THEM
    //a strip from one point to another, the fill runs from the start to the end
    public static AttackTelegraph Line(Vector3 from, Vector3 to, float width, float time)
    {
        from.y = FloorHeight;
        to.y = FloorHeight;
        Vector3 dir = to - from;
        float length = dir.magnitude;
        AttackTelegraph t = Make(Shape.Line, time, from, Quaternion.LookRotation(dir.sqrMagnitude > 0.001f ? dir : Vector3.forward));
        Mesh quad = Rect(width, length);
        t.Part("Area", quad, t.outlineMat, Vector3.zero, Vector3.one);
        t.fill = t.Part("Fill", quad, t.fillMat, Vector3.up * 0.005f, new Vector3(1f, 1f, 0f));
        return t;
    }

    //a slice of a circle in front of the origin, the fill grows outward
    public static AttackTelegraph Cone(Vector3 origin, Vector3 facing, float radius, float angle, float time)
    {
        origin.y = FloorHeight;
        facing.y = 0f;
        AttackTelegraph t = Make(Shape.Cone, time, origin, Quaternion.LookRotation(facing.sqrMagnitude > 0.001f ? facing : Vector3.forward));
        Mesh fan = Fan(radius, angle);
        t.Part("Area", fan, t.outlineMat, Vector3.zero, Vector3.one);
        t.fill = t.Part("Fill", fan, t.fillMat, Vector3.up * 0.005f, Vector3.zero);
        return t;
    }

    //a full circle, the fill grows from the middle
    public static AttackTelegraph Circle(Vector3 centre, float radius, float time)
    {
        centre.y = FloorHeight;
        AttackTelegraph t = Make(Shape.Circle, time, centre, Quaternion.identity);
        Mesh disc = Fan(radius, 360f);
        t.Part("Area", disc, t.outlineMat, Vector3.zero, Vector3.one);
        t.fill = t.Part("Fill", disc, t.fillMat, Vector3.up * 0.005f, Vector3.zero);
        return t;
    }

    //circle keeps moving with the target until Lock() is called
    public void Follow(Transform target)
    {
        follow = target;
    }

    public void Lock()
    {
        follow = null;
    }

    //UPDATING
    void Update()
    {
        age += Time.deltaTime;
        float k = Progress;
        if (fill != null)
            fill.localScale = shape == Shape.Line ? new Vector3(1f, 1f, k) : new Vector3(k, 1f, k);

        if (follow != null)
        {
            Vector3 p = follow.position;
            p.y = FloorHeight;
            transform.position = p;
        }

        //pulses a little as it gets close
        float pulse = 1f + Mathf.Sin(Time.time * 25f) * 0.25f * k;
        Color c = fillColour;
        c.a *= pulse;
        fillMat.color = c;
    }

    //fades out over a short moment then removes itself
    public void Finish(float fadeTime = 0.15f)
    {
        Destroy(gameObject, fadeTime);
        fadeTime = Mathf.Max(0.01f, fadeTime);
        enabled = false;
        if (fill != null)
            fill.localScale = Vector3.one;
        fillMat.color = new Color(1f, 0.85f, 0.6f, 0.8f);   //flash bright as it hits
    }

    void OnDestroy()
    {
        if (outlineMat != null)
            Destroy(outlineMat);
        if (fillMat != null)
            Destroy(fillMat);
    }

    //HELPERS
    static AttackTelegraph Make(Shape shape, float time, Vector3 position, Quaternion rotation)
    {
        if (shared == null)
            shared = new Material(Shader.Find("Sprites/Default"));
        GameObject go = new GameObject("Telegraph_" + shape);
        go.transform.SetPositionAndRotation(position, rotation);
        AttackTelegraph t = go.AddComponent<AttackTelegraph>();
        t.shape = shape;
        t.time = Mathf.Max(0.05f, time);
        t.outlineMat = new Material(shared) { color = outlineColour };
        t.fillMat = new Material(shared) { color = fillColour };
        return t;
    }

    Transform Part(string name, Mesh mesh, Material mat, Vector3 offset, Vector3 scale)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = offset;
        go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().mesh = mesh;
        MeshRenderer r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        return go.transform;
    }

    //flat rectangle starting at z 0 and running to z length
    static Mesh Rect(float width, float length)
    {
        float w = width / 2f;
        Mesh m = new Mesh();
        m.vertices = new[] { new Vector3(-w, 0f, 0f), new Vector3(w, 0f, 0f), new Vector3(w, 0f, length), new Vector3(-w, 0f, length) };
        m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    //flat slice of a circle centred on z, angle 360 = full circle
    static Mesh Fan(float radius, float angle)
    {
        int steps = Mathf.Max(6, Mathf.CeilToInt(angle / 6f));
        Vector3[] v = new Vector3[steps + 2];
        int[] tris = new int[steps * 3];
        v[0] = Vector3.zero;
        for (int i = 0; i <= steps; i++)
        {
            float a = Mathf.Deg2Rad * (-angle / 2f + angle * i / steps);
            v[i + 1] = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * radius;
        }
        for (int i = 0; i < steps; i++)
        {
            tris[i * 3] = 0;
            tris[i * 3 + 1] = i + 1;
            tris[i * 3 + 2] = i + 2;
        }
        Mesh m = new Mesh();
        m.vertices = v;
        m.triangles = tris;
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }
}
