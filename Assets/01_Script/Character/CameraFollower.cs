using UnityEngine;
using DG.Tweening;

public class CameraFollower : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private float moveDuration = 0.5f;
    private float currentTargetY;
    private Tween cameraTween;
    [SerializeField] private float offsetY;

    void Start()
    {
        currentTargetY = transform.position.y;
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
        }
    }
}
