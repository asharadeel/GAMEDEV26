// ============================================================
// Title:       SandWraithModel
// Version:     1.0
// Written by:  cthullu96
// Description: swaps the boss's block model for the Blender one
//              (Assets/Resources/Models/Sekhara.fbx, made by
//              Tools/Blender/sekhara_boss.py). goes on the boss next
//              to SandWraithBoss. if the fbx isn't there the block
//              model is kept, so nothing breaks.
//              the blender arms and cape are moved onto the boss's
//              own arm and cape pivots, so SandWraithBoss animates
//              them like before. adds the effects too:
//              - glowing trails off every blade tip (slash arcs)
//              - the ribbons of sand spinning round it
//              - glowing eyes, runes and blade edges
// ============================================================

using UnityEngine;

public class SandWraithModel : MonoBehaviour
{
    public string resourcePath = "Models/Sekhara";
    public float yawOffset = 0f;            //turn the model if it faces the wrong way
    public float scale = 1f;
    public float eyeLightIntensity = 0.7f;

    [Header("Effects")]
    public float ribbonSpin = 70f;          //degrees a second
    public float trailTime = 0.22f;
    public float trailWidth = 0.35f;
    public Color trailColour = new Color(1f, 0.35f, 0.15f, 0.9f);
    public Color sandColour = new Color(0.95f, 0.8f, 0.5f, 0.55f);

    public bool Loaded { get; private set; }

    private static readonly string[] armNames = { "Arm_UL", "Arm_UR", "Arm_LL", "Arm_LR" };
    private Transform ribbons;
    private Material trailMat;
    private Material ribbonMat;

    //STARTING PROCEDURES
    void Awake()
    {
        SandWraithBoss boss = GetComponent<SandWraithBoss>();
        GameObject prefab = Resources.Load<GameObject>(resourcePath);
        if (boss == null || boss.model == null || prefab == null)
            return;

        //the old block parts stay for their pivots, just hidden (the sand aura particles stay on)
        foreach (Renderer r in boss.model.GetComponentsInChildren<Renderer>(true))
            if (!(r is ParticleSystemRenderer))
                r.enabled = false;

        GameObject m = Instantiate(prefab, boss.model);
        m.name = "SekharaModel";
        //keep the fbx's own turn on its root (blender is z up), just add the yaw and size on top
        m.transform.localPosition = Vector3.zero;
        m.transform.localRotation = Quaternion.Euler(0f, yawOffset, 0f) * prefab.transform.localRotation;
        m.transform.localScale = prefab.transform.localScale * scale;

        //arms onto the boss's pivots: move each pivot to the blender shoulder, then hang the arm off it
        for (int i = 0; i < armNames.Length && i < boss.arms.Length; i++)
        {
            Transform arm = Find(m.transform, armNames[i]);
            if (arm == null)
                continue;
            boss.arms[i].position = arm.position;
            arm.SetParent(boss.arms[i], true);
        }

        Transform cape = Find(m.transform, "Cape");
        if (cape != null && boss.cape != null)
        {
            boss.cape.position = cape.position;
            cape.SetParent(boss.cape, true);
        }

        //eye light a little in front of the face and softer, so it doesn't paint the whole boss red
        Transform eyes = Find(m.transform, "EyeGlow");
        if (eyes != null && boss.eyeLight != null)
        {
            boss.eyeLight.transform.position = eyes.position + transform.forward * 0.6f;
            boss.eyeLight.intensity = eyeLightIntensity;
            boss.eyeLight.range = 2.5f;
        }

        ribbons = Find(m.transform, "SandRibbons");
        Materials(m);
        Trails(m.transform);
        Loaded = true;
    }

    //LISTENERS
    void Update()
    {
        if (ribbons != null)
            ribbons.Rotate(Vector3.up, ribbonSpin * Time.deltaTime, Space.World);
    }

    //EFFECTS
    //glowing parts get emission, the sand ribbons go see-through
    void Materials(GameObject m)
    {
        foreach (Renderer r in m.GetComponentsInChildren<Renderer>(true))
        {
            Material[] mats = r.materials;
            for (int i = 0; i < mats.Length; i++)
            {
                string n = mats[i].name;
                if (n.Contains("Glow"))
                {
                    Color c = mats[i].color;
                    mats[i].EnableKeyword("_EMISSION");
                    mats[i].SetColor("_EmissionColor", c * (n.Contains("Eye") ? 4f : 2f));
                }
                else if (n.Contains("Sand") && ribbons != null && r.transform.IsChildOf(ribbons))
                {
                    if (ribbonMat == null)
                    {
                        ribbonMat = new Material(Shader.Find("Sprites/Default"));
                        ribbonMat.color = sandColour;
                    }
                    mats[i] = ribbonMat;
                }
            }
            r.materials = mats;
            r.shadowCastingMode = ribbons != null && r.transform.IsChildOf(ribbons)
                ? UnityEngine.Rendering.ShadowCastingMode.Off
                : UnityEngine.Rendering.ShadowCastingMode.On;
        }
    }

    //a short glowing trail off each blade tip, so every swing and dash draws an arc
    void Trails(Transform root)
    {
        trailMat = new Material(Shader.Find("Sprites/Default"));
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (!t.name.StartsWith("BladeTip"))
                continue;
            TrailRenderer trail = t.gameObject.AddComponent<TrailRenderer>();
            trail.time = trailTime;
            trail.minVertexDistance = 0.05f;
            trail.sharedMaterial = trailMat;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.widthCurve = new AnimationCurve(new Keyframe(0f, trailWidth), new Keyframe(1f, 0f));
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(1f, 0.9f, 0.7f), 0f), new GradientColorKey(trailColour, 0.4f), new GradientColorKey(trailColour, 1f) },
                new[] { new GradientAlphaKey(trailColour.a, 0f), new GradientAlphaKey(trailColour.a * 0.6f, 0.5f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = g;
        }
    }

    //HELPERS
    static Transform Find(Transform root, string name)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == name)
                return t;
        return null;
    }

    void OnDestroy()
    {
        if (trailMat != null)
            Destroy(trailMat);
        if (ribbonMat != null)
            Destroy(ribbonMat);
    }
}
