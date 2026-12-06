using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Continuously hue-shifts all Tilemaps and SpriteRenderers on this object and its children.
/// </summary>
[DefaultExecutionOrder(200)]
public class BackgroundHueShift : MonoBehaviour
{
    [SerializeField] private float hueSpeed = 0.25f;
    [Range(0f, 1f)] [SerializeField] private float saturation = 0.85f;
    [Range(0f, 1f)] [SerializeField] private float value = 1f;

    private readonly List<SpriteRenderer> spriteRenderers = new List<SpriteRenderer>();
    private readonly List<Tilemap> tilemaps = new List<Tilemap>();
    private float hue;

    private void Start()
    {
        RefreshRenderers();
    }

    private void RefreshRenderers()
    {
        spriteRenderers.Clear();
        tilemaps.Clear();

        SpriteRenderer[] srs = GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < srs.Length; i++)
        {
            if (srs[i] != null) spriteRenderers.Add(srs[i]);
        }

        Tilemap[] tms = GetComponentsInChildren<Tilemap>(true);
        for (int i = 0; i < tms.Length; i++)
        {
            if (tms[i] != null) tilemaps.Add(tms[i]);
        }
    }

    private void LateUpdate()
    {
        if (spriteRenderers.Count == 0 && tilemaps.Count == 0)
        {
            RefreshRenderers();
        }

        hue = Mathf.Repeat(hue + hueSpeed * Time.deltaTime, 1f);
        Color rgb = Color.HSVToRGB(hue, saturation, value);

        for (int i = 0; i < spriteRenderers.Count; i++)
        {
            if (spriteRenderers[i] == null) continue;
            Color c = rgb;
            c.a = spriteRenderers[i].color.a;
            spriteRenderers[i].color = c;
        }

        for (int i = 0; i < tilemaps.Count; i++)
        {
            if (tilemaps[i] == null) continue;
            Color c = rgb;
            c.a = tilemaps[i].color.a;
            tilemaps[i].color = c;
        }
    }
}
