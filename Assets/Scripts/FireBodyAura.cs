using UnityEngine;

/// <summary>
/// Attached to Fire.asset's weaponPrefab so the character is visually on fire
/// while holding the Fire weapon, and automatically clears when switching weapons.
/// </summary>
public class FireBodyAura : MonoBehaviour
{
    public float emissionRate = 32f;
    public float particleSizeMin = 0.09f;
    public float particleSizeMax = 0.18f;
    public int sortingOrder = 25;

    private Transform targetRoot;
    private Collider2D targetCollider;

    private void Awake()
    {
        CharacterActionHandler handler = GetComponentInParent<CharacterActionHandler>();
        if (handler != null)
        {
            targetRoot = handler.transform;
            targetCollider = handler.GetComponent<Collider2D>();
        }

        ParticleSystem ps = GetComponent<ParticleSystem>();
        if (ps == null)
            ps = gameObject.AddComponent<ParticleSystem>();

        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.duration = 1f;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.55f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.1f);
        main.startSize = new ParticleSystem.MinMaxCurve(particleSizeMin, particleSizeMax);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.92f, 0.35f, 0.95f),
            new Color(1f, 0.38f, 0.06f, 0.95f)
        );
        main.gravityModifier = -0.85f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = emissionRate;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(0.55f, 0.9f, 0.1f);

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.95f, 0.5f), 0f),
                new GradientColorKey(new Color(1f, 0.45f, 0.08f), 0.45f),
                new GradientColorKey(new Color(0.65f, 0.12f, 0.05f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.95f, 0f),
                new GradientAlphaKey(0.85f, 0.55f),
                new GradientAlphaKey(0f, 1f)
            }
        );
        colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve curve = new AnimationCurve(
            new Keyframe(0f, 0.8f),
            new Keyframe(0.35f, 1.15f),
            new Keyframe(1f, 0.25f)
        );
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

        ParticleSystemRenderer psRenderer = GetComponent<ParticleSystemRenderer>();
        psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        psRenderer.sharedMaterial = WaterHandDrip.GetSharedMaterial();
        psRenderer.sortingOrder = sortingOrder;

        ps.Play();
    }

    private void LateUpdate()
    {
        if (targetCollider != null)
        {
            transform.position = targetCollider.bounds.center;
        }
        else if (targetRoot != null)
        {
            transform.position = targetRoot.position + Vector3.up * 0.5f;
        }
    }
}
