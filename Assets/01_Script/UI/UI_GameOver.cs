using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_GameOver : MonoBehaviour
{
    #region VARIABLES
    [Header("UI 매니저")]
    private UIManager _manager;

    [Header("스코어 텍스트")]
    private TextMeshProUGUI _scoreText;
    private TextMeshProUGUI _highScoreText;

    [Header("버튼")]
    private Button _restartButton;

    [Header("이펙트 전용")]
    private GameObject _scoreForEffect;
    private TextMeshProUGUI _scoreTextForEffect;
    private TextMeshProUGUI _numOfGold;
    #endregion





    #region MONOBEHAVIOUR
    private void Awake()
    {
        _scoreText     = transform.GetChild(1).GetChild(1).GetComponent<TextMeshProUGUI>();
        _highScoreText = transform.GetChild(1).GetChild(3).GetComponent<TextMeshProUGUI>();

        _restartButton = transform.GetChild(1).GetChild(2).GetComponent<Button>();
        _restartButton.onClick.AddListener(OnGameRestartButton);


        _scoreForEffect = transform.GetChild(1).GetChild(5).gameObject;
        _scoreTextForEffect = _scoreForEffect.GetComponent<TextMeshProUGUI>();

        _numOfGold = transform.GetChild(1).GetChild(7).GetComponent<TextMeshProUGUI>();
    }
    #endregion





    #region FUNCTIONS
    public void SetManager(UIManager manager)
    {
        _manager = manager;
    }

    public void SetScore(int score)
    {
        _scoreText.text = score.ToString();
        _scoreTextForEffect.text = score.ToString();
        _numOfGold.text = score.ToString("+0;-0");
    }

    public void SetHighScore(int score)
    {
        _highScoreText.text = score.ToString();
    }

    public void OnGameRestartButton()
    {
        AudioManager.PlaySfx(AudioBase.SFX.UI.Click1);

        GameManager.I.Restart();

        _manager.GameStart();
    }
    #endregion
}
