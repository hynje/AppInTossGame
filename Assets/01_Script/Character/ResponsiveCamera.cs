using UnityEngine;

public class ResponsiveCamera : MonoBehaviour
{
    public float referenceWidth = 720f;
    public float referenceHeight = 1280f;
    public float baseOrthoSize = 5f; // 기준 비율(720x1280)에서의 orthographicSize

    private Camera cam;
    private float lastAspect = -1f;

    void Start()
    {
        cam = GetComponent<Camera>();
        UpdateCameraSize();
        Invoke("UpdateCameraSize", 0.1f); // WebGL 대응
    }

    void Update()
    {
        float currentAspect = (float)Screen.width / Screen.height;
        if (!Mathf.Approximately(currentAspect, lastAspect))
        {
            UpdateCameraSize();
        }
    }

    void UpdateCameraSize()
    {
        if (cam == null) cam = Camera.main;
        if (!cam.orthographic) return;

        float currentAspect = (float)Screen.width / Screen.height;
        float referenceAspect = referenceWidth / referenceHeight;

        // 가로 폭 기준으로 맞추기 위해 baseSize * (referenceAspect / currentAspect)
        float adjustedSize = baseOrthoSize * (referenceAspect / currentAspect);

        cam.orthographicSize = Mathf.Max(baseOrthoSize, adjustedSize);
        lastAspect = currentAspect;
    }
}
