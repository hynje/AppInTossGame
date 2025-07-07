using UnityEngine;
using UnityEngine.UI;

public class UI_ExitPanel : MonoBehaviour
{
    #region VARIABLES
    [Header("¹öÆ°")]
    private Button _exitButton;
    private Button _returnButton;
    #endregion





    #region MONOBEHAVIOUR
    private void Awake()
    {
        _exitButton   = transform.GetChild(0).GetChild(1).GetComponent<Button>();
        _exitButton.onClick.AddListener(OnExitButtonClick);

        _returnButton = transform.GetChild(0).GetChild(2).GetComponent<Button>();
        _returnButton.onClick.AddListener(OnReturnButtonClick);
    }
    #endregion





    #region FUNCTIONS
    public void OnExitButtonClick()
    {
        AudioManager.PlaySfx(AudioBase.SFX.UI.Click1);
    }

    public void OnReturnButtonClick()
    {
        AudioManager.PlaySfx(AudioBase.SFX.UI.Click1);

        gameObject.SetActive(false);
    }
    #endregion
}
