using UnityEngine;
using UnityEngine.Pool;

public class Platform : MonoBehaviour
{
    #region Setting Values
    /* <-- 클래스 변수 --> */
    [Header("플랫폼 기본 정보")]
    [SerializeField] protected float _length = 3f; // 길이, 혹시 모를 불상사를 위한 기본값을 지정해둠
    [SerializeField] protected float _height = 0.5f; // 높이, 혹시 모를 불상사를 위한 기본값을 지정해둠
    [SerializeField] protected Vector2 _position = Vector2.zero; // 위치, 혹시 모를 불상사를 위한 기본값을 지정해둠
    [SerializeField] protected float _velocity = 0; // 속도, 혹시 모를 불상사를 위한 기본값을 지정해둠

    /* <-- 플랫폼의 속도용 변수 --> */
    protected const float minVelocity = 2f;
    protected const float MaxVelocity = 10f;

    /* <-- 함수에 필요한 요구 컴포넌트 --> */
    // 플랫폼 길이 변경을 위한 컴포넌트 및 오브젝트 풀 정보
    protected SpriteRenderer _renderer;
    protected IObjectPool<Platform> _manager;
    protected Transform _character;
    protected Camera _cam;
    #endregion

    #region MonoBehaviour
    protected virtual void Awake()
    {
        _renderer = GetComponent<SpriteRenderer>();
    }

    protected virtual void OnBecameInvisible()
    {
        if (Application.isPlaying && gameObject.activeInHierarchy)
        {
            float y = _cam.WorldToViewportPoint(transform.position).y;
            if (y < 0)
            {
                _manager.Release(this);
            }
        }
    }
    #endregion

    #region Property
    /* <-- 플랫폼의 길이와 위치 프로퍼티 --> */
    public virtual float Length
    {
        get
        {
            return _length;
        }
        set
        {
            _length = value;
            SetPoint();
        }
    }

    public virtual Vector2 Position
    {
        get
        {
            return _position;
        }
        set
        {
            _position = value;
            SetPosition(_position);
            SetPoint();
        }
    }
    #endregion

    #region Set Func
    /// <summary>
    /// 길이와 높이를 통해 플랫폼의 모양을 결정하는 함수
    /// 없으면 정사각형 플랫폼이 생성된다
    /// </summary>
    protected virtual void SetPoint()
    {
        var pos = Vector2.zero;
        var rx = _length / 2;
        var ry = _height / 2;

        _renderer.size = new Vector2(_length, _height);
    }

    /// <summary>
    /// 플랫폼의 좌표를 결정하는 함수
    /// 없으면 0, 0에 생성될 것이다
    /// </summary>
    /// <param name="pos"></param>
    protected virtual void SetPosition(Vector2 pos)
    {
        transform.position = pos;
    }

    /// <summary>
    /// 해당 플랫폼을 지닐 오브젝트 풀을 지정해주는 함수
    /// 상속받는 클래스를 위해 virtual이 적용됨
    /// </summary>
    /// <param name="man"></param>
    public virtual void SetManagerPool(IObjectPool<Platform> man)
    {
        _manager = man;
    }

    /// <summary>
    /// 해당 플랫폼을 지닌 오브젝트 풀을 반환하는 함수
    /// </summary>
    /// <returns></returns>
    public IObjectPool<Platform> GetManagerPool()
    {
        return _manager;
    }

    /// <summary>
    /// 플랫폼 재활용을 위해 사용되는 캐릭터를 지정하는 함수
    /// 상속받는 클래스를 위해 virtual이 적용됨
    /// </summary>
    /// <param name="character"></param>
    public virtual void SetCharacter(Transform character)
    {
        _character = character;
    }

    /// <summary>
    /// 플랫폼 재활용을 위해 사용되는 카메라를 지정하는 함수
    /// 상속받는 클래스를 위해 virtual이 적용됨
    /// </summary>
    /// <param name="cam"></param>
    public virtual void SetCamera(Camera cam)
    {
        _cam = cam;
    }

    /// <summary>
    /// 플랫폼의 속도를 지정하는 함수
    /// 상속받는 클래스를 위해 virtual이 적용됨
    /// </summary>
    /// <param name="score"></param>
    public virtual void SetVelocity(int score)
    {
        _velocity = 0f;
    }
    #endregion
}
