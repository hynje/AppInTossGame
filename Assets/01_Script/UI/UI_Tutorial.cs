using UnityEngine;
using UnityEngine.UI;

public class UI_Tutorial : MonoBehaviour
{
    #region VARIABLES
    [Header("UI 매니저")]
    private UIManager _manager;

    [Header("버튼")]
    private Button _nextButton;
    #endregion





    #region MONOBEHAVIOUR
    private void Awake()
    {
        _nextButton = transform.GetChild(4).GetComponent<Button>();
        _nextButton.onClick.AddListener(OnNextButtonClick);
    }
    #endregion





    #region FUNCTIONS
    public void SetManager(UIManager manager)
    {
        _manager = manager;
    }

    private void OnNextButtonClick()
    {
        _manager.GameStart();
    }
    #endregion
}
