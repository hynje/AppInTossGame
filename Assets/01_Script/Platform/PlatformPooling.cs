using UnityEngine;
using UnityEngine.Pool;

public class PlatformPooling : MonoBehaviour
{
    public static PlatformPooling Instance;

    private Camera _mainCamera;

    // 오브젝트 풀링, 최대 개수 10개, 기본 생성 개수 5개
    private IObjectPool<Platform> _pool;
    private const int maxCount = 10;
    private const int initCount = 5;

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
        }
        Instance = this;

        _mainCamera = Camera.main;
        _pool = new ObjectPool<Platform>(MakePlatform, HoldPlatform, ReleasePlatform, DestroyPlatform, defaultCapacity: initCount ,maxSize : maxCount);
    }

    private void Start()
    {
        var startPlatform = _pool.Get();
        startPlatform.Length = 6f;
        startPlatform.Position = new Vector2(0, -5f);

        for (int i = 1; i < maxCount; i++)
        {
            var nextPlatform = _pool.Get();
            nextPlatform.Length = 2f;
            nextPlatform.Position = new Vector2(Random.Range(-3f, 3f), -5f + i * 4f);
        }
    }

    // 플랫폼 프리팹 등록
    [SerializeField] private Platform _platformPrefab;

    // 플랫폼 생성 함수
    private Platform MakePlatform()
    {
        Platform platform = Instantiate(_platformPrefab, transform).GetComponent<Platform>();
        platform.SetManagerPool(_pool);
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
}
