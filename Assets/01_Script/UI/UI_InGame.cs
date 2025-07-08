using TMPro;
using UnityEngine;

public class UI_InGame : MonoBehaviour
{
    #region VARIABLES
    [Header("스코어 텍스트")]
    private TextMeshProUGUI _currentScoreText;
    private TextMeshProUGUI _highScoreText;
    #endregion




    #region MONOBEHAVIOUR
    private void Awake()
    {
        _currentScoreText = transform.GetChild(0).GetChild(0).GetChild(0).GetComponent<TextMeshProUGUI>();
        _highScoreText    = transform.GetChild(0).GetChild(1).GetChild(0).GetComponent<TextMeshProUGUI>();
    }

    private void OnEnable()
    {
        _currentScoreText.text = "0";

        _highScoreText.text = GameManager.I.HighScore.ToString("D3");
    }
    #endregion


    


    #region FUNCTIONS
    public void SetScore(int score)
    {
        _currentScoreText.text = score.ToString("D4");
    }

    public void SetHighScore(int score)
    {
        _highScoreText.text = score.ToString("D3");
    }
    #endregion
}
