// ============================================================
// Title:       TorchFlicker
// Version:     1.0
// Written by:  cthullu96
// Description: makes a torch, brazier or fire flicker: the light
//              wobbles in brightness and the flame grows and
//              shrinks a little. every torch starts at a
//              different point so they don't flicker together.
//              TorchFlicker.brightness scales every torch at once
//              (admin panel > Level 3).
// ============================================================

using UnityEngine;

public class TorchFlicker : MonoBehaviour
{
    public static float brightness = 1f;

    public Light torchLight;            //left empty = the first light under this object
    public Transform flame;             //optional, scaled with the flicker
    public float baseIntensity = 0f;    //0 = whatever the light starts at
    public float flickerAmount = 0.3f;  //0.3 = up to 30% brighter or darker
    public float speed = 5f;

    private float seed;
    private Vector3 flameScale;

    //STARTING PROCEDURES
    void Start()
    {
        seed = Random.value * 100f;
        if (torchLight == null)
            torchLight = GetComponentInChildren<Light>();
        if (torchLight != null && baseIntensity <= 0f)
            baseIntensity = torchLight.intensity;
        if (flame != null)
            flameScale = flame.localScale;
    }

    //LISTENERS
    void Update()
    {
        //two speeds of noise mixed so it doesn't look like a slow wave
        float slow = Mathf.PerlinNoise(seed, Time.time * speed * 0.3f);
        float fast = Mathf.PerlinNoise(seed + 50f, Time.time * speed);
        float n = slow * 0.6f + fast * 0.4f;

        if (torchLight != null)
            torchLight.intensity = baseIntensity * (1f + (n - 0.5f) * 2f * flickerAmount) * brightness;
        if (flame != null)
            flame.localScale = new Vector3(flameScale.x * (0.9f + n * 0.2f), flameScale.y * (0.8f + n * 0.4f), flameScale.z * (0.9f + n * 0.2f));
    }
}
