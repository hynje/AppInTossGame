using UnityEngine;
using UnityEngine.Pool;

public class PlatformPooling : MonoBehaviour
{
    #region Setting Values
    public static PlatformPooling Instance;
    private Camera _cam;

    /* <-- 오브젝트 풀 세팅 --> */
    private IObjectPool<Platform> _pool;
    private IObjectPool<MovingPlatform> _mpool;

    private Transform _character;
    [SerializeField] private string _characterObjectName = "Frog Character";

    private int _currentScore = 0;
    private const int maxCount = 10; // 풀 최대 크기
    private const int initCount = 5; // 풀 기본 생성 개수
    public int PCount = 0; // 총 생성 횟수

    /* <-- 플랫폼 세팅값 --> */
    // 플랫폼 프리팹 등록
    [Header("기본 고정 플랫폼 프리팹"), SerializeField] private Platform _platformPrefab;
    [Header("구름 고정 플랫폼 프리팹"), SerializeField] private Platform _cplatformPrefab;
    [Header("기본 이동 플랫폼 프리팹"), SerializeField] private MovingPlatform _movingPlatformPrefab;
    [Header("구름 이동 플랫폼 프리팹"), SerializeField] private MovingPlatform _cmovingPlatformPrefab;

    public enum SkinType
    {
        Basic,
        Cloud
    }

    private SkinType skin = SkinType.Basic;
    public SkinType Skin
    {
        set => skin = value;
        get => skin;
    }

    /* <-- 시작 발판 세팅값 --> */
    private const float startPlatformLenght = 6f;
    private Vector2 startPlatformPosition = new Vector2(0f, -5f);
    private const float startPoint = -5f;

    /* <-- 플랫폼 생성 세팅값 --> */
    private const float maxPlatformLenght = 3f; // 플랫폼 최대 길이
    private const float minPlatformLenght = 0.5f; // 플랫폼 최소 길이
    private const float inverseValue = 40f; // 플랫폼 길이 변경 간격
    private const float interval = 4f; // 플랫폼 간 간격
    private const float range = 2.5f; // 플랫폼과 벽 사이 간격
    private float edgeLenght;
    private float nextPlatformLenght = maxPlatformLenght;

    /* <-- 움직이는 플랫폼 생성 관련 --> */
    private const float maxmPlatformLenght = 2f; // 이동 플랫폼 최대 길이
    private const float minmPlatformLenght = 1.5f; // 이동 플랫폼 최소 길이
    private const float mPlatformChance = 0.15f;
    private const int mPlatformSpawnPoint = 10;
    private float nextmPlatformLenght = maxPlatformLenght - 1;
    private const float minusMultiple = 0.25f;
    #endregion

