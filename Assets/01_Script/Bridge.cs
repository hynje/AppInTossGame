using System.Runtime.InteropServices;
using UnityEngine;

public class Bridge : MonoBehaviour
{
    #region 유니티 -> 자바스크립트
    [DllImport("__Internal")]
    private static extern void ExecuteJavaScriptMethod(string method);

    public static void OpenLeaderBoard()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        ExecuteJavaScriptMethod("openLeaderBoard()");
#else
        Debug.Log("리더보드 오픈");
#endif
    }

    public static void SubmitScore(int score)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        ExecuteJavaScriptMethod($"submitScore({score})");
#else
        Debug.Log("점수 제출");
#endif
    }
    #endregion

    public static void Haptic(string type)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        ExecuteJavaScriptMethod($"haptic(\"{type}\")");
#else
        Debug.Log("진동");
#endif
    }



    #region 자바스크립트 -> 유니티
    // 자바스크립트 -> 유니티
    public void OnVisibilityChanged(string state)
    {
        if(state == "hidden")
        {
            AudioListener.pause = true;

            Time.timeScale = 0f;
        }
        else
        {
            AudioListener.pause = false;

            if(GameManager.I.IsSettingPanelOpen == false)
            {
                Time.timeScale = 1f;
            }
            else
            {
                Time.timeScale = 0f;
            }
        }
    }
    #endregion
}


