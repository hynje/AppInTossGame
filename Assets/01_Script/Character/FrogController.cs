using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

public class FrogController : MonoBehaviour
{
    private static readonly int IsPressed = Animator.StringToHash("isPressed");
    private static readonly int VelocityY = Animator.StringToHash("velocityY");
    private static readonly int Jump = Animator.StringToHash("jump");
    private static readonly int Land = Animator.StringToHash("land");
    private static readonly int PressAmount = Animator.StringToHash("pressAmount");
    private static readonly int DeathTrigger = Animator.StringToHash("deathTrigger");

    private enum State { Idle, Pressed, Jumping, Landing, Death, None }
    private State state;
    private State previousState;

    [Header("Physics")]
    [SerializeField] private PhysicsMaterial2D bounceMaterial;
    [SerializeField] private PhysicsMaterial2D nonBounceMaterial;
    [SerializeField] private float dragMultiplier = 0.5f; // 드래그 힘 계수 
    [SerializeField] private float minPower = 2.5f;
    [SerializeField] private float maxPower = 15f;
    [SerializeField] private float minYDirection = 0.3f;
    private Vector2 startPoint;
    private Vector2 endPoint;
    private Vector2 force;

    [Header("Ground Check")]
    [SerializeField] private LayerMask groundLayer; // 땅으로 인식할 레이어
    [SerializeField] private float successTime = 0.5f;

    [Header("Trajectory")]
    [SerializeField] private GameObject dotPrefab;
    [SerializeField] private int baseDotCount = 30;
    private int dotCount = 30;
    [SerializeField] private float dotSpacing = 0.1f;
    private Transform dotParent;
    private List<GameObject> dots = new List<GameObject>();

    private Rigidbody2D rb;
    private BoxCollider2D playerCollider;
    private SpriteRenderer sr;
    private Animator anim;

    private Camera mainCamera;
    private CameraFollower cameraFollower;
    private const float SingleHeight = 1f;
    private const float MultiHeight = 5f;
    private float stayTime;

    [Header("Position")]
    [SerializeField] private Vector3 startPosition;

    private bool isPressed;
    private bool isGrounded;
    private bool isDead;
    private float yVelocity;
    private float pressAmount;
    private Vector3 savedPosition;

