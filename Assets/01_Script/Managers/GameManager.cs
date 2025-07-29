using UnityEngine;
using System;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    public static GameManager I { get; private set; }

    void Awake()
    {
        I = this;                             // 단일 씬이라 중복 걱정 없음
        _highScore = PlayerPrefs.GetInt(KeyHighScore, 0);
        Gold = PlayerPrefs.GetInt(KeyGold, 0);
        SoftReset();                          // 첫 로딩도 초기화
        AudioManager.PlayBgm(AudioBase.BGM.Main);

        Option1 = (PlayerPrefs.GetInt(KeyOption1, 0) != 0);
        Option2 = (PlayerPrefs.GetInt(KeyOption2, 0) != 0);
        Option3 = (PlayerPrefs.GetInt(KeyOption3, 0) != 0);
        Option4 = (PlayerPrefs.GetInt(KeyOption4, 0) != 0);
        IsPurchased.Add(true);
        IsPurchased.Add(Option1);
        IsPurchased.Add(Option2);
        IsPurchased.Add(Option3);
        IsPurchased.Add(Option4);

        IsPurchasedPlatform.Add(true);
        IsPurchasedPlatform.Add(PlayerPrefs.GetInt(KeyHasPSkin[1], 0) != 0);
        PlatformOption1 = (PlayerPrefs.GetInt(KeyPlatformOption1, 0) != 0);
        IsPurchasedPlatform.Add(true);
        IsPurchasedPlatform.Add(PlatformOption1);

        Skin = PlayerPrefs.GetInt(KeySkin, 0);
        PlatformSkin = PlayerPrefs.GetInt(KeyPSkin, 0);

        CurrentCharacterIndex = PlayerPrefs.GetInt(KeyCurrentCharacterIndex, 0);
    }

    /* ---------- 상태 ---------- */
    public int CurrentScore { get; private set; }
    public int HighScore => _highScore;

    public int Gold { get; private set; }
    public int Skin { get; private set; }
    public int PlatformSkin { get; private set; }
    public bool IsGameOver { get; private set; }

    public event Action<int> OnScoreChanged;
    public event Action<int> OnHighScoreChanged;

    public event Action<int> OnGoldChanged;
    public event Action OnGameOver;

    public event Action OnRestart;

    public event Action<FrogController.SkinType> OnCharacterSkinChanged;
    public event Action<BackgroundManager.SkinType> OnBackgroundSkinChanged;
    public event Action<PlatformPooling.SkinType> OnPlatformSkinChanged;
    public event Action OpenTutorialAction;

    public bool IsSettingPanelOpen { get; private set; }

    public List<bool> IsPurchased = new List<bool>();
    public List<bool> IsPurchasedPlatform = new List<bool>();
    public bool Option1 { get; private set; }
    public bool Option2 { get; private set; }
    public bool Option3 { get; private set; }
    public bool Option4 { get; private set; }
    public bool PlatformOption1 { get; private set; }

    public int CurrentCharacterIndex { get; private set; }

    private void Start()
    {
        IsGameOver = true;

        OnCharacterSkinChanged?.Invoke((FrogController.SkinType)Skin);
        OnPlatformSkinChanged?.Invoke((PlatformPooling.SkinType)PlatformSkin);
        OnBackgroundSkinChanged?.Invoke((BackgroundManager.SkinType)PlatformSkin);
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
            PlayerPrefs.SetInt(KeyHighScore, _highScore);
            PlayerPrefs.Save();              // WebGL flush
            OnHighScoreChanged?.Invoke(_highScore);
        }
    }

    public void TriggerGameOver()
    {
        if (IsGameOver) return;
        IsGameOver = true;

        Bridge.SubmitScore(CurrentScore);

        // 골드 추가
        Gold += CurrentScore;
        PlayerPrefs.SetInt(KeyGold, Gold);
        PlayerPrefs.Save();
        OnGoldChanged?.Invoke(Gold);
        //

        Time.timeScale = 0f;

        OnGameOver?.Invoke();

    }

    public void Test1234()
    {
        AudioListener.pause = !AudioListener.pause;
    }

    public void Restart() => SoftReset();

    /* ---------- 내부 ---------- */
    const string KeyHighScore = "HighScore";
    const string KeyGold = "Gold";
    const string KeySkin = "Skin";
    const string KeyPSkin = "PlatformSkin";
    readonly string[] KeyHasPSkin = { "PurchasedPlatformSkin0", "PurchasedPlatformSkin1" };

    int _highScore;

    const string KeyOption1 = "Option1";
    const string KeyOption2 = "Option2";
    const string KeyOption3 = "Option3";
    const string KeyOption4 = "Option4";
    const string KeyCurrentCharacterIndex = "CurrentCharacterIndex";
    const string KeyPlatformOption1 = "PlatformOption1";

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
        PlayerPrefs.DeleteKey(KeySkin);
        PlayerPrefs.DeleteKey(KeyOption1);
        PlayerPrefs.DeleteKey(KeyOption2);
        PlayerPrefs.DeleteKey(KeyOption3);
        PlayerPrefs.DeleteKey(KeyOption4);
        PlayerPrefs.DeleteKey(KeyCurrentCharacterIndex);
        PlayerPrefs.DeleteKey(KeyPSkin);
        for (int i = 0; i < KeyHasPSkin.Length; i++)
        {
            PlayerPrefs.DeleteKey(KeyHasPSkin[i]);
        }


        PlayerPrefs.DeleteKey(KeyHighScore);      // 하이스코어
        PlayerPrefs.DeleteKey(KeyGold);
        PlayerPrefs.DeleteKey("MuteBgm");         // 오디오 토글
        PlayerPrefs.DeleteKey("MuteSfx");
        PlayerPrefs.Save();

        Debug.Log("<color=orange>[GameManager]</color> PlayerPrefs cleared.");
    }






    // 상점 UI에서 클릭된 아이템 이름과 가격이 값으로 들어옴
    // 아이템 이름과 가격은 UI_Market 스크립트에서 설정해주고 있음
    // __SCENE_ROOT -> __UI -> UI -> MarketUI
    public void OnItemButtonClick(KeyValuePair<string, int> kvp)
    {
        // kvp.key   = 선택된 아이템 이름(string)
        // kvp.value = 선택된 아이템 가격(value)

        Skin = kvp.Value;
        PlayerPrefs.SetInt(KeySkin, Skin);

        if (kvp.Value == 50)
        {
            PlayerPrefs.SetInt(KeyOption1, 1);

            CurrentCharacterIndex = 1;
            PlayerPrefs.SetInt(KeyCurrentCharacterIndex, 1);

            if (IsPurchased[1] == false)
            {
                Gold -= kvp.Value;
                IsPurchased[1] = true;
            }
        }
        else if(kvp.Value == 100)
        {
            PlayerPrefs.SetInt(KeyOption2, 1);

            CurrentCharacterIndex = 2;
            PlayerPrefs.SetInt(KeyCurrentCharacterIndex, 2);

            if (IsPurchased[2] == false)
            {
                Gold -= kvp.Value;
                IsPurchased[2] = true;
            }
        }
        else if(kvp.Value == 200)
        {
            PlayerPrefs.SetInt(KeyOption3, 1);

            CurrentCharacterIndex = 3;
            PlayerPrefs.SetInt(KeyCurrentCharacterIndex, 3);

            if (IsPurchased[3] == false)
            {
                Gold -= kvp.Value;
                IsPurchased[3] = true;
            }
        }
        else if (kvp.Value == 300)
        {
            PlayerPrefs.SetInt(KeyOption4, 1);

            CurrentCharacterIndex = 4;
            PlayerPrefs.SetInt(KeyCurrentCharacterIndex, 4);

            if (IsPurchased[4] == false)
            {
                Gold -= kvp.Value;
                IsPurchased[4] = true;
            }
        }
        else
        {
            // 기본 캐릭터를 선택
            CurrentCharacterIndex = 0;
            PlayerPrefs.SetInt(KeyCurrentCharacterIndex, 0);
        }

        PlayerPrefs.Save();

        OnCharacterSkinChanged?.Invoke((FrogController.SkinType)kvp.Value); // !! 가격이 바뀌면 FrogController의 enum 수정해야 합니다. !! //
    }

    public void OnPlatformItemButtonClick(KeyValuePair<string, int> kvp)
    {
        switch(kvp.Key)
        {
            case "우물 플랫폼":
                PlatformSkin = 0;
                break;
            case "구름 플랫폼":
                PlayerPrefs.SetInt(KeyPlatformOption1, 1);
                        PlatformSkin = 1;
                break;
            default:
                PlatformSkin = 0;
                break;
        }

        if (!IsPurchasedPlatform[PlatformSkin])
        {
            Gold -= kvp.Value;
            IsPurchasedPlatform[PlatformSkin] = true;
            PlayerPrefs.SetInt(KeyHasPSkin[PlatformSkin], 1);
        }

        PlayerPrefs.SetInt(KeyPSkin, PlatformSkin);
        
        PlayerPrefs.Save();

        OnBackgroundSkinChanged?.Invoke((BackgroundManager.SkinType)PlatformSkin);
        OnPlatformSkinChanged?.Invoke((PlatformPooling.SkinType)PlatformSkin);
    }

    public void SettingPanelState(bool value)
    {
        IsSettingPanelOpen = value;
    }

    public void JumpFaliCallback()
    {
        OpenTutorialAction?.Invoke();
    }

    public void StopGameAtBackground()
    {
        Time.timeScale = 0f;
        AudioManager.StopBgm();
    }

    public void ContinueGame()
    {
        Time.timeScale = 1f;
        AudioManager.PlayBgm(AudioBase.BGM.Main);
    }


    public void AddScor123e()
    {
        Gold += 100;
        PlayerPrefs.SetInt(KeyGold, Gold);
    }
}