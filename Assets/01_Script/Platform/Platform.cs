using UnityEngine;
using UnityEngine.Pool;

public class Platform : MonoBehaviour
{
    #region Setting Values
    [Header("플랫폼 기본 정보")]
    [SerializeField] protected float _length = 4f;
    [SerializeField] protected float _height = 0.5f;
    [SerializeField] protected Vector2 _position = Vector2.zero;
    [SerializeField] protected float _velocity = 0;
    protected const float minVelocity = 2f;
    protected const float MaxVelocity = 10f;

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
    protected virtual void SetPoint()
    {
        var pos = Vector2.zero;
        var rx = _length / 2;
        var ry = _height / 2;

        _renderer.size = new Vector2(_length, _height);
    }

    protected virtual void SetPosition(Vector2 pos)
    {
        transform.position = pos;
    }

    public virtual void SetManagerPool(IObjectPool<Platform> man)
    {
        _manager = man;
    }

    public IObjectPool<Platform> GetManagerPool()
    {
        return _manager;
    }

    public virtual void SetCharacter(Transform character)
    {
        _character = character;
    }

    public virtual void SetCamera(Camera cam)
    {
        _cam = cam;
    }

    public virtual void SetVelocity(int score)
    {
        _velocity = 0f;
    }
    #endregion
}
