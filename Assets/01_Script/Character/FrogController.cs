using System.Collections.Generic;
using UnityEngine;

public class FrogController : MonoBehaviour
{
    private static readonly int IsPressed = Animator.StringToHash("isPressed");
    private static readonly int VelocityY = Animator.StringToHash("velocityY");
    private static readonly int Jump = Animator.StringToHash("jump");
    private static readonly int Land = Animator.StringToHash("land");
    private static readonly int PressAmount = Animator.StringToHash("pressAmount");
    private static readonly int IsDead = Animator.StringToHash("isDead");

    private enum State{ Idle, Pressed, Jumping, None }
    private State state;
    private State previousState;

    [Header("Physics")] 
    [SerializeField] private PhysicsMaterial2D bounceMaterial;
    [SerializeField] private PhysicsMaterial2D nonBounceMaterial;
    [SerializeField] private float minPower = 2.5f;
    [SerializeField] private float maxPower = 15f;
    [SerializeField] private float minYDirection = 0.3f;
    private Vector2 startPoint;
    private Vector2 endPoint;
    private Vector2 force;
    
    [Header("Ground Check")]
    [SerializeField] private Vector2 boxCastSize = new(0.5f, 0.1f); // BoxCast의 크기 (가로, 세로)
    [SerializeField] private float boxCastMaxDistance = 0.1f; // BoxCast를 쏠 최대 거리
    [SerializeField] private LayerMask groundLayer; // 땅으로 인식할 레이어
    
    [Header("Trajectory")]
    [SerializeField] private GameObject dotPrefab;
    [SerializeField] private int dotCount = 30;
    [SerializeField] private float dotSpacing = 0.1f;
    private Transform dotParent;
    private List<GameObject> dots = new List<GameObject>();
    
    private Rigidbody2D rb;
    private BoxCollider2D playerCollider; 
    private SpriteRenderer sr;
    private Animator anim;
    
    private Camera mainCamera;
    private CameraFollower cameraFollower;
    
