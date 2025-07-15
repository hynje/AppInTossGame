using UnityEngine;
using System;
using System.Collections;

public class CameraFollower : MonoBehaviour
{
    [SerializeField] private Transform target; // 카메라가 따라갈 대상
    [SerializeField] private float moveDuration = 0.5f; // 카메라 이동 시간
    [SerializeField] private float offsetY; // Y 오프셋
    [SerializeField] private Vector3 startPosition = new Vector3(0, 0, -10); // 카메라 초기 위치

    private Vector3 currentVelocity; // 현재 이동 속도 (Lerp 시 사용)
    private float currentTargetY;
    private Vector3 targetPos;

    public event Action<float, float> moveCamera;
    private Coroutine moveCoroutine;
    [SerializeField] private AnimationCurve moveCurve;

    private void Start()
    {
        ResetCamera();
    }

    public void ResetCamera()
    {
        transform.position = startPosition;
        currentTargetY = startPosition.y;
        targetPos = startPosition;
    }

    public void MoveCameraToY(float newY)
    {
        if (!(Mathf.Abs(currentTargetY - newY) > 0.1f)) return;
        
        currentTargetY = newY;
        targetPos = new Vector3(transform.position.x, newY + offsetY, transform.position.z);
        
        if (moveCoroutine != null) StopCoroutine(moveCoroutine);
        moveCoroutine = StartCoroutine(MoveCameraCoroutine(targetPos));

        float oldPosY = transform.position.y;
            
        moveCamera?.Invoke(targetPos.y-oldPosY, moveDuration);
    }
    
    private IEnumerator MoveCameraCoroutine(Vector3 destination)
    {
        Vector3 startPos = transform.position;
        float elapsed = 0f;

        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / moveDuration);
            float curvedT = moveCurve.Evaluate(t);
            transform.position = Vector3.Lerp(startPos, destination, curvedT);
            yield return null;
        }

        transform.position = destination;
        moveCoroutine = null;
    }
}
