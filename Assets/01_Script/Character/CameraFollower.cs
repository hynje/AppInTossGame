using UnityEngine;
using System;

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

    void Start()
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
        if (Mathf.Abs(currentTargetY - newY) > 0.1f)
        {
            currentTargetY = newY;
            targetPos = new Vector3(transform.position.x, newY + offsetY, transform.position.z);
            
            moveCamera?.Invoke(newY, moveDuration);
        }
    }

    void LateUpdate()
    {
        // Lerp를 이용하여 카메라 이동 (부드럽게 이동)
        transform.position = new Vector3(
             transform.position.x,
             Mathf.Lerp(transform.position.y, targetPos.y, Time.deltaTime / moveDuration),
             transform.position.z
         );

        // 이동이 완료된 후에는 targetPos를 업데이트할 필요 없음
        if (Vector3.Distance(transform.position, targetPos) < 0.1f)
        {
            transform.position = targetPos; // 위치 보정
        }
        
    }
}
