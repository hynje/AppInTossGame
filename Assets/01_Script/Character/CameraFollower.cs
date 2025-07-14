using UnityEngine;
using DG.Tweening;
using System;

public class CameraFollower : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float moveDuration = 0.5f;
    [SerializeField] private float offsetY;
    [SerializeField] private Vector3 startPosition = new Vector3(0, 0, -10);

    private Tween cameraTween;
    private float currentTargetY;
    private const float TargetOrigin = -5f;

    public event Action<float, float> moveCamera;

    void Start()
    {
        ResetCamera();
    }

    public void ResetCamera()
    {
        transform.position = startPosition;
        currentTargetY = TargetOrigin;
    }

    public void MoveCameraToY(float newY)
    {

        if (newY > currentTargetY)
        {
            currentTargetY = newY;

            // 트윈 중복 실행 방지
            if (cameraTween != null && cameraTween.IsActive())
                cameraTween.Kill();

            Vector3 targetPos = new Vector3(transform.position.x, newY + offsetY, transform.position.z);

            cameraTween = transform.DOMove(targetPos, moveDuration).SetEase(Ease.OutCubic);

            moveCamera?.Invoke(newY, moveDuration);
        }
    }
}
