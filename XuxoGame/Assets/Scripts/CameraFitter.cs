using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraFitter : MonoBehaviour
{
    [SerializeField] private float mapWidth = 16f;
    [SerializeField] private float mapHeight = 8f;
    [SerializeField] private float margin = 0f;
    [SerializeField] [Range(0f, 0.5f)] private float shopHeightFraction = 0.2f;

    private Camera targetCamera;

    public void SetMapSize(float width, float height)
    {
        mapWidth = width;
        mapHeight = height;
    }

    private void Start()
    {
        targetCamera = GetComponent<Camera>();

        if (!targetCamera.orthographic)
        {
            Debug.LogError("CameraFitter: the camera must be Orthographic (Inspector > Camera > Projection).");
        }

        FitToMap();
    }

    private void Update()
    {
        FitToMap();
    }

    private void FitToMap()
    {
        float mapAreaFraction = 1f - shopHeightFraction;
        float sizeForHeight = (mapHeight / 2f + margin) / mapAreaFraction;
        float sizeForWidth = (mapWidth / 2f + margin) / targetCamera.aspect;
        float size = Mathf.Max(sizeForHeight, sizeForWidth);

        targetCamera.orthographicSize = size;

        Vector3 position = transform.position;
        position.x = 0f;
        position.y = -shopHeightFraction * size;
        transform.position = position;
    }
}
