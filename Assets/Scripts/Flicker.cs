using UnityEngine;

public class Flicker : MonoBehaviour
{
    Light lightSource;
    float baseIntensity;
    float seed;

    void Start()
    {
        lightSource = GetComponent<Light>();
        baseIntensity = lightSource.intensity;
        seed = Random.value * 100f;
    }

    void Update()
    {
        lightSource.intensity = baseIntensity * (0.75f + 0.5f * Mathf.PerlinNoise(Time.time * 5f, seed));
    }
}