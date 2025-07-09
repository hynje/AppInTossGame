using UnityEngine;

public class RainScroller : MonoBehaviour
{
    [SerializeField] float speedPx = 16f; // 초당 떨어질 픽셀 수
    [SerializeField] int   ppu     = 8;   // 1유닛당 픽셀
    [SerializeField] bool  autoFit = true;

    float  _pxStep;  // world units / 1px
    float  _accum;   // 누적 픽셀
    Camera _cam;

    void Awake()
    {
        _cam    = Camera.main;
        _pxStep = 1f / ppu;

        if (autoFit)
        {
            float camWidth = 2f * _cam.orthographicSize * _cam.aspect;
            foreach (var sr in GetComponentsInChildren<SpriteRenderer>())
            {
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size     = new Vector2(camWidth, sr.size.y);
            }
        }
    }

    void Update()
    {
        _accum += speedPx * Time.deltaTime;
        if (_accum < 1f) return;

        int movePx = Mathf.FloorToInt(_accum);
        float move = movePx * _pxStep;
        transform.Translate(Vector2.down * move);
        _accum -= movePx;

        float bottomY = _cam.transform.position.y - _cam.orthographicSize;

        foreach (Transform child in transform)
        {
            var sr = child.GetComponent<SpriteRenderer>();
            if (child.position.y + sr.size.y < bottomY)
                child.Translate(Vector2.up * sr.size.y * 2f); // 맨 위로 랩
        }
    }

    public void ResetPosition()            // GameManager에서 호출용
    {
        transform.localPosition = Vector3.zero;
        _accum                  = 0f;
    }
}