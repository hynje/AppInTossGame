using System.Collections.Generic;
using UnityEngine;

public class Frog_wmg : MonoBehaviour
{
    private enum State{ Idle, Pressed, Jumping, None }
    private State state;
    
    private Rigidbody2D rb;
    private BoxCollider2D playerCollider; 
    private SpriteRenderer sr;
    private Animator anim;
    private FrogGroundChecker groundChecker;
    
    // 궤적 관련 변수
    [SerializeField] private GameObject dotPrefab;
    [SerializeField] private int dotCount = 30;
    [SerializeField] private float dotSpacing = 0.1f;
    private Transform dotParent;
    
    [SerializeField] private float launchPower = 5f;
    [SerializeField] private float maxPower = 15f;
    
    // 착지 판정을 위한 변수
    [SerializeField] private Vector2 boxCastSize = new Vector2(0.5f, 0.1f); // BoxCast의 크기 (가로, 세로)
    [SerializeField] private float boxCastMaxDistance = 0.1f; // BoxCast를 쏠 최대 거리
    [SerializeField] private LayerMask groundLayer; // 땅으로 인식할 레이어 설정 (인스펙터에서 선택)

    [SerializeField] private PhysicsMaterial2D bounce, nonBounce;

    public float maxDragDistance = 2f; // 최대 드래그 거리

    private Vector2 startPoint;
    private Vector2 endPoint;
    private Vector2 force;

    private float pressAmount = 0f;
    private List<GameObject> dots = new List<GameObject>();
    private bool isDragging = false;
    
    private Vector3 savedPosition;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        playerCollider =  GetComponent<BoxCollider2D>();
        anim = GetComponent<Animator>();
        groundChecker = GetComponentInChildren<FrogGroundChecker>();

        savedPosition = transform.position;

        //groundChecker.OnLanded += HandleLanding;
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
        switch (state)
        {
            case State.Idle:
                // Idle 상태: 마우스 클릭을 기다림
                if (Input.GetMouseButtonDown(0))
                {
                    state = State.Pressed; // Pressed 상태로 전환
                    startPoint = Camera.main.ScreenToWorldPoint(Input.mousePosition); // 클릭 시작점 저장
                    isDragging = true; // 드래그 시작 플래그 설정
                }
                break;

            case State.Pressed:
                // Pressed 상태: 마우스 드래그 중
                if (Input.GetMouseButton(0)) // 마우스를 누르고 있는 동안
                {
                    endPoint = Camera.main.ScreenToWorldPoint(Input.mousePosition); // 현재 마우스 위치 업데이트

                    // 마우스 드래그 방향에 따라 플레이어 스프라이트 뒤집기
                    if (startPoint.x - endPoint.x < 0)
                    {
                        sr.flipX = true; // 오른쪽으로 드래그 시 스프라이트 뒤집기
                    }
                    else
                    {
                        sr.flipX = false; // 왼쪽으로 드래그 시 스프라이트 원래대로
                    }
                    
                    force = CalcJumpForce(); // 점프 힘 계산
                    ShowTrajectory(force); // 궤적 보여주기

                    // 드래그 거리에 따른 애니메이션 pressAmount 설정
                    float dragDistance = Vector2.Distance(startPoint, endPoint);
                    // maxPower를 기준으로 Clamp01 (0~1 사이 값으로 정규화)
                    pressAmount = Mathf.Clamp01(dragDistance / maxPower); 
                    anim.SetFloat("pressAmount", pressAmount);
                }
                else if (Input.GetMouseButtonUp(0)) // 마우스를 뗐을 때 (점프 실행)
                {
                    endPoint = Camera.main.ScreenToWorldPoint(Input.mousePosition); // 최종 마우스 뗀 위치 저장
                    force = CalcJumpForce(); // 최종 점프 힘 계산
                    rb.linearVelocity = Vector2.zero; // 점프 전 혹시 모를 속도 초기화 (안정성)
                    rb.AddForce(force, ForceMode2D.Impulse); // 플레이어에게 힘 가하기
                    state = State.Jumping; // Jumping 상태로 전환
                    HideDots(); // 궤적 점들 숨기기
                    isDragging = false; // 드래그 종료 플래그 설정
                    rb.sharedMaterial = bounce; // 점프 중에는 튕기는 재질 적용
                }
                else // 마우스를 떼지 않았는데 Input.GetMouseButton(0)도 false인 경우 (예: 창 밖으로 드래그)
                {
                    // 드래그가 취소된 것으로 간주하고 Idle 상태로 돌아감
                    state = State.Idle;
                    isDragging = false;
                    HideDots();
                    anim.SetFloat("pressAmount", 0f); // 애니메이션 리셋
                }
                break;

            case State.Jumping:
                // Jumping 상태: 착지 판정
                if (IsGrounded()) // 땅에 착지했는지 확인
                {
                    // Debug.Log("착지!");
                    rb.sharedMaterial = nonBounce; // 착지 시 튕기지 않는 재질 적용
                    HandleLanding(); // 착지 처리 함수 호출 (점수, 카메라 등)
                    state = State.Idle; // Idle 상태로 전환하여 다시 점프 가능하게 함
                }
                break;

            case State.None:
                // None 상태는 특별한 경우 (예: 게임 오버)에 사용될 수 있습니다.
                // 현재는 사용되지 않으므로 비워둡니다.
                break;
        }

        // --- 모든 상태에서 공통적으로 실행되는 로직 ---

        // 플레이어 이동 방향에 따른 스프라이트 뒤집기 (점프 중에도 적용)
        // 이 로직은 드래그 방향 뒤집기와는 별개로, 현재 속도에 따라 캐릭터 방향을 결정합니다.
        if (rb.linearVelocity.x < 0)
        {
            sr.flipX = true;
        }
        else if(rb.linearVelocity.x > 0)
        {
            sr.flipX = false;
        }

        // 애니메이터 파라미터 업데이트 (모든 상태에서 애니메이션을 부드럽게 전환하기 위함)
        anim.SetBool("isPressed", isDragging); // 드래그 중인지 애니메이터에 전달
        anim.SetFloat("velocityY", rb.linearVelocity.y); // 수직 속도를 애니메이터에 전달 (점프/낙하 애니메이션)
        anim.SetBool("isGrounded", IsGrounded()); // 땅에 닿았는지 애니메이터에 전달 (착지/점프 애니메이션)
    
    }

    /* 점프 힘 계산하는 함수 */
    private Vector2 CalcJumpForce()
    {
        var dragVector = startPoint - endPoint;
        var dragMagnitude = dragVector.magnitude;
        var direction = dragVector.normalized;

        // 힘이 매우 작을 경우 위쪽으로 점프 
        if (dragMagnitude < 0.01f)
        {
            direction = Vector2.up;
        }
        
        dragMagnitude = Mathf.Min(dragMagnitude, maxPower);
        Vector2 jumpForce = direction * dragMagnitude;
        
        return jumpForce;
    }
    
    /* 착지 판정 함수 */
    public bool IsGrounded()
    {
        Vector2 boxCastOrigin = (Vector2)playerCollider.bounds.center + Vector2.down * (playerCollider.bounds.extents.y + boxCastMaxDistance / 2f);
        int layerMask = groundLayer; // groundLayer만 검사
        
        RaycastHit2D hit = Physics2D.BoxCast(boxCastOrigin, boxCastSize, 0f, Vector2.down, boxCastMaxDistance, layerMask);
        
        // 충돌한 콜라이더가 있다면 true 반환
        return hit.collider != null;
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
