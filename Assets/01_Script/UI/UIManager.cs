using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SocialPlatforms.Impl;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    #region VARIABLES
    [Header("UI 요소")]
    private UI_Title        _title;
    private UI_InGame       _inGame;
    private UI_GameOver     _gameOver;
    private UI_SettingPanel _settingPanel;
    private UI_ExitPanel    _exitPanel;

    [Header("버튼")]
    private Button _settingButton;
    private Button _exitButton;
    #endregion



    private EventTrigger trigger;

    #region MONOBEHAVIOUR
    private void Awake()
    {
        _title = transform.GetChild(0).GetComponent<UI_Title>();
        _title.SetManager(this);

        _inGame = transform.GetChild(1).GetComponent<UI_InGame>();

        _gameOver = transform.GetChild(2).GetComponent<UI_GameOver>();
        _gameOver.SetManager(this);


        _settingPanel = transform.GetChild(3).GetComponent<UI_SettingPanel>();
        _settingPanel.SetManager(this);
        _exitPanel = transform.GetChild(4).GetComponent<UI_ExitPanel>();

        _settingButton = transform.GetChild(5).GetComponent<Button>();
        _settingButton.onClick.AddListener(OnSettingButtonClick);

        _exitButton = transform.GetChild(6).GetComponent<Button>();
        _exitButton.onClick.AddListener(OnExitButtonClick);
    }

    private void Start()
    {
        // 게임매니저 연결
        GameManager.I.OnScoreChanged     += SetScore;
        GameManager.I.OnHighScoreChanged += SetHighScore;
        GameManager.I.OnGameOver         += GameOver;
    }
    #endregion





    #region FUNCTIONS
    public void OnSettingButtonClick()
    {
        AudioManager.PlaySfx(AudioBase.SFX.UI.Click1);

        _settingPanel.gameObject.SetActive(!_settingPanel.gameObject.activeSelf);
    }

    public void OnExitButtonClick()
    {
        AudioManager.PlaySfx(AudioBase.SFX.UI.Click1);

        _exitPanel.gameObject.SetActive(!_exitPanel.gameObject.activeSelf);
    }

    public void GameStart()
    {
        _title.gameObject.SetActive(false);
        _inGame.gameObject.SetActive(true);
        _gameOver.gameObject.SetActive(false);

        GameManager.I.Restart();
    }

    // GameManager에 연결됨
    public void GameOver()
    {
        _inGame.gameObject.SetActive(false);

        _gameOver.gameObject.SetActive(true);
        _gameOver.SetScore(GameManager.I.CurrentScore);
        _gameOver.SetHighScore(GameManager.I.HighScore);
    }

    // GameManager에 연결됨
    public void SetScore(int score)
    {
        _inGame.SetScore(score);
    }

    // GameManager에 연결됨
    public void SetHighScore(int score)
    {
        _inGame.SetHighScore(score);
    }
    #endregion
}
