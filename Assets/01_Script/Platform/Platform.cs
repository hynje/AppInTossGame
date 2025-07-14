using System.Collections;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.U2D;

public class Platform : MonoBehaviour
{
    #region Setting Values
    [Header("플랫폼 기본 정보")]
    [SerializeField] private float _length = 4f;
    [SerializeField] private float _height = 0.5f;
    [SerializeField] private Vector2 _position = Vector2.zero;

    // 플랫폼 길이 변경을 위한 컴포넌트 및 오브젝트 풀 정보
    private SpriteRenderer _renderer;
    private GameObject _childObj;
    private IObjectPool<Platform> _manager;
    private Transform _character;
    private Camera _cam;
    #endregion

    #region MonoBehaviour
    private void Awake()
    {
        _childObj = transform.GetChild(0).gameObject;
        _renderer = _childObj.GetComponent<SpriteRenderer>();
    }

    ///// <summary>
    ///// 오브젝트가 카메라 범위를 나갔을 때, 카메라보다 아래의 플랫폼을 제거하는 함수
    ///// </summary>
    private void OnBecameInvisible()
    {
        Debug.Log("OnBecameInvisible 실행");
        if (Application.isPlaying)
        {
            Debug.Log("실행");
            float y = _cam.WorldToViewportPoint(transform.position).y;
            if (y < 0)
            {
                Debug.Log("파괴");
                _manager.Release(this);
            }
        }
    }
    #endregion

    #region Property
    public float Length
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

    public Vector2 Position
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
    private void SetPoint()
    {
        var pos = Vector2.zero;
        var rx = _length / 2;
        var ry = _height / 2;

        _renderer.size = new Vector2(_length, _height);
    }

    private void SetPosition(Vector2 pos)
    {
        transform.position = pos;
    }

    public void SetManagerPool(IObjectPool<Platform> man)
    {
        _manager = man;
    }

    public void SetCharacter(Transform character)
    {
        _character = character;
    }

    public void SetCamera(Camera cam)
    {
        _cam = cam;
    }
    #endregion
}