    #region Monobehaviour
    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
        }
        Instance = this;

        _pool = new ObjectPool<Platform>(MakePlatform, HoldPlatform, ReleasePlatform, DestroyPlatform, defaultCapacity: initCount, maxSize: maxCount);
        _mpool = new ObjectPool<MovingPlatform>(MakeMPlatform, HoldMPlatform, ReleaseMPlatform, DestroyMPlatform, defaultCapacity: 0, maxSize: maxCount);
    }

    private void Start()
    {
        _character = GameObject.Find(_characterObjectName).transform;
        _cam = GameObject.Find("Main Camera").GetComponent<Camera>();

        Skin = (SkinType)GameManager.I.PlatformSkin;

        GameManager.I.OnPlatformSkinChanged += SetPlatformSkin;
        GameManager.I.OnRestart += InitializePlatform;
        GameManager.I.OnScoreChanged += ChangeScore;

        SetPlatformSkin(Skin);
    }

    private void OnDisable()
    {
        GameManager.I.OnPlatformSkinChanged -= SetPlatformSkin;
        GameManager.I.OnRestart -= InitializePlatform;
        GameManager.I.OnScoreChanged -= ChangeScore;
    }
    #endregion

    #region ObjectPool Func
    /* <-- 플랫폼 생성 함수 --> */
    /// <summary>
    /// 기본 플랫폼 생성 함수
    /// </summary>
    /// <returns></returns>
    private Platform MakePlatform()
    {
        Platform platform;

        switch (skin)
        {
            case SkinType.Basic:
                platform = Instantiate(_platformPrefab, transform);
                break;
            case SkinType.Cloud:
                platform = Instantiate(_cplatformPrefab, transform);
                break;
            default:
                platform = Instantiate(_platformPrefab, transform);
                break;
        }

        platform.SetManagerPool(_pool);
        platform.SetCharacter(_character);
        platform.SetCamera(_cam);

        return platform;
    }

    /// <summary>
    /// 이동 플랫폼 생성 함수
    /// </summary>
    /// <returns></returns>
    private MovingPlatform MakeMPlatform()
    {
        MovingPlatform platform;

        switch (skin)
        {
            case SkinType.Basic:
                platform = Instantiate(_movingPlatformPrefab, transform);
                break;
            case SkinType.Cloud:
                platform = Instantiate(_cmovingPlatformPrefab, transform);
                break;
            default:
                platform = Instantiate(_movingPlatformPrefab, transform);
                break;
        }

        platform.SetVelocity(PCount);
        platform.SetManagerPool(_mpool);
        platform.SetCharacter(_character);
        platform.SetCamera(_cam);

        return platform;
    }

    /* <-- 풀 내 오브젝트 활성화 함수 --> */
    /// <summary>
    /// 기본 플랫폼 활성화 함수
    /// </summary>
    /// <param name="platform"></param>
    private void HoldPlatform(Platform platform)
    {
        platform.gameObject.SetActive(true);
    }

    /// <summary>
    /// 이동 플랫폼 활성화 함수
    /// </summary>
    /// <param name="platform"></param>
    private void HoldMPlatform(MovingPlatform platform)
    {
        platform.gameObject.SetActive(true);
    }

    /* <-- 풀 오브젝트 반환 함수 --> */
    /// <summary>
    /// 기본 플랫폼 비활성화 함수
    /// </summary>
    /// <param name="platform"></param>
    private void ReleasePlatform(Platform platform)
    {
        platform.gameObject.SetActive(false);
    }

    /// <summary>
    /// 이동 플랫폼 비활성화 함수
    /// </summary>
    /// <param name="platform"></param>
    private void ReleaseMPlatform(MovingPlatform platform)
    {
        platform.gameObject.SetActive(false);
    }

    /* <-- 최대 수를 넘어가는 오브젝트 파괴 함수 --> */
    /// <summary>
    /// 기본 플랫폼 파괴 함수
    /// </summary>
    /// <param name="platform"></param>
    private void DestroyPlatform(Platform platform)
    {
        Destroy(platform.gameObject);
    }

    /// <summary>
    /// 이동 플랫폼 파괴 함수
    /// </summary>
    /// <param name="platform"></param>
    private void DestroyMPlatform(MovingPlatform platform)
    {
        Destroy(platform.gameObject);
    }
    #endregion

    #region Event Functions
    /// <summary>
    /// 게임을 시작할 때 초기 플랫폼 세팅을 하는 함수
    /// </summary>
    public void InitializePlatform()
    {
        // 오브젝트 풀 비우기 및 초기화
        if (transform.childCount != 0)
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                var pObj = transform.GetChild(i).gameObject;

                Destroy(pObj);
            }

            PCount = 0;
        }
        _pool.Clear();
        _mpool.Clear();
        _currentScore = 0;

        var startPlatform = _pool.Get();
        startPlatform.Length = startPlatformLenght;
        startPlatform.Position = startPlatformPosition;

        for (PCount = 1; PCount < initCount; PCount++)
        {
            NextPlatform(PCount);
        }
    }

    /// <summary>
    /// 점수가 바뀌면 다음에 생성될 플랫폼의 길이를 정해주는 함수
    /// </summary>
    /// <param name="score"></param>
    private void ChangeScore(int score)
    {
        nextPlatformLenght = Mathf.Clamp(maxPlatformLenght - (score / inverseValue), minPlatformLenght, maxPlatformLenght);
        nextmPlatformLenght = Mathf.Clamp(maxmPlatformLenght - minusMultiple * Mathf.Round((score / inverseValue)), minmPlatformLenght, maxmPlatformLenght);
        int x = score - _currentScore;

        for (int i = 0; i < x; i++)
        {
            NextPlatform(PCount);
            PCount++;
        }

        _currentScore = score;
    }

    public void SetPlatformSkin(SkinType newSkin)
    {
        Skin = newSkin;
        InitializePlatform();
    }
    #endregion

    #region Make Platform Func
    /// <summary>
    /// 전달받은 값에 따라 새로운 플랫폼을 생성하는 함수
    /// </summary>
    /// <param name="index"></param>
    private void NextPlatform(int index)
    {
        Platform nPlatform;
        MovingPlatform mPlatform;

        float dice = Mathf.Round(Random.Range(0f, 1f) * 100) * 0.01f;

        if (index != 0 && index >= mPlatformSpawnPoint && dice < mPlatformChance) // 플랫폼의 종류를 결정하는 분기점
        {
            mPlatform = _mpool.Get();
            mPlatform.SetVelocity(PCount);
            mPlatform.Length = nextmPlatformLenght;
            mPlatform.Position = new Vector2(0, startPoint + index * interval);
        }
        else
        {
            nPlatform = _pool.Get();
            nPlatform.Length = Mathf.Clamp(nextPlatformLenght - (Random.Range(-0.15f, 0.15f)), minPlatformLenght, maxPlatformLenght);
            edgeLenght = nPlatform.Length / 2;
            nPlatform.Position = new Vector2(Random.Range(edgeLenght - range, range - edgeLenght), startPoint + index * interval);
        }
    }
    #endregion
}