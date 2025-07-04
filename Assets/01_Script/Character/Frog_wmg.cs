using System.Collections.Generic;
using UnityEngine;

public class Frog_wmg : MonoBehaviour
{
    private enum State{ Idle, Pressed, Jumping, None }
    private State state;
    
    private Rigidbody2D rb;
    private SpriteRenderer sr;
    private Animator anim;
    private FrogGroundChecker groundChecker;
    public GameObject dotPrefab;
    public int dotCount = 30;
    public float dotSpacing = 0.1f;
    public float launchPower = 5f;
    public float maxPower = 15f;

    public PhysicsMaterial2D bounce, nonBounce;

    public float maxDragDistance = 2f; // 최대 드래그 거리

    private Vector2 startPoint;
    private Vector2 endPoint;
    private Vector2 force;

    private float pressAmount = 0f;
    private List<GameObject> dots = new List<GameObject>();
    private bool isDragging = false;

    private Transform dotParent;

    private Vector3 savedPosition;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        groundChecker = GetComponentInChildren<FrogGroundChecker>();

        savedPosition = transform.position;

        groundChecker.OnLanded += HandleLanding;
        state = State.Idle;

        GameObject dotParentObj = GameObject.Find("DotParent");
        if (dotParentObj == null)
        {
            dotParentObj = new GameObject("DotParent");
        }
        dotParent = dotParentObj.transform;

        CreateDots();
    }

    void Update()
    {
        if (Input.GetMouseButtonDown(0) && state == State.Idle)
        {
            state = State.Pressed;
            startPoint = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            isDragging = true;
        }
        else if (Input.GetMouseButton(0) && isDragging)
        {
            endPoint = Camera.main.ScreenToWorldPoint(Input.mousePosition);

            if (startPoint.x - endPoint.x < 0)
            {
                sr.flipX = true;
            }
            else
            {
                sr.flipX = false;
            }
            
            Vector2 force = CalcForce();
            ShowTrajectory(force);

            float dragDistance = Vector2.Distance(startPoint, endPoint);
            pressAmount = Mathf.Clamp01(dragDistance / maxDragDistance);
            anim.SetFloat("pressAmount", pressAmount);
        }
        else if (Input.GetMouseButtonUp(0) && isDragging)
        {
            endPoint = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            force = CalcForce();
            rb.linearVelocity = Vector2.zero;
            rb.AddForce(force, ForceMode2D.Impulse);
            state = State.Jumping;
            HideDots();
            isDragging = false;
            rb.sharedMaterial = bounce;
        }

        if (rb.linearVelocity.x < 0)
        {
            sr.flipX = true;
        }
        else if(rb.linearVelocity.x > 0)
        {
            sr.flipX = false;
        }
        
        anim.SetBool("isPressed", isDragging);
        anim.SetFloat("velocityY", rb.linearVelocityY);
        anim.SetBool("isGrounded", groundChecker.IsGrounded);
    }

    /* 점프 힘 계산하는 함수 */
    private Vector2 CalcForce()
    {
        var vector = endPoint - startPoint;
        var distance = vector.magnitude;
        var direction = vector.normalized;
        
        launchPower = Mathf.Min(distance, maxPower);
        Vector2 force = direction * launchPower;
        
        return force;
    }

    /* 착지 시 호출되는 함수 */
    private void HandleLanding()
    {
        rb.linearVelocity = Vector2.zero; // 착지 시 속도 초기화
        rb.sharedMaterial = nonBounce;
        float frogY = transform.position.y;
        float savedY = savedPosition.y;

        if (rb.linearVelocityY <= 0f && frogY > savedY + 1f)
        {
            GameManager.instance.AddScore();    // 한 칸 성공 
            UpdateSavedPosition(transform.position);
            Camera.main.GetComponent<CameraFollower>().MoveCameraToY(frogY);
        }
        state = State.Idle;
    }
    
    void CreateDots()
    {
        for (int i = 0; i < dotCount; i++)
        {
            GameObject dot = Instantiate(dotPrefab, dotParent);
            dot.SetActive(false);
            dots.Add(dot);
        }
    }

    /* 궤적 그리는 함수 */
    void ShowTrajectory(Vector2 force)
    {
        Vector2 pos = transform.position;
        for (int i = 0; i < dotCount; i++)
        {
            float t = i * dotSpacing;
            Vector2 dotPos = pos + force * t + 0.5f * Physics2D.gravity * t * t;
            dots[i].transform.position = dotPos;
            dots[i].SetActive(true);

            float scale = Mathf.Lerp(0.2f, 0f, (float)i / dotCount);
            dots[i].transform.localScale = new Vector3(scale, scale, 1f);
        }
    }

    /* 궤적 지우는 함수 */
    void HideDots()
    {
        foreach (GameObject dot in dots)
            dot.SetActive(false);
    }

    public void UpdateSavedPosition(Vector2 newPos)
    {
        savedPosition = newPos;
    }

    public Vector2 GetSavedPosition()
    {
        return savedPosition;
    }

    public void RecoverToLastSafePosition()
    {
        rb.linearVelocity = Vector2.zero;
        transform.position = savedPosition;
    }
}
