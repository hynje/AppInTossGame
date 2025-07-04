using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Frog_wmg : MonoBehaviour
{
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

    public Vector2 checkerPosition;
    public float checkerRadius;

    public bool isDeath = false;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        groundChecker = GetComponentInChildren<FrogGroundChecker>();

        savedPosition = transform.position;

        groundChecker.OnLanded += HandleLanding;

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
        if (Input.GetMouseButtonDown(0) && groundChecker.IsGrounded && !isDeath)
        {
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


    private Vector2 CalcForce()
    {
        float distance = (startPoint - endPoint).magnitude;
        launchPower = Mathf.Min(distance, maxPower);
        Vector2 force = (startPoint - endPoint).normalized * launchPower;
        
        return force;
    }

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

    public void FrogDeath()
    {
        isDeath = true;
        StartCoroutine(FrogDeathAnim());
    }

    private IEnumerator FrogDeathAnim()
    {
        // 사망 상태로 변경, 애니메이션 출력, 위로 보냈다 다시 떨구기.
        anim.SetBool("isDeath", isDeath);
        rb.AddForceY(10f, ForceMode2D.Impulse);

        yield return new WaitForSeconds(2f);

        GameManager.instance.TriggerGameOver();
    }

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
