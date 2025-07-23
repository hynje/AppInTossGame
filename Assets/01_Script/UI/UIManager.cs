using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SocialPlatforms.Impl;
using UnityEngine.UI;

public class UIManager : MonoBehaviour
{
    #region VARIABLES
    [Header("UI ���")]
    private UI_Title        _title;
    private UI_Tutorial     _tutorial;
    private UI_InGame       _inGame;
    private UI_GameOver     _gameOver;
    private UI_SettingPanel _settingPanel;
    private UI_Market       _market;

    [Header("��ư")]
    private Button _settingButton;
    private Button _marketButton;
    #endregion

    private RectTransform rectTransform;

    private EventTrigger trigger;

    public GameObject _water;

    private bool _isPlayingGame = false;

    private Animator _animator;

    #region MONOBEHAVIOUR
    private void Awake()
    {
        _animator = transform.GetComponent<Animator>();
        _animator.updateMode = AnimatorUpdateMode.UnscaledTime;     

        _title = transform.GetChild(0).GetComponent<UI_Title>();
        _title.SetManager(this);

        _tutorial = transform.GetChild(1).GetComponent<UI_Tutorial>();
        _tutorial.SetManager(this);

        _inGame = transform.GetChild(2).GetComponent<UI_InGame>();

        _gameOver = transform.GetChild(3).GetComponent<UI_GameOver>();
        _gameOver.SetManager(this);

        _settingPanel = transform.GetChild(4).GetComponent<UI_SettingPanel>();
        _settingPanel.SetManager(this);

        _market = transform.GetChild(5).GetComponent<UI_Market>();
        _market.SetManager(this);

        _settingButton = transform.GetChild(6).GetComponent<Button>();
        _settingButton.onClick.AddListener(OnSettingButtonClick);

        _marketButton = transform.GetChild(7).GetComponent<Button>();
        _marketButton.onClick.AddListener(OnMarketButtonClick);

        rectTransform = _settingButton.GetComponent<RectTransform>();
    }

    private void Start()
    {
        // ���ӸŴ��� ����
        GameManager.I.OnScoreChanged     += SetScore;
        GameManager.I.OnHighScoreChanged += SetHighScore;
        GameManager.I.OnGameOver         += GameOver;
    }



    private void Update()
    {
        //if (Input.GetMouseButton(0))
        //{
        //    Vector2 localMousePosition;
        //    RectTransformUtility.ScreenPointToLocalPointInRectangle(
        //        rectTransform,
        //        Input.mousePosition,
        //        null,
        //        out localMousePosition
        //    );

        //    if (rectTransform.rect.Contains(localMousePosition))
        //    {
        //        GameManager.I.SettingPanelState(true);
        //    }
        //}
    }
    #endregion





    #region FUNCTIONS
    public void OnSettingButtonClick()
    {
        AudioManager.PlaySfx(AudioBase.SFX.UI.Click1);

        GameManager.I.SettingPanelState(true);

        _settingPanel.gameObject.SetActive(!_settingPanel.gameObject.activeSelf);

        ButtonActivation(false);
    }

    public void OnMarketButtonClick()
    {
        AudioManager.PlaySfx(AudioBase.SFX.UI.Click1);

        _market.gameObject.SetActive(!_market.gameObject.activeSelf);
     
        ButtonActivation(false);
    }

    public void OnCharactorButtonClick(KeyValuePair<string, int> kvp)
    {
        GameManager.I.OnItemButtonClick(kvp);
    }

    public void OnPlatformButtonClick(KeyValuePair<string, int> kvp)
    {
        GameManager.I.OnPlatformItemButtonClick(kvp);
    }

    public void OpenTutorial()
    {
        _marketButton.gameObject.SetActive(false);

        _title.gameObject.SetActive(false);

        // ── 인게임 바로 ON ───────────────────────────────
        _inGame.gameObject.SetActive(true);
        _inGame.gameObject.SetActive(false);

        _gameOver.gameObject.SetActive(false);
        GameManager.I.Restart();
        _isPlayingGame = true;

        // ── 튜토리얼 오버레이 ────────────────────────────
        _tutorial.gameObject.SetActive(true);

        _water.gameObject.SetActive(false);
    }
    
    public void CloseTutorial()
    {
        _tutorial.gameObject.SetActive(false);
        _inGame.gameObject.SetActive(true);
        _water.gameObject.SetActive(true);
    }

    public void GameStart()
    {
        _isPlayingGame = true;

        _tutorial.gameObject.SetActive(false);
        _inGame.gameObject.SetActive(true);
        _gameOver.gameObject.SetActive(false);
        _marketButton.gameObject.SetActive(false);

        GameManager.I.Restart();
    }

    // GameManager�� �����
    public void GameOver()
    {
        _isPlayingGame = false;

        _inGame.gameObject.SetActive(false);

        _gameOver.gameObject.SetActive(true);
        _gameOver.SetScore(GameManager.I.CurrentScore);
        _gameOver.SetHighScore(GameManager.I.HighScore);

        if(GameManager.I.CurrentScore != 0)
        {
            _animator.SetTrigger("GameOver");
        }

        _marketButton.gameObject.SetActive(true);
    }   

    // GameManager�� �����
    public void SetScore(int score)
    {
        _inGame.SetScore(score);
    }

    // GameManager�� �����
    public void SetHighScore(int score)
    {
        _inGame.SetHighScore(score);
    }

    public void ButtonActivation(bool value)
    {
        _settingButton.gameObject.SetActive(value);

        if(_isPlayingGame == false)
        {
            _marketButton.gameObject.SetActive(value);
        }
    }
    public void PlayGoldSFX_1()
    {
        AudioManager.PlaySfx(AudioBase.SFX.UI.Coin);
    }
    public void PlayGoldSFX_2()
    {
        AudioManager.PlaySfx(AudioBase.SFX.UI.Coins);
    }
    #endregion
}
