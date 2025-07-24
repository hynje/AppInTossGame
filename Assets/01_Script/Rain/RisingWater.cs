using UnityEngine;

/// <summary>8×8 픽셀 그리드에 맞춰 한 픽셀씩 상승</summary>
public class RisingWater : MonoBehaviour
{
    [Header("Speed (pixels per second)")]
    [SerializeField] float baseSpeedPx    = 1.5f;   // 초당 픽셀
    [SerializeField] float accelPerScore  = 0.2f; // 점수 1↑마다 델타 PX/s

    [Header("Camera / Grid")]
    [SerializeField] int pixelsPerUnit = 8;       // 1유닛당 8픽셀(=8 PPU)

    [Header("Surface offset (px) pivot→수면")]
    [SerializeField] float surfaceOffsetPx = 4f;

    Transform _player;
    float _curSpeedPx;          // 현재 속도(pixels/sec)
    float _accumPx;             // 누적 sub-step(px)
    float _pixelStep;           // 1픽셀에 해당하는 world units
    float _startY;              // 초기 world Y
    
    public FrogController _frogController;

    void Awake()
    {
        _player     = GameObject.FindGameObjectWithTag("Player").transform;
        _pixelStep  = 1f / pixelsPerUnit;
        _startY     = transform.position.y;

        

        SoftReset();
    }

    void Start()
    {
        GameManager.I.OnScoreChanged += s => _curSpeedPx = baseSpeedPx + accelPerScore * s;
        GameManager.I.OnGameOver     += () => enabled = false;
    }

    void Update()
    {
        if (GameManager.I.IsGameOver) return;
        
        // ① 속도(px/s) → 누적 픽셀
        _accumPx += _curSpeedPx * Time.deltaTime;

        // ② 한 픽셀 이상 찼으면 world 위치 이동
        if (_accumPx >= 1f)
        {
            int stepCount = Mathf.FloorToInt(_accumPx);   // 이동해야 할 픽셀 수
            transform.position += Vector3.up * (stepCount * _pixelStep);
            _accumPx -= stepCount;                        // 남은 분수 px
        }

        // ③ 수면 충돌 체크
        float surfaceY = transform.position.y + surfaceOffsetPx * _pixelStep;
        if (_player.position.y <= surfaceY)
        {
            //GameManager.I.TriggerGameOver();
            _frogController.ChangeDeathState();
        }
            
    }

    /* -------- GameManager 호출 -------- */
    public void SoftReset()
    {
        enabled            = true;
        transform.position = new Vector3(transform.position.x, _startY, transform.position.z);
        _curSpeedPx        = baseSpeedPx;
        _accumPx           = 0f;
    }
}
