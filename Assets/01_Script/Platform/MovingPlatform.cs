using UnityEngine;
using UnityEngine.Pool;

public class MovingPlatform : Platform
{
    protected new IObjectPool<MovingPlatform> _manager;
    private Rigidbody2D rg;
    private bool isMove = false;
    private int flag = 0;

    public override Vector2 Position
    {
        get => base.Position;
        set => base.Position = new Vector2(0, value.y);
    }

    public float Velocity
    {
        get => _velocity;
        set
        {
            _velocity = value;
        }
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

    public void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.layer == LayerMask.NameToLayer("Wall") || collision.gameObject.CompareTag("Player"))
        {
            foreach (var contact in collision.contacts)
            {
                if (Mathf.Abs(contact.normal.x) > 0.9f)
                {
                    Velocity = -Velocity;
                    break;
                }
            }
        }
    }

    public void CollisionFunc(float velocity)
    {
        rg.linearVelocityX = velocity;
    }

    public override void SetVelocity(int score)
    {
        if (score % 20 == 0)
        {
            Velocity = Mathf.Clamp(Velocity * (1 + (score % 2) / 2), minVelocity, MaxVelocity);
        }
    }

    public override void SetCamera(Camera cam)
    {
        base.SetCamera(cam);
    }

    public override void SetCharacter(Transform character)
    {
        base.SetCharacter(character);
    }

    public void SetManagerPool(IObjectPool<MovingPlatform> man)
    {
        _manager = man;
    }
    public new IObjectPool<MovingPlatform> GetManagerPool()
    {
        return _manager;
    }
}
