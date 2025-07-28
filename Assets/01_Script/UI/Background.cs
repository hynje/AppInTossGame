using DG.Tweening;
using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

public class Background : MonoBehaviour
{
    #region Setting Values
    /* <-- 함수에 필요한 요구 컴포넌트 --> */
    private Camera cam;

    /* <-- 클래스 변수 --> */
    [SerializeField] private Vector3 startPos;
    private float cameraMoveDuration;
    #endregion

    #region MonoBehaviour
    private void Awake()
    {
        cam = GameObject.Find("Main Camera").GetComponent<Camera>();
        startPos = transform.position;
        InitializeBackground();
    }

    private void OnEnable()
    {
        if (cam != null)
        {
            cam.GetComponent<CameraFollower>().moveCamera += ScrollBackground;
        }
        if (GameManager.I != null)
        {
            GameManager.I.OnRestart += InitializeBackground;
        }

        PlaceBackgroundInCameraFocus();
    }

    private void OnDisable()
    {
        if (cam != null)
        {
            cam.GetComponent<CameraFollower>().moveCamera -= ScrollBackground;
        }
        if (GameManager.I != null)
        {
            GameManager.I.OnRestart -= InitializeBackground;
        }
    }

    private void OnBecameInvisible()
    {
        if (!Application.isPlaying || !gameObject.activeInHierarchy || Time.timeScale == 0f) return;

        // 카메라 범위 아래로 배경이 사라지면 위로 올려 재사용하는 코드
        Vector3 camRange = cam.WorldToViewportPoint(transform.position);

        if (camRange.y < 0)
        {
            StartCoroutine(WaitAndReuse());
        }
    }
    #endregion

    #region Initialize Func
    /// <summary>
    /// 배경 초기화 함수
    /// </summary>
    private void InitializeBackground()
    {
        transform.position = startPos;
    }

    /// <summary>
    /// 배경 변경 시 카메라 위치에 배경을 위치시키는 함수
    /// </summary>
    private void PlaceBackgroundInCameraFocus()
    {
        //transform.position = (Vector2)(startPos + cam.transform.position);
        transform.position = new Vector3(startPos.x, cam.transform.position.y + startPos.y, startPos.z);
    }
    #endregion

    #region Reuse Background Func
    /// <summary>
    /// 이벤트 구독을 통해 캐릭터가 플랫폼을 올라가 카메라가 올라가면
    /// 배경이 스크롤하여 자연스러운 배경 이동처럼 보이게 하는 함수
    /// </summary>
    /// <param name="destination"></param>
    /// <param name="duration"></param>
    private void ScrollBackground(float destination, float duration)
    {
        Vector3 newPosition = new Vector3(transform.position.x, transform.position.y + destination * 3 / 4, transform.position.z);
        cameraMoveDuration = duration;
        transform.DOMove(newPosition, duration).SetEase(Ease.OutSine);
    }

    /// <summary>
    /// Dotween을 통한 카메라 이동 후 배경을 재사용하기 위한 코드
    /// </summary>
    /// <returns></returns>
    IEnumerator WaitAndReuse()
    {
        yield return new WaitForSeconds(cameraMoveDuration + 0.25f);

        transform.position = new Vector3(transform.position.x, transform.position.y + 30f, transform.position.z);
    }
    #endregion
}