    [Header("VFX")]
    [SerializeField] private Animator jumpVFX;
    //[SerializeField] private ParticleSystem landVFX;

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
        GameManager.I.OnRestart += InitFrog;
        dotCount = baseDotCount;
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
        //GroundCheck();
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
            case State.Landing:
                UpdateLandingState();
                break;
            case State.None:
                // None 상태는 특별한 경우 (예: 게임 오버)에 사용될 수 있습니다.
                break;
        }

        if (rb.linearVelocity.x < 0)
        {
            sr.flipX = true;
        }
        else if (rb.linearVelocity.x > 0)
        {
            sr.flipX = false;
        }

        anim.SetBool(IsPressed, isPressed);
        anim.SetFloat(VelocityY, yVelocity);
        // anim.SetBool(IsDead, isDead);
    }

    private void InitFrog()
    {
        cameraFollower.ResetCamera();
        transform.position = startPosition;

        isPressed = false;
        isGrounded = true;
        isDead = false;

        dotCount = baseDotCount; // 초기 점 개수 설정

        // Idle 상태로 시작 
        SetState(State.Idle);
        anim.Play("Frog_Idle");
        savedPosition = transform.position; // 초기 위치 저장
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
        switch (newState)
        {
            case State.Idle:
                rb.sharedMaterial = nonBounceMaterial;
                anim.ResetTrigger(Land);
                isPressed = false;
                break;
            case State.Pressed:
                isPressed = true;
                break;
            case State.Jumping:
                HideDots(); // 궤적 점들 숨기기
                isPressed = false; // 드래그 종료
                rb.sharedMaterial = bounceMaterial;
                jumpVFX.transform.position = transform.position;
                jumpVFX.SetTrigger("jump");
                AudioManager.PlaySfx(AudioBase.SFX.Player.Jump);
                anim.SetTrigger(Jump);
                break;
            case State.Landing:
                break;
            case State.Death:
                isDead = true;
                StartCoroutine(DeathFrog()); // 죽음 상태로 전환
                break;
            case State.None:
                break;
        }
    }

    private void ExitState(State oldState)
    {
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
                rb.sharedMaterial = nonBounceMaterial;
                rb.linearVelocity = Vector2.zero;
                break;
            case State.Landing:
                break;
            case State.None:
                break;
        }
    }

    private void UpdateIdleState()
    {
        // Idle 상태: 마우스 클릭을 기다림
        if (Input.GetMouseButtonDown(0) && !GameManager.I.IsGameOver)
        {
            startPoint = mainCamera.ScreenToWorldPoint(Input.mousePosition); // 클릭 시작점 저장
            SetState(State.Pressed); // Pressed 상태로 전환
            AudioManager.PlaySfx(AudioBase.SFX.Player.Crawk);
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
            SetState(State.Landing);
        }
    }

    private void UpdateLandingState()
    {
        stayTime += Time.deltaTime;
        if (isGrounded && stayTime > successTime)
        {
            HandleLanding();
        }
    }

    public void CheckLandingAnimation()
    {
        // 착지 애니메이션이 끝났을때 바닥이 있으면 점수 증가 카메라 이동
        // if (state != State.Landing) return; // 현재 상태가 Landing이 아닐 경우 무시
        //
        // SetState(State.Idle); // 착지 후 Idle 상태로 전환
        //
        // if (!isGrounded) return; // 바닥에 닿지 않았으면 무시
        //
        // HandleLanding(); // 착지 처리
    }

    private Vector2 CalcJumpForce()
    {
        var dragVector = startPoint - endPoint; // 마우스 시작점과 끝점의 차이 벡터
        var dragMagnitude = dragVector.magnitude; // 드래그 벡터의 크기 (마우스 이동 거리)
        var direction = dragVector.normalized; // 드래그 벡터의 방향 (정규화)

        // dragMagnitude에 상한, 하한 적용
        dragMagnitude *= dragMultiplier;
        dragMagnitude = Mathf.Clamp(dragMagnitude, minPower, maxPower);

        // 아래로 점프 방지 
        direction.y = Mathf.Max(minYDirection, direction.y);

        // 드래그 한 만큼 애니메이션 변겅 
        pressAmount = Mathf.Clamp01(dragMagnitude / maxPower);
        anim.SetFloat(PressAmount, pressAmount);

        Vector2 jumpForce = direction * dragMagnitude;

        return jumpForce;
    }

    private void OnCollisionEnter2D(Collision2D other)
    {
        AudioManager.PlaySfx(AudioBase.SFX.Player.Collision);
        // 땅 레이어와 충돌했는지 확인
        if (((1 << other.gameObject.layer) & groundLayer) != 0)
        {
            // 충돌 지점의 노멀 벡터가 위쪽 방향 (+y)을 가리키는지 확인
            // 즉, 캐릭터가 오브젝트의 위쪽에 닿았을 때
            if (other.GetContact(0).normal.y > 0.9f)
            {
                isGrounded = true;
                // 점프 중이었다면 착지 로직 실행
                if (state == State.Jumping)
                {
                    SetState(State.Landing);
                }
            }
        }
    }

    private void OnCollisionExit2D(Collision2D other)
    {
        // 땅 레이어에서 떨어졌을 때
        if (((1 << other.gameObject.layer) & groundLayer) != 0)
        {
            isGrounded = false;
            stayTime = 0f;
        }
    }

    private void HandleLanding()
    {
        float frogY = transform.position.y;
        float savedY = savedPosition.y;

        if (frogY > savedY + SingleHeight)
        {
            if (frogY - savedY > MultiHeight)
            {
                // 2칸 이상 올라갔을 때
                GameManager.I.AddScore(3);
                UpdateSavedPosition(transform.position);
                cameraFollower.MoveCameraToY(frogY);
            }
            else
            {
                GameManager.I.AddScore();    // 한 칸 성공 
                UpdateSavedPosition(transform.position);
                cameraFollower.MoveCameraToY(frogY);
            }
            dotCount = Mathf.Max(3, baseDotCount - (GameManager.I.CurrentScore * 5)); // 점 개수 조정 (점수에 따라 감소)
        }

        SetState(State.Idle);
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
    [SerializeField] private Vector2 jumpingColliderSize = new Vector2(0.76f, 0.43f);  // 점프 시 사용하는 콜라이더 크기
    [SerializeField] private Vector2 jumpingColliderOffset = new Vector2(0f, -0.03f); // 콜라이더의 위치 오프셋

    private void ShowTrajectory(Vector2 f)
    {
        // 박스캐스트 시작 위치를 콜라이더 중심 위치로 설정
        Vector2 castCenter = (Vector2)transform.position + jumpingColliderOffset;
        Vector2 colliderSize = jumpingColliderSize;

        // 초기 속도 = 힘 / 질량
        Vector2 currentVelocity = f / rb.mass;

        Vector2 gravity = Physics2D.gravity;
        float drag = rb.linearDamping;
        float mass = rb.mass;
        float timeStep = dotSpacing;

        int hitCount = 0;

        for (int i = 0; i < dotCount; i++)
        {
            // 현재 궤적 점 위치를 castCenter 위치에 맞춰서 배치
            dots[i].transform.position = castCenter;
            dots[i].SetActive(true);

            // 디버그용 박스 캐스트 시각화 (씬에서 확인 가능)
            DrawBoxCastGizmo(castCenter, colliderSize);

            // 항력에 의한 가속도 계산
            Vector2 accelerationDueToDrag = -currentVelocity * drag / mass;

            // 총 가속도 = 중력 + 항력
            Vector2 totalAcceleration = gravity + accelerationDueToDrag;

            // 속도 업데이트
            currentVelocity += totalAcceleration * timeStep;

            // 속도를 기반으로 다음 이동 벡터 계산
            Vector2 nextMovementVector = currentVelocity * timeStep;

            // BoxCast로 충돌 검사 (다음 이동 경로 상의 충돌 예측)
            RaycastHit2D hit = Physics2D.BoxCast(
                castCenter,
                colliderSize,
                0f,
                nextMovementVector.normalized,
                nextMovementVector.magnitude,
                groundLayer
            );

            // 첫 번째 충돌 처리
            if (hitCount == 0 && hit.collider != null)
            {
                // 바닥이 아닌 곳에 부딪힌 경우 반사 처리 (예: 벽, 천장)
                if (hit.normal.y <= 0.9f)
                {
                    Vector2 reflection = Vector2.Reflect(currentVelocity.normalized, hit.normal);
                    currentVelocity = reflection * currentVelocity.magnitude;
                }

                hitCount++; // 첫 충돌 처리 완료
            }
            // 두 번째 이후 충돌 시 궤적 중단
            else if (hit.collider != null && hitCount > 0)
            {
                currentVelocity = Vector2.zero;

                // 남은 점은 비활성화
                for (int j = i + 1; j < dotCount; j++)
                {
                    if (j < dots.Count)
                        dots[j].SetActive(false);
                }

                break; // 궤적 예측 종료
            }

            // 다음 위치로 castCenter 이동
            castCenter += nextMovementVector;

            // 점 크기를 뒤로 갈수록 작게 줄임
            float scale = Mathf.Lerp(0.2f, 0f, (float)i / dotCount);
            dots[i].transform.localScale = new Vector3(scale, scale, 1f);
        }
    }

    // 박스 캐스트의 경계선 시각화용 함수 (Scene 뷰에서 확인 가능)
    private void DrawBoxCastGizmo(Vector2 center, Vector2 size)
    {
        Vector2 half = size * 0.5f;

        Vector2 topLeft = center + new Vector2(-half.x, half.y);
        Vector2 topRight = center + new Vector2(half.x, half.y);
        Vector2 bottomRight = center + new Vector2(half.x, -half.y);
        Vector2 bottomLeft = center + new Vector2(-half.x, -half.y);

        Debug.DrawLine(topLeft, topRight, Color.green, 0.1f);
        Debug.DrawLine(topRight, bottomRight, Color.green, 0.1f);
        Debug.DrawLine(bottomRight, bottomLeft, Color.green, 0.1f);
        Debug.DrawLine(bottomLeft, topLeft, Color.green, 0.1f);
    }



    public void ChangeDeathState()
    {
        SetState(State.Death);
    }

    private IEnumerator DeathFrog()
    {
        rb.linearVelocity = Vector2.zero; // 죽음 시 속도 초기화
        rb.sharedMaterial = nonBounceMaterial; // 죽음 시 튕기지 않는 재질 적용
        rb.AddForceY(5f, ForceMode2D.Impulse); // 죽음 시 약간의 힘을 주어 아래로 떨어지게 함
        anim.SetTrigger(DeathTrigger); // 죽음 애니메이션 트리거

        AudioManager.PlaySfx(AudioBase.SFX.Player.Death);
        AudioManager.StopBgm();

        yield return new WaitForSeconds(1f); // 애니메이션 재생 시간 대기

        GameManager.I.TriggerGameOver(); // 게임 오버 트리거
    }

    // 궤적 지우는 함수
    private void HideDots()
    {
        foreach (GameObject dot in dots)
            dot.SetActive(false);
    }
}
