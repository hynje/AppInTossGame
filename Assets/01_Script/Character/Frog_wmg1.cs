using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Frog_wmg1 : MonoBehaviour
{
    private enum State { Idle, Pressed, Jumping, Dead, None }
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
    [SerializeField] private Vector2 boxOffset = Vector2.zero;
    [SerializeField] private LayerMask groundLayer; // 땅으로 인식할 레이어 설정 (인스펙터에서 선택)

    [SerializeField] private PhysicsMaterial2D bounce, nonBounce;

    public float maxDragDistance = 2f; // 최대 드래그 거리
    public float maxJumpAngle = 75f; // 최대 점프 각도 (도 단위)

    private Vector2 startPoint;
    private Vector2 endPoint;
    private Vector2 force;

    private float pressAmount = 0f;
    private List<GameObject> dots = new List<GameObject>();
    private bool isDragging = false;

    private Vector3 savedPosition;

    private float groundCheckDisabledTimer = 0f;
    private float GroundCheckDisableDuration = 0.1f;
    [SerializeField] private float dragSensitivity = 1f;

    [SerializeField] private float deathForce = 5f; // 죽음 시 적용되는 힘
    public bool isDead =false; // 죽음 상태 여부

    [Header("VFX")]
    [SerializeField] private ParticleSystem vfx_jump;
    [SerializeField] private ParticleSystem vfx_land;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        playerCollider = GetComponent<BoxCollider2D>();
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
        if (groundCheckDisabledTimer > 0f)
            groundCheckDisabledTimer -= Time.deltaTime;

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
                    endPoint = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                    Vector2 dragVector = startPoint - endPoint;
                    Vector2 direction = dragVector.normalized;

                    float angleDeg = Vector2.Angle(Vector2.up, direction);
                    float cross = Vector3.Cross(Vector2.up, direction).z;
                    if (cross < 0) angleDeg = -angleDeg;

                    // flipX
                    sr.flipX = dragVector.x > 0;

                    bool isValidAngle = (angleDeg >= -maxJumpAngle && angleDeg <= maxJumpAngle);

                    force = CalcJumpForce(); // 항상 계산

                    if (isValidAngle)
                    {
                        ShowTrajectory(force);
                        float dragDistance = dragVector.magnitude * dragSensitivity;
                        pressAmount = Mathf.Clamp01(dragDistance / maxPower);
                        anim.SetFloat("pressAmount", pressAmount);
                    }
                    else
                    {
                        HideDots();
                        anim.SetFloat("pressAmount", 0f);
                    }
                }
                else if (Input.GetMouseButtonUp(0))
                {
                    endPoint = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                    Vector2 dragVector = startPoint - endPoint;
                    Vector2 direction = dragVector.normalized;

                    float angleDeg = Vector2.Angle(Vector2.up, direction);
                    float cross = Vector3.Cross(Vector2.up, direction).z;
                    if (cross < 0) angleDeg = -angleDeg;

                    bool isValidAngle = (angleDeg >= -maxJumpAngle && angleDeg <= maxJumpAngle);

                    if (isValidAngle)
                    {
                        force = CalcJumpForce();
                        rb.linearVelocity = Vector2.zero;
                        rb.AddForce(force, ForceMode2D.Impulse);
                        rb.sharedMaterial = bounce;
                        groundCheckDisabledTimer = GroundCheckDisableDuration;
                        state = State.Jumping;
                        vfx_jump.transform.position = transform.position + Vector3.up * 0.3f; // VFX 위치 조정
                        vfx_jump.Play(); // 점프 VFX 재생
                    }
                    else
                    {
                        // 아래 방향 → 점프 취소
                        anim.SetFloat("pressAmount", 0f);
                        state = State.Idle;
                    }

                    HideDots();
                    isDragging = false;
                }
                else
                {
                    // 입력 끊김 등 → 취소
                    HideDots();
                    anim.SetFloat("pressAmount", 0f);
                    isDragging = false;
                    state = State.Idle;
                }
                break;

            case State.Jumping:
                // Jumping 상태: 착지 판정
                if (IsGrounded()) // 땅에 착지했는지 확인
                {
                    // Debug.Log("착지!");
                    rb.sharedMaterial = nonBounce; // 착지 시 튕기지 않는 재질 적용
                    HandleLanding(); // 착지 처리 함수 호출 (점수, 카메라 등)
                }
                break;

            case State.Dead:
                // Dead 상태: 죽음 처리 (예: 게임 오버, 리스폰 등)
                // 현재는 특별한 처리가 없지만, 필요시 추가할 수 있습니다.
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
        else if (rb.linearVelocity.x > 0)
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

        dragMagnitude *= dragSensitivity;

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
        if (groundCheckDisabledTimer > 0f) return false;

        Vector2 origin = (Vector2)transform.position + boxOffset;
        float castDistance = boxCastMaxDistance;

        RaycastHit2D hit = Physics2D.BoxCast(origin, boxCastSize, 0f, Vector2.down, boxCastMaxDistance, groundLayer);

        // 노멀.y로 착지 각도 확인
        return hit.collider != null && hit.normal.y > 0.7f;
    }


    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        Vector2 origin = (Vector2)transform.position + boxOffset;
        Gizmos.DrawWireCube(origin, boxCastSize);
    }

    /* 착지 시 호출되는 함수 */
    private void HandleLanding()
    {
        rb.linearVelocity = Vector2.zero; // 착지 시 속도 초기화
        float frogY = transform.position.y;
        float savedY = savedPosition.y;

        if (!vfx_land.isPlaying)
        {
            vfx_land.Play();
        }


        if (rb.linearVelocityY <= 0f && frogY > savedY + 1f)
        {
            GameManager.I.AddScore();    // 한 칸 성공 
            UpdateSavedPosition(transform.position);
            Camera.main.GetComponent<CameraFollower>().MoveCameraToY(frogY);
        }
        
    }

    private void EndLandingAnimation()
    {
        // 착지 애니메이션이 끝났을 때 호출되는 함수
        // 현재는 특별한 처리가 없지만, 필요시 추가할 수 있습니다.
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

    public void DeathTrigger()
    {
        if (state == State.Dead) return; // 이미 죽은 상태면 무시
        state = State.Dead;

        StartCoroutine(DeathFrog()); // 죽음 코루틴 시작

    }

    private IEnumerator DeathFrog()
    {
        rb.sharedMaterial = nonBounce; // 죽음 시 튕기지 않는 재질 적용
        rb.AddForceY(deathForce, ForceMode2D.Impulse); // 죽음 시 약간의 힘을 주어 아래로 떨어지게 함
        anim.SetTrigger("deathTrigger"); // 죽음 애니메이션 트리거

        yield return new WaitForSeconds(1f); // 애니메이션 재생 시간 대기

        GameManager.I.TriggerGameOver(); // 게임 오버 트리거

    }
}
