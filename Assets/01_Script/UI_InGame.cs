using TMPro;
using UnityEngine;

public class UI_InGame : MonoBehaviour
{
    #region VARIABLES
    [Header("스코어 텍스트")]
    private TextMeshProUGUI _scoreText;
    #endregion




    #region MONOBEHAVIOUR
    private void Awake()
    {
        _scoreText = transform.GetChild(0).GetChild(0).GetComponent<TextMeshProUGUI>();
    }

    private void OnEnable()
    {
        _scoreText.text = "0";
    }
    #endregion





    #region FUNCTIONS
    public void SetScore(int score)
    {
        _scoreText.text = score.ToString();
    }
    #endregion
}
