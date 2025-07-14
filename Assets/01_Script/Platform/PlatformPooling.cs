using UnityEngine;
using UnityEngine.Pool;

public class PlatformPooling : MonoBehaviour
{
    #region Setting Values
    public static PlatformPooling Instance;

    /* <-- 오브젝트 풀 세팅 --> */
    private IObjectPool<Platform> _pool;
    [SerializeField] private string _characterObjectName = "Frog Character";
    private Transform _character;
    private Camera _cam;
    private int _currentScore = 0;
    private const int maxCount = 10;
    private const int initCount = 5;
    private float leftSign = 1f;
    public int PCount = 0;

    /* <-- 플랫폼 세팅값 --> */
    // 플랫폼 프리팹 등록
    [SerializeField] private Platform _platformPrefab;
    private const float startPlatformLenght = 6f;
    private Vector2 startPlatformPosition = new Vector2(0f, -5f);
    private const float maxPlatformLenght = 3f;
    private const float minPlatformLenght = 0.2f;
    private const float inverseValue = 20f;
    private const float startPoint = -5f;
    private float edgeLenght;
    private const float interval = 4f;
    private float nextPlatformLenght = maxPlatformLenght;
    #endregion

    #region Monobehaviour
    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
        }
        Instance = this;

        _pool = new ObjectPool<Platform>(MakePlatform, HoldPlatform, ReleasePlatform, DestroyPlatform, defaultCapacity: initCount,maxSize: maxCount);
    }

    private void Start()
    {
        _character = GameObject.Find(_characterObjectName).transform;
        _cam = GameObject.Find("Main Camera").GetComponent<Camera>();

        GameManager.I.OnRestart += InitializePlatform;
        GameManager.I.OnScoreChanged += ChangeScore;
        InitializePlatform();
    }

    private void OnDisable()
    {
        GameManager.I.OnRestart -= InitializePlatform;
        GameManager.I.OnScoreChanged -= ChangeScore;
    }
    #endregion

    #region ObjectPool Func
    // 플랫폼 생성 함수
    private Platform MakePlatform()
    {
        Platform platform = Instantiate(_platformPrefab, transform).GetComponent<Platform>();
        platform.SetManagerPool(_pool);
        platform.SetCharacter(_character);
        platform.SetCamera(_cam);
        return platform;
    }

    // 풀 내 오브젝트 활성화 함수

    private void HoldPlatform(Platform platform)
    {
        platform.gameObject.SetActive(true);
    }

    // 풀에 오브젝트 반환 함수
    private void ReleasePlatform(Platform platform)
    {
        platform.gameObject.SetActive(false);
    }

    // 최대 수를 넘어가는 오브젝트 파괴 함수
    private void DestroyPlatform(Platform platform)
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
                var pObj = transform.GetChild(i).gameObject.GetComponent<Platform>();

                Destroy(pObj.gameObject);
            }

            PCount = 0;
        }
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

        int x = score - _currentScore;

        for (int i = 0; i < x; i++)
        {
            NextPlatform(PCount);
            PCount++;
        }

        _currentScore = score;
    }

    /// <summary>
    /// 전달받은 값에 따라 새로운 플랫폼을 생성하는 함수
    /// </summary>
    /// <param name="index"></param>
    private void NextPlatform(int index)
    {
        var nextPlatform = _pool.Get();

        if (index % 2 == 0)
        {
            leftSign = 1f;
        }
        else
        {
            leftSign = -1f;
        }

        if (Random.Range(1, 100) >= 80)
        {
            leftSign = -leftSign;
        }

        nextPlatform.Length = Mathf.Clamp(nextPlatformLenght - (Random.Range(-0.5f, 0.5f)), minPlatformLenght, maxPlatformLenght);
        edgeLenght = nextPlatform.Length - 0.5f;
        nextPlatform.Position = new Vector2(Random.Range(/*nextPlatformLenght / 2*/-edgeLenght, edgeLenght)/* * leftSign */, startPoint + index * interval);
    }
    #endregion
}