using UnityEngine;
using UnityEngine.Pool;

public class MovingPlatform : Platform
{
    #region Setting Values
    /* <-- 함수에 필요한 요구 컴포넌트 --> */
    protected new IObjectPool<MovingPlatform> _manager; // 이동 플랫폼용 오브젝트 풀
    private Rigidbody2D rg;
    private CircleCollider2D _left;
    private CircleCollider2D _right;

    /* <-- 클래스 변수 --> */
    private bool isMove = false; // 이동 비활성화 플래그
    private int flag = 0; // 이동 방향
    #endregion

    #region Property
    public override Vector2 Position
    {
        get => base.Position;
        set => base.Position = new Vector2(0, value.y); // 시작 x좌표는 무조건 화면 중앙
    }

    public float Velocity
    {
        get => _velocity;
        set
        {
            _velocity = value;
        }
    }
    #endregion

    #region MonoBehaviour
    protected override void Awake()
    {
        base.Awake();
        _left = transform.GetChild(0).gameObject.GetComponent<CircleCollider2D>();
        _right = transform.GetChild(1).gameObject.GetComponent<CircleCollider2D>();
    }

    private void Start()
    {
        rg = GetComponent<Rigidbody2D>();
        Velocity = minVelocity;
    }

    private void Update()
    {
        if (isMove)
        {
            CollisionFunc(Velocity * flag);
        }
    }

    private void OnBecameVisible()
    {
        if (!isMove)
        {
            isMove = true;
            flag = 1;
        }
    }

    protected override void OnBecameInvisible()
    {
        if (isMove)
        {
            isMove = false;
            flag = 0;
        }
        if (Application.isPlaying && gameObject.activeInHierarchy)
        {
            float y = _cam.WorldToViewportPoint(transform.position).y;
            if (y < 0)
            {
                _manager.Release(this);
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.layer == LayerMask.NameToLayer("Wall"))
        {
            Velocity = -Velocity;
        }
    }
    #endregion

    #region Set Func
    /// <summary>
    /// 이동 플랫폼 속도 지정 함수
    /// </summary>
    /// <param name="score"></param>
    public override void SetVelocity(int score)
    {
        if (score % 20 == 0)
        {
            Velocity = Mathf.Clamp(Velocity * (1 + (score % 2) / 2), minVelocity, MaxVelocity);
        }
    }

    /// <summary>
    /// 플랫폼 비활성화 조건용 카메라 지정 함수
    /// </summary>
    /// <param name="cam"></param>
    public override void SetCamera(Camera cam)
    {
        base.SetCamera(cam);
    }

    /// <summary>
    /// 플랫폼 비활성화 조건용 캐릭터 지정 함수
    /// </summary>
    /// <param name="character"></param>
    public override void SetCharacter(Transform character)
    {
        base.SetCharacter(character);
    }

    /// <summary>
    /// 오브젝트 풀 지정
    /// </summary>
    /// <param name="man"></param>
    public void SetManagerPool(IObjectPool<MovingPlatform> man)
    {
        _manager = man;
    }

    /// <summary>
    /// 이동 플랫폼 모양 결정 함수
    /// </summary>
    protected override void SetPoint()
    {
        base.SetPoint();
        float radius = (_character.GetComponent<BoxCollider2D>().size.x) / 2 + 0.1f;
        _left.radius = radius;
        _right.radius = radius;

        _left.transform.position = new Vector2(transform.position.x - Length / 2 - radius, transform.position.y);
        _right.transform.position = new Vector2(transform.position.x + Length / 2 + radius, transform.position.y);
    }

    /// <summary>
    /// 이동 플랫폼 충돌 시 이동 방향 수정 함수 / 속도 변경 함수
    /// </summary>
    /// <param name="velocity"></param>
    public void CollisionFunc(float velocity)
    {
        rg.linearVelocityX = velocity;
    }
    #endregion

    #region Common Func
    /// <summary>
    /// 오브젝트 풀 반환 함수
    /// </summary>
    /// <returns></returns>
    public new IObjectPool<MovingPlatform> GetManagerPool()
    {
        return _manager;
    }
    #endregion
}
