using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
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

    [Header("로딩UI 변수")]
    private Image _loadingUI;
    private Image _frogImage;
    private Image _gauge;
    private Image _gaugeMother;

    private Vector3 _startFrog;
    private Vector3 _endFrog;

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


        // 로딩UI
        _loadingUI = transform.GetChild(9).GetComponent<Image>();
        _frogImage = _loadingUI.transform.GetChild(0).GetChild(1).GetComponent<Image>();
        _gauge = _loadingUI.transform.GetChild(0).GetChild(0).GetComponent<Image>();
        _gaugeMother = _loadingUI.transform.GetChild(0).GetComponent<Image>();

        //transform.GetChild(10).GetComponent<Button>().onClick.AddListener(() => HapticTest("tickWeak"));
        //transform.GetChild(11).GetComponent<Button>().onClick.AddListener(() => HapticTest("tap"));
        //transform.GetChild(12).GetComponent<Button>().onClick.AddListener(() => HapticTest("tickMedium"));
        //transform.GetChild(13).GetComponent<Button>().onClick.AddListener(() => HapticTest("softMedium"));
        //transform.GetChild(14).GetComponent<Button>().onClick.AddListener(() => HapticTest("basicWeak"));
        //transform.GetChild(15).GetComponent<Button>().onClick.AddListener(() => HapticTest("basicMedium"));
        //transform.GetChild(16).GetComponent<Button>().onClick.AddListener(() => HapticTest("success"));
        //transform.GetChild(17).GetComponent<Button>().onClick.AddListener(() => HapticTest("error"));
        //transform.GetChild(18).GetComponent<Button>().onClick.AddListener(() => HapticTest("wiggle"));
        //transform.GetChild(19).GetComponent<Button>().onClick.AddListener(() => HapticTest("confetti"));
    }


    public void HapticTest(string type)
    {
        Bridge.Haptic(type);
    }


    private void Start()
    {
        // ���ӸŴ��� ����
        GameManager.I.OnScoreChanged     += SetScore;
        GameManager.I.OnHighScoreChanged += SetHighScore;
        GameManager.I.OnGameOver         += GameOver;
        GameManager.I.OpenTutorialAction += OpenTutorialInGame;

        _startFrog = _frogImage.transform.localPosition;
        _endFrog = _loadingUI.transform.GetChild(0).GetChild(2).GetComponent<Image>().transform.localPosition;

        _animator.SetTrigger("Loading");

        _gauge.fillAmount = 0;

        StartCoroutine(Loading());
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
        Bridge.Haptic("tickMedium");

        AudioManager.PlaySfx(AudioBase.SFX.UI.Click1);

        GameManager.I.SettingPanelState(true);

        _settingPanel.gameObject.SetActive(!_settingPanel.gameObject.activeSelf);

        ButtonActivation(false);
    }

    public void OnMarketButtonClick()
    {
        Bridge.Haptic("tickMedium");

        AudioManager.PlaySfx(AudioBase.SFX.UI.Click1);

        _animator.Play("Idle");

        _market.gameObject.SetActive(!_market.gameObject.activeSelf);
     
        ButtonActivation(false);
    }

    public void OnCharactorButtonClick(KeyValuePair<string, int> kvp)
    {
        Bridge.Haptic("tickMedium");

        GameManager.I.OnItemButtonClick(kvp);
    }

    public void OnPlatformButtonClick(KeyValuePair<string, int> kvp)
    {
        Bridge.Haptic("tickMedium");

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

    public void OpenTutorialInGame()
    {
        _tutorial.DeactivateObjects();
        _marketButton.gameObject.SetActive(false);

        _title.gameObject.SetActive(false);

        // ── 인게임 바로 ON ───────────────────────────────
        _inGame.gameObject.SetActive(true);
        _inGame.gameObject.SetActive(false);

        _gameOver.gameObject.SetActive(false);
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
        Bridge.Haptic("basicWeak");

        AudioManager.PlaySfx(AudioBase.SFX.UI.Coin);
    }
    public void PlayGoldSFX_2()
    {
        Bridge.Haptic("wiggle");

        AudioManager.PlaySfx(AudioBase.SFX.UI.Coins);
    }


    private IEnumerator Loading()
    {
        float elapsed = 0f;

        while(elapsed < 2f)
        {
            float t = elapsed / 2f;

            //_frogImage.transform.localPosition = Vector2.Lerp(_startFrog, _endFrog, t);
            _gauge.fillAmount = t;

            elapsed += Time.deltaTime;

            yield return null;
        }

        //_frogImage.transform.localPosition = _endFrog;
        elapsed = 0f;

        while(elapsed < 0.5f)
        {
            float t = elapsed / 0.5f;

            //_frogImage.color = new Color(1, 1, 1, 1 - t);
            _gaugeMother.color     = new Color(1, 1, 1, 1 - t);
            _gauge.color     = new Color(1, 1, 1, 1 - t);

            elapsed += Time.deltaTime;

            yield return null;
        }

        //_frogImage.color = new Color(1,1,1,0);
        _gaugeMother.color = new Color(1, 1, 1, 0);
        _gauge.color = new Color(1, 1, 1, 0);
        _animator.SetTrigger("LoadingComplete");
        elapsed = 0f;

        while (elapsed < 0.3f)
        {
            elapsed += Time.deltaTime;

            yield return null;
        }

        elapsed = 0f;

        while (elapsed < 0.5f)
        {
            float t = elapsed / 0.5f;

            _loadingUI.color = new Color(0, 0, 0, 1 - t);

            elapsed += Time.deltaTime;

            yield return null;
        }

        _loadingUI.color = new Color(0, 0, 0, 0);
        _loadingUI.gameObject.SetActive(false);
    }

    public void StopGoldAnimation()
    {
        _animator.SetTrigger("StopGoldAnimation");
    }
#endregion
}
