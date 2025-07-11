using System.Collections;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.U2D;

public class Platform : MonoBehaviour
{
    [Header("플랫폼 기본 정보")]
    [SerializeField] private float _length = 4f;
    [SerializeField] private float _height = 0.5f;
    [SerializeField] private Vector2 _position = Vector2.zero;
    private Vector2 _leftUp;
    private Vector2 _leftDown;
    private Vector2 _rightUp;
    private Vector2 _rightDown;

    // 플랫폼 길이 변경을 위한 컴포넌트 및 오브젝트 풀 정보
    private SpriteShapeController _shapeController; 
    private GameObject _childObj;
    private Spline _spline;
    private IObjectPool<Platform> _manager;
    private Transform _character;

    private void Awake()
    {
        _shapeController = GetComponentInChildren<SpriteShapeController>();
        _spline = _shapeController.spline;
        _childObj = transform.GetChild(0).gameObject;
    }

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

    private void SetPoint()
    {
        var pos = Vector2.zero;
        var rx = _length / 2;
        var ry = _height / 2;
        _leftUp = new Vector2(pos.x - rx, pos.y + ry);
        _leftDown = new Vector2(pos.x - rx, pos.y - ry);
        _rightUp = new Vector2(pos.x + rx, pos.y + ry);
        _rightDown = new Vector2(pos.x + rx, pos.y - ry);
        _spline.SetPosition(0, _leftUp);
        _spline.SetPosition(3, _leftDown);
        _spline.SetPosition(1, _rightUp);
        _spline.SetPosition(2, _rightDown);

        _shapeController.enabled = false;
        _shapeController.enabled = true;

        StartCoroutine(ReloadCollider());
    }

    public IEnumerator ReloadCollider()
    {
        yield return null;
        _shapeController.BakeCollider();
        yield return new WaitForFixedUpdate();
        _shapeController.BakeMesh();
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

    ///// <summary>
    ///// 오브젝트가 카메라 범위를 나갔을 때, 카메라보다 아래의 플랫폼을 제거하는 함수
    ///// </summary>
    private void OnBecameInvisible()
    {
        float y = Camera.main.WorldToViewportPoint(transform.position).y;
        if (y < 0)
        {
            _manager.Release(this);
        }
    }
}
