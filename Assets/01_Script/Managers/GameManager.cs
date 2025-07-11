using UnityEngine;
using System;

public class GameManager : MonoBehaviour
{
    public static GameManager I { get; private set; }

    void Awake()
    {
        I = this;                             // 단일 씬이라 중복 걱정 없음
        _highScore = PlayerPrefs.GetInt(Key, 0);
        SoftReset();                          // 첫 로딩도 초기화
        AudioManager.PlayBgm(AudioBase.BGM.Main);
    }

    /* ---------- 상태 ---------- */
    public  int  CurrentScore { get; private set; }
    public  int  HighScore    => _highScore;
    public bool IsGameOver { get; private set; }
    public bool IsSettingButtonOpen { get; set; }

    public event Action<int> OnScoreChanged;
    public event Action<int> OnHighScoreChanged;
    public event Action      OnGameOver;

    public event Action OnRestart;

    private void Start()
    {
        IsGameOver = true;
    }

    /* ---------- 퍼블릭 API ---------- */
    public void AddScore(int add = 1)
    {
        if (IsGameOver) return;
        CurrentScore += add;
        OnScoreChanged?.Invoke(CurrentScore);

        if (CurrentScore > _highScore)
        {
            _highScore = CurrentScore;
            PlayerPrefs.SetInt(Key, _highScore);
            PlayerPrefs.Save();              // WebGL flush
            OnHighScoreChanged?.Invoke(_highScore);
        }
    }

    public void TriggerGameOver()
    {
        if (IsGameOver) return;
        IsGameOver = true;
        Time.timeScale = 0f;
        
        OnGameOver?.Invoke();
    }

    public void Restart() => SoftReset();

    /* ---------- 내부 ---------- */
    const string Key = "HighScore";
    int _highScore;

    void SoftReset()
    {
        FindObjectOfType<RisingWater>()?.SoftReset();
        Time.timeScale = 1f;
        CurrentScore   = 0;
        IsGameOver     = false;
        OnScoreChanged?.Invoke(0);
        OnRestart?.Invoke();

        AudioManager.PlayBgm(AudioBase.BGM.Main);


        //AudioManager.PlayBgm(AudioBase.BGM.Main);
        // 플레이어·플랫폼 초기화는 각 컴포넌트에서
        // GameManager.I.IsGameOver 체크 후 Reset 처리하도록 설계
    }
    
    public void ClearPlayerPrefs()
    {
        PlayerPrefs.DeleteKey(Key);      // 하이스코어
        PlayerPrefs.DeleteKey("MuteBgm");         // 오디오 토글
        PlayerPrefs.DeleteKey("MuteSfx");
        PlayerPrefs.Save();

        Debug.Log("<color=orange>[GameManager]</color> PlayerPrefs cleared.");
    }

}