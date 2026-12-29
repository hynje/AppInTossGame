using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D.Animation;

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
    [SerializeField] private LayerMask playerLayer;
    [SerializeField] private LayerMask groundLayer; // 땅으로 인식할 레이어
    [SerializeField] private float successTime = 0.5f;
    private Vector2 lastNormal = Vector2.up;

    [Header("Trajectory")]
    [SerializeField] private GameObject dotPrefab;
    [SerializeField] private int baseDotCount = 30;
    [SerializeField] private float dotSpacing = 0.1f;
    [SerializeField] private int minDotsCount = 5;
    [SerializeField] private int delta = 3;
    private int dotCount = 30;
    private Transform dotParent;
    private List<GameObject> dots = new List<GameObject>();

    private Rigidbody2D rb;
    private BoxCollider2D playerCollider;
    private SpriteRenderer sr;
    private SpriteLibrary sl;
    private Animator anim;

    private Camera mainCamera;
    private CameraFollower cameraFollower;
    private const float SingleHeight = 1f;
    private const float MultiHeight = 5f;
    private float stayTime;
    private Vector2 preStepVelocity; // 충돌로 바뀌기 전 속도. 직접 반사 계산에 사용

    [Header("Position")]
    [SerializeField] private Vector3 startPosition;

    private bool isPressed;
    private bool isGrounded;
    private bool isDead;
    private float yVelocity;
    private float pressAmount;
    private Vector3 savedPosition;
    private const int MultiScore = 2;
    private const float ScreenBlock = 0.86f;
    private int jumpFailCount;

    [Header("VFX")] 
    [SerializeField] private Animator jumpVFX;
    
    [Header("Skin")]
    [SerializeField] private SpriteLibraryAsset[] skinAssets;
    public enum SkinType { GreenFrog = 0, PinkFrog = 50, Cat = 100, Armadillo = 200, Spider = 300}
    private SkinType selectedSkinAsset;
    
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<BoxCollider2D>();
        sr = GetComponent<SpriteRenderer>();
        sl = GetComponent<SpriteLibrary>();
        anim = GetComponent<Animator>();
        mainCamera = Camera.main;
        cameraFollower = mainCamera?.GetComponent<CameraFollower>();
    }

    private void Start()
    {
        selectedSkinAsset = (SkinType)GameManager.I.Skin;   // GameManager에서 PlayerPref으로부터 읽어온 값 할당 
        ChangeCharacterSkin(selectedSkinAsset);
        GameManager.I.OnRestart += InitFrog;
        GameManager.I.OnCharacterSkinChanged += ChangeCharacterSkin;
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

    private void FixedUpdate()
    {
        // 충돌 콜백 시점에는 벽 방향 속도가 이미 0이라, 물리 계산 전 속도에 이번 스텝의 중력분을 더해 저장한다
        preStepVelocity = rb.linearVelocity + Physics2D.gravity * (rb.gravityScale * Time.fixedDeltaTime);
    }

    private void InitFrog()
    {
        cameraFollower.ResetCamera();
        transform.position = startPosition;

        isPressed = false;
        isGrounded = false;
        isDead = false;
        jumpFailCount = 0;

        dotCount = baseDotCount; // 초기 점 개수 설정

        // Idle 상태로 시작 
        SetState(State.Idle);
        anim.Play("Frog_Idle");
        savedPosition = transform.position; // 초기 위치 저장
    }

    public void ChangeCharacterSkin(SkinType newSkinType)
    {
        selectedSkinAsset = newSkinType;
        switch (newSkinType)
        {
            case SkinType.GreenFrog:
                sl.spriteLibraryAsset = skinAssets[0];
                break;
            case SkinType.PinkFrog:
                sl.spriteLibraryAsset = skinAssets[1];
                break;
            case SkinType.Cat:
                sl.spriteLibraryAsset = skinAssets[2];
                break;
            case SkinType.Armadillo:
                sl.spriteLibraryAsset = skinAssets[3];
                break;
            case SkinType.Spider:
                sl.spriteLibraryAsset = skinAssets[4];
                break;
        }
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
                ResetAnimParameters();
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
                jumpFailCount++;
                break;
            case State.Landing:
                break;
            case State.Death:
                rb.linearVelocity = Vector2.zero;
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
                break;
            case State.Landing:
                break;
            case State.None:
                break;
        }
    }

    private void UpdateIdleState()
    {
        if (jumpFailCount >= 3 && GameManager.I.CurrentScore == 0) // 3회 이상 성공하지 못하면 튜토리얼 다시 띄우기 
        {
            GameManager.I.JumpFaliCallback();
            jumpFailCount = 0;
        }
        // Idle 상태: 마우스 클릭을 기다림
        if (GameManager.I.IsSettingPanelOpen == false && Input.GetMouseButtonDown(0) && !GameManager.I.IsGameOver && isGrounded)
        {
            if (Input.mousePosition.y >= Screen.height * ScreenBlock)
            {
                return;
            }

            startPoint = mainCamera.ScreenToWorldPoint(Input.mousePosition); // 클릭 시작점 저장
            SetState(State.Pressed); // Pressed 상태로 전환

            switch (selectedSkinAsset)
            {
                case SkinType.GreenFrog:
                    AudioManager.PlaySfx(AudioBase.SFX.Player.Crawk);
                    break;
                case SkinType.PinkFrog:
                    AudioManager.PlaySfx(AudioBase.SFX.Player.Crawk);
                    break;
                case SkinType.Cat:
                    AudioManager.PlaySfx(AudioBase.SFX.Player.Meow);
                    break;
                case SkinType.Armadillo:
                    AudioManager.PlaySfx(AudioBase.SFX.Player.Armadillo);
                    break;
                case SkinType.Spider:
                    AudioManager.PlaySfx(AudioBase.SFX.Player.Spider);
                    break;
            }
        }
    }

    private void UpdatePressedState()
    {
        // Pressed 상태: 마우스 드래그 중
        if (GameManager.I.IsSettingPanelOpen == false &&  Input.GetMouseButton(0)) // 마우스를 누르고 있는 동안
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
        else if (GameManager.I.IsSettingPanelOpen == false &&  Input.GetMouseButtonUp(0)) // 마우스를 뗏을 때 (점프 실행)
        {
            endPoint = mainCamera.ScreenToWorldPoint(Input.mousePosition); // 최종 마우스 뗀 위치 저장
            force = CalcJumpForce(); // 최종 점프 힘 계산
            rb.linearVelocity = Vector2.zero; // 점프 전 혹시 모를 속도 초기화 (안정성)
            rb.AddForce(force, ForceMode2D.Impulse); // 플레이어에게 힘 가하기
            SetState(State.Jumping); // Jumping 상태로 전환
        }
        else if(GameManager.I.IsSettingPanelOpen == false) // 마우스를 떼지 않았는데 Input.GetMouseButton(0)도 false인 경우 (예: 창 밖으로 드래그)
        {
            SetState(State.Idle); // 드래그가 취소된 것으로 간주하고 Idle 상태로 돌아감
        }
    }

    private void UpdateJumpingState()
    {
        if (yVelocity <= 0f && isGrounded)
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
        if (state != State.Landing && GameManager.I.IsGameOver == false)
        {
            Bridge.Haptic("basicMedium");

            AudioManager.PlaySfx(AudioBase.SFX.Player.Collision);
        }
        // 땅 레이어와 충돌했는지 확인
        if (((1 << other.gameObject.layer) & groundLayer) != 0)
        {
            // 충돌 지점의 노멀 벡터가 위쪽 방향 (+y)을 가리키는지 확인
            // 즉, 캐릭터가 오브젝트의 위쪽에 닿았을 때
            foreach (var contact in other.contacts)
            {
                lastNormal = contact.normal;
                if (contact.normal.y > 0.9f)
                {
                    isGrounded = true;
                    rb.sharedMaterial = nonBounceMaterial;
                    rb.linearVelocity = Vector2.zero;
                    // 점프 중이었다면 착지 로직 실행
                    if (state == State.Jumping)
                    {
                        SetState(State.Landing);
                        break;
                    }
                } 
            }
        }

        BounceOffSurface(other);
    }

    // 벽에 붙은 채 벽 쪽으로 점프하면 Enter가 다시 오지 않으므로 Stay에서도 반사시킨다
    private void OnCollisionStay2D(Collision2D other)
    {
        BounceOffSurface(other);
    }

    // 재질의 탄성을 쓰면 착지할 때도 튀어 오르므로, 윗면이 아닌 면에서만 직접 반사시킨다
    private void BounceOffSurface(Collision2D other)
    {
        if (state != State.Jumping) return;

        Vector2 normal = other.GetContact(0).normal;
        if (normal.y > 0.9f) return;

        // 이동 발판에서도 자연스럽게 튕기도록 상대 속도로 계산
        Vector2 surfaceVelocity = other.rigidbody != null ? other.rigidbody.linearVelocity : Vector2.zero;
        Vector2 relativeVelocity = preStepVelocity - surfaceVelocity;
        if (Vector2.Dot(relativeVelocity, normal) >= 0f) return; // 이미 멀어지는 중

        rb.linearVelocity = Vector2.Reflect(relativeVelocity, normal) + surfaceVelocity;
        preStepVelocity = rb.linearVelocity; // 같은 스텝에 다른 면과도 닿았을 때를 대비
    }

    private void OnCollisionExit2D(Collision2D other)
    {
        if (lastNormal.y <= 0.9f) return;
        if (((1 << other.gameObject.layer) & groundLayer) != 0) // 땅 레이어에서 점프 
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
                // 2칸 이상 올라갔을 때 2점
                GameManager.I.AddScore(MultiScore);
                jumpFailCount = 0;
                UpdateSavedPosition(transform.position);
                cameraFollower.MoveCameraToY(frogY);
            }
            else
            {
                GameManager.I.AddScore();    // 한 칸 성공 
                jumpFailCount = 0;
                UpdateSavedPosition(transform.position);
                cameraFollower.MoveCameraToY(frogY);
            }
            dotCount = Mathf.Max(minDotsCount, baseDotCount - (GameManager.I.CurrentScore * 5)); // 점 개수 조정 (점수에 따라 감소)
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
            dots.Add(dot);
            dot.SetActive(false); // 처음에는 비활성화
        }
    }

    private void ShowTrajectory(Vector2 f)
    {
        // 박스캐스트 시작 위치를 콜라이더 중심 위치로 설정
        Vector2 castCenter = (Vector2)transform.position + playerCollider.offset;

        Vector2 colliderSize = playerCollider.size;

        // 초기 속도 = 힘 / 질량
        Vector2 currentVelocity = f / rb.mass;

        Vector2 gravity = Physics2D.gravity;
        float drag = rb.linearDamping;
        float mass = rb.mass;
        float timeStep = dotSpacing / delta;
        int totalIterations = dotCount * delta; 

        int hitCount = 0;
        int dotIndex = 0; // dots 배열의 인덱스를 관리

        for (int i = 0; i < totalIterations; i++)
        {
            if (i % delta == 0)
            {
                // dots 배열의 범위를 벗어나지 않도록 확인
                if (dotIndex < dots.Count)
                {
                    // 현재 궤적 점 위치를 castCenter 위치에 맞춰서 배치
                    dots[dotIndex].transform.position = castCenter;
                    dots[dotIndex].SetActive(true);
                    
                    // 점 크기를 뒤로 갈수록 작게 줄임 (총 dotCount 기준으로 스케일 조정)
                    float scale = Mathf.Lerp(0.2f, 0f, (float)dotIndex / dotCount);
                    dots[dotIndex].transform.localScale = new Vector3(scale, scale, 1f);
                }
                else
                {
                    // dotCount를 초과하는 dot은 비활성화
                    break;
                }
            }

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
                ~playerLayer
            );

            // 첫 번째 충돌 처리
            if (hitCount == 0 && hit.collider != null)
            {
                // 바닥이 아닌 곳에 부딪힌 경우 반사 처리 (예: 벽, 천장)
                if (hit.normal.y <= 0.9f)
                {
                    Vector2 reflection = Vector2.Reflect(currentVelocity.normalized, hit.normal);
                    currentVelocity = reflection * currentVelocity.magnitude;

                    castCenter += currentVelocity * timeStep;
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
            else    // 충돌이 없는 경우 다음 위치로 castCenter 이동
            {
                castCenter += nextMovementVector;
            }
            
            if (i % delta == 0)
            {
                dotIndex++;
            }
        }
        
        // 남은 dot이 있다면 모두 비활성화
        for (int j = dotIndex; j < dotCount; j++)
        {
            if (j < dots.Count)
                dots[j].SetActive(false);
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
        Bridge.Haptic("confetti");
        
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
    
    // 애니메이터 변수 초기화 함수
    private void ResetAnimParameters()
    {
        anim.SetFloat(PressAmount,0f);
        anim.ResetTrigger(Land);
        anim.ResetTrigger(Jump);
    }
}
