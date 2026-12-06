using UnityEngine;

[DefaultExecutionOrder(100)]
[RequireComponent(typeof(SpriteRenderer))]
public class ParallaxLayer : MonoBehaviour
{
    [Tooltip("Camera to follow. Defaults to Camera.main if left empty.")]
    public Transform cameraTransform;

    [Range(0f, 1f)]
    [Tooltip("1 = locked to camera (far background), 0 = fixed to world.")]
    public float parallaxX = 0.5f;

    [Range(0f, 1f)]
    [Tooltip("1 = locked vertically to camera, 0 = fixed vertically.")]
    public float parallaxY = 0.9f;

    public bool infiniteHorizontal = true;
    public bool followVertical = true;

    SpriteRenderer spriteRenderer;
    Camera camComponent;
    float spriteWidth;
    float spriteHeight;
    float startPosX;
    float startPosY;
    float startCamY;

    void Start()
    {
        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        if (cameraTransform != null)
        {
            camComponent = cameraTransform.GetComponent<Camera>();
        }

        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null && spriteRenderer.sprite != null)
        {
            spriteWidth = spriteRenderer.bounds.size.x;
            spriteHeight = spriteRenderer.bounds.size.y;

            if (infiniteHorizontal && spriteWidth > 0f)
            {
                float localWidth = spriteRenderer.sprite.bounds.size.x;
                CreateTileClone("TileLeft", new Vector3(-localWidth, 0f, 0f));
                CreateTileClone("TileRight", new Vector3(localWidth, 0f, 0f));
            }
        }

        startPosX = transform.position.x;
        startPosY = cameraTransform != null ? cameraTransform.position.y : transform.position.y;
        startCamY = startPosY;
    }

    void CreateTileClone(string cloneName, Vector3 localOffset)
    {
        GameObject clone = new GameObject(cloneName);
        clone.transform.SetParent(transform, false);
        clone.transform.localPosition = localOffset;
        clone.transform.localRotation = Quaternion.identity;
        clone.transform.localScale = Vector3.one;

        SpriteRenderer cloneRenderer = clone.AddComponent<SpriteRenderer>();
        cloneRenderer.sprite = spriteRenderer.sprite;
        cloneRenderer.color = spriteRenderer.color;
        cloneRenderer.flipX = spriteRenderer.flipX;
        cloneRenderer.flipY = spriteRenderer.flipY;
        cloneRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
        cloneRenderer.sortingOrder = spriteRenderer.sortingOrder;
        cloneRenderer.sharedMaterial = spriteRenderer.sharedMaterial;
        cloneRenderer.maskInteraction = spriteRenderer.maskInteraction;
    }

    void LateUpdate()
    {
        if (cameraTransform == null)
        {
            if (Camera.main == null) return;
            cameraTransform = Camera.main.transform;
            camComponent = cameraTransform.GetComponent<Camera>();
        }

        float camX = cameraTransform.position.x;
        float camY = cameraTransform.position.y;

        if (infiniteHorizontal && spriteWidth > 0f)
        {
            float relativeX = camX * (1f - parallaxX);
            while (relativeX - startPosX > spriteWidth * 0.5f)
            {
                startPosX += spriteWidth;
            }
            while (relativeX - startPosX < -spriteWidth * 0.5f)
            {
                startPosX -= spriteWidth;
            }
        }

        float targetX = startPosX + camX * parallaxX;
        float targetY = transform.position.y;

        if (followVertical)
        {
            targetY = startPosY + (camY - startCamY) * parallaxY;

            if (camComponent != null && camComponent.orthographic && spriteHeight > 0f)
            {
                float camHeight = camComponent.orthographicSize * 2f;
                float maxOffsetY = Mathf.Max(0f, (spriteHeight - camHeight) * 0.5f);
                targetY = Mathf.Clamp(targetY, camY - maxOffsetY, camY + maxOffsetY);
            }
        }

        transform.position = new Vector3(targetX, targetY, transform.position.z);
    }
}
