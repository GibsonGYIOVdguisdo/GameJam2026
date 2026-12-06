using UnityEngine;

public class WaterHandDrip : MonoBehaviour
{
    public Color dripColor = new Color(0.3f, 0.82f, 1f, 0.95f);
    public float dripRate = 8f;
    public float pixelSizeMin = 0.045f;
    public float pixelSizeMax = 0.065f;
    public int sortingOrder = 12;

    static Material sharedWaterMaterial;

    void Awake()
    {
        ParticleSystem ps = GetComponent<ParticleSystem>();
        if (ps == null)
        {
            ps = gameObject.AddComponent<ParticleSystem>();
        }
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 1f;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.55f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
        main.startSize = new ParticleSystem.MinMaxCurve(pixelSizeMin, pixelSizeMax);
        main.startColor = dripColor;
        main.gravityModifier = 1.4f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = dripRate;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.05f;

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.6f), new GradientAlphaKey(0f, 1f) }
        );
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystemRenderer psRenderer = GetComponent<ParticleSystemRenderer>();
        psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        psRenderer.sharedMaterial = GetSharedMaterial();
        psRenderer.sortingOrder = sortingOrder;

        ps.Play();
    }

    public static Material GetSharedMaterial()
    {
        if (sharedWaterMaterial != null) return sharedWaterMaterial;

        Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();

        Shader shader = Shader.Find("Sprites/Default");
        sharedWaterMaterial = new Material(shader);
        sharedWaterMaterial.mainTexture = tex;
        return sharedWaterMaterial;
    }
}
