using UnityEngine;
using UnityEngine.UI;

public class UI_Title : MonoBehaviour
{
    #region VARIABLES
    [Header("UI 매니저")]
    private UIManager _manager;

    [Header("버튼")]
    private Button _startButton;
    #endregion





    #region MONOBEHAVIOUR
    private void Awake()
    {
        _startButton = transform.GetChild(2).GetComponent<Button>();
        _startButton.onClick.AddListener(OnStartButtonClick);
    }
    #endregion





    #region FUNCTIONS
    public void SetManager(UIManager manager)
    {
        _manager = manager;
    }

    private void OnStartButtonClick()
    {
        Bridge.Haptic("tickMedium");

        AudioManager.PlaySfx(AudioBase.SFX.UI.Click1);

        _manager.OpenTutorial();
    }
    #endregion
}
