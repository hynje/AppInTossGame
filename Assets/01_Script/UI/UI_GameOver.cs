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
    #endregion





    #region MONOBEHAVIOUR
    private void Awake()
    {
        _scoreText     = transform.GetChild(1).GetChild(1).GetComponent<TextMeshProUGUI>();
        _highScoreText = transform.GetChild(1).GetChild(3).GetComponent<TextMeshProUGUI>();

        _restartButton = transform.GetChild(1).GetChild(2).GetComponent<Button>();
        _restartButton.onClick.AddListener(OnGameRestartButton);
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