    private bool isPressed;
    private bool isGrounded;
    private bool isDead;
    private float yVelocity;
    private float pressAmount;
    private Vector3 savedPosition;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<BoxCollider2D>();
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        mainCamera = Camera.main;
        cameraFollower = mainCamera?.GetComponent<CameraFollower>();
    }
    
    private void Start()
    {
        isPressed = false;
        isGrounded = true;
        isDead = false;
        
        // Idle 상태로 시작 
        SetState(State.Idle);
        
        GameObject dotParentObj = GameObject.Find("DotParent");
        if (dotParentObj == null)
        {
            dotParentObj = new GameObject("DotParent");
        }
        dotParent = dotParentObj.transform;

        CreateDots();
    }

    private void Update()
    {
        GroundCheck();
        yVelocity = rb.linearVelocity.y;
        
        switch (state)
        {
            case State.Idle:
                UpdateIdleState();
                break;

            case State.Pressed:
                UpdatePressedState();
                break;

            case State.Jumping:
                UpdateJumpingState();
                break;

            case State.None:
                // None 상태는 특별한 경우 (예: 게임 오버)에 사용될 수 있습니다.
                break;
        }
        
        if (rb.linearVelocity.x < 0)
        {
            sr.flipX = true;
        }
        else if(rb.linearVelocity.x > 0)
        {
            sr.flipX = false;
        }
        
        anim.SetBool(IsPressed, isPressed);
        anim.SetFloat(VelocityY, yVelocity);
        anim.SetBool(IsDead, isDead);
    }
    
    private void SetState(State newState)
    {
        if (state == newState) return; // 동일한 상태로의 전환은 무시

        ExitState(state); // 이전 상태의 Exit 로직 호출
        previousState = state; // 이전 상태 업데이트
        state = newState; // 새 상태 설정
        EnterState(state); // 새 상태의 Enter 로직 호출
    }

    private void EnterState(State newState)
    {
        Debug.Log($"Entering State: {newState}");
        switch (newState)
        {
            case State.Idle:
                isPressed = false;
                break;
            case State.Pressed:
                isPressed = true;
                break;
            case State.Jumping:
                HideDots(); // 궤적 점들 숨기기
                isPressed = false; // 드래그 종료
                rb.sharedMaterial = bounceMaterial;
                anim.SetTrigger(Jump);
                break;
            case State.None:
                break;
        }
    }
    
    private void ExitState(State oldState)
    {
        Debug.Log($"Exiting State: {oldState}");
        switch (oldState)
        {
            case State.Idle:
                break;
            case State.Pressed:
                HideDots(); // Pressed 상태 종료 시 궤적 숨기기 (취소된 경우)
                isPressed = false;
                break;
            case State.Jumping:
                anim.SetTrigger(Land);
                rb.linearVelocity = Vector2.zero;
                rb.sharedMaterial = nonBounceMaterial;
                HandleLanding();
                break;
            case State.None:
                break;
        }
    }
    
    private void UpdateIdleState()
    {
        // Idle 상태: 마우스 클릭을 기다림
        if (Input.GetMouseButtonDown(0))
        {
            startPoint = mainCamera.ScreenToWorldPoint(Input.mousePosition); // 클릭 시작점 저장
            SetState(State.Pressed); // Pressed 상태로 전환
        }
    }
    
    private void UpdatePressedState()
    {
        // Pressed 상태: 마우스 드래그 중
        if (Input.GetMouseButton(0)) // 마우스를 누르고 있는 동안
        {
            endPoint = mainCamera.ScreenToWorldPoint(Input.mousePosition); // 현재 마우스 위치 업데이트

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
        }
        else if (Input.GetMouseButtonUp(0)) // 마우스를 뗏을 때 (점프 실행)
        {
            endPoint = mainCamera.ScreenToWorldPoint(Input.mousePosition); // 최종 마우스 뗀 위치 저장
            force = CalcJumpForce(); // 최종 점프 힘 계산
            rb.linearVelocity = Vector2.zero; // 점프 전 혹시 모를 속도 초기화 (안정성)
            rb.AddForce(force, ForceMode2D.Impulse); // 플레이어에게 힘 가하기
            SetState(State.Jumping); // Jumping 상태로 전환
        }
        else // 마우스를 떼지 않았는데 Input.GetMouseButton(0)도 false인 경우 (예: 창 밖으로 드래그)
        {
            SetState(State.Idle); // 드래그가 취소된 것으로 간주하고 Idle 상태로 돌아감
        }
    }

    private void UpdateJumpingState()
    {
        if (yVelocity < 0f && isGrounded)
        {
            SetState(State.Idle);
        }
    }
    
    private Vector2 CalcJumpForce()
    {
        var dragVector = startPoint - endPoint; // 마우스 시작점과 끝점의 차이 벡터
        var dragMagnitude = dragVector.magnitude; // 드래그 벡터의 크기 (마우스 이동 거리)
        var direction = dragVector.normalized; // 드래그 벡터의 방향 (정규화)
        
        // dragMagnitude에 상한, 하한 적용
        dragMagnitude = Mathf.Clamp(dragMagnitude, minPower, maxPower);
        
        // 아래로 점프 방지 
        direction.y = Mathf.Max(minYDirection, direction.y);
        
        // 드래그 한 만큼 애니메이션 변겅 
        pressAmount = Mathf.Clamp01(dragMagnitude / maxPower);
        anim.SetFloat(PressAmount, pressAmount);
        
        Vector2 jumpForce = direction * dragMagnitude;
        
        return jumpForce;
    }

    private void GroundCheck()
    {
        Vector2 boxCastOrigin = (Vector2)playerCollider.bounds.center + Vector2.down * (playerCollider.bounds.extents.y + boxCastMaxDistance / 2f);
        int layerMask = groundLayer; // groundLayer만 검사
        
        RaycastHit2D hit = Physics2D.BoxCast(boxCastOrigin, boxCastSize, 0f, Vector2.down, boxCastMaxDistance, layerMask);
        
        // 충돌한 콜라이더가 있다면 true
        isGrounded = hit.collider != null;
    }
    
    private void HandleLanding()
    {
        float frogY = transform.position.y;
        float savedY = savedPosition.y;

        if (frogY > savedY + 1f)
        {
            GameManager.I.AddScore();    // 한 칸 성공 
            UpdateSavedPosition(transform.position);
            cameraFollower.MoveCameraToY(frogY);
        }
    }
    
    private void UpdateSavedPosition(Vector2 newPos)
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
    
    // 궤적 점들을 생성하는 함수
    private void CreateDots()
    {
        for (int i = 0; i < dotCount; i++)
        {
            GameObject dot = Instantiate(dotPrefab, dotParent);
            dot.SetActive(false); // 처음에는 비활성화
            dots.Add(dot);
        }
    }

    // 궤적 그리는 함수
    private void ShowTrajectory(Vector2 f)
    {
        Vector2 pos = transform.position; // 현재 플레이어 위치
        // Rigidbody2D의 drag를 고려한 궤적 예측 (수치 적분)
        Vector2 currentVelocity = f / rb.mass; 
        Vector2 gravity = Physics2D.gravity; 
        float drag = rb.linearDamping; // Rigidbody의 drag 값 사용
        float mass = rb.mass; 
        float timeStep = dotSpacing; 

        for (int i = 0; i < dotCount; i++)
        {
            // 현재 위치를 점에 할당
            dots[i].transform.position = pos;
            dots[i].SetActive(true); 

            // 다음 위치 계산을 위한 가속도 계산 (중력 + 항력)
            Vector2 accelerationDueToDrag = -currentVelocity * drag / mass; 
            Vector2 totalAcceleration = gravity + accelerationDueToDrag;

            // 속도 업데이트
            currentVelocity += totalAcceleration * timeStep; 
            // 위치 업데이트
            pos += currentVelocity * timeStep;   
            
            // 점 크기 조절
            float scale = Mathf.Lerp(0.2f, 0f, (float)i / dotCount);
            dots[i].transform.localScale = new Vector3(scale, scale, 1f);
        }
    }

    // 궤적 지우는 함수
    private void HideDots()
    {
        foreach (GameObject dot in dots)
            dot.SetActive(false);
    }
    
    #region Debug
    // todo : 이 부분은 나중에 삭제
    private void OnDrawGizmos()
    {
        // 플레이어 콜라이더가 없으면 그리지 않음
        if (playerCollider == null) return;

        // 현재 상태에 따라 BoxCast의 높이 설정
        float gizmoBoxHeight = boxCastSize.y;
        Vector2 gizmoBoxCastSize = new Vector2(boxCastSize.x, gizmoBoxHeight);

        // BoxCast의 시작점 계산
        Vector2 gizmoBoxCastOrigin = (Vector2)playerCollider.bounds.center + Vector2.down * (playerCollider.bounds.extents.y + gizmoBoxHeight / 2f);
        
        Gizmos.color = Color.blue;
        // BoxCast의 시작 사각형 그리기
        Gizmos.DrawWireCube(gizmoBoxCastOrigin, gizmoBoxCastSize);
        // BoxCast의 끝 사각형 그리기 (최대 거리만큼 아래로 이동)
        Vector2 gizmoBoxCastEnd = gizmoBoxCastOrigin + Vector2.down * boxCastMaxDistance;
        Gizmos.DrawWireCube(gizmoBoxCastEnd, gizmoBoxCastSize);
        // 시작점과 끝점을 연결하는 선 그리기
        Gizmos.DrawLine(gizmoBoxCastOrigin, gizmoBoxCastEnd);
    }
    #endregion
    
}
