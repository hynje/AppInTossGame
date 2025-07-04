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
        _startButton = transform.GetChild(1).GetComponent<Button>();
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
        Debug.Log("시작 버튼 클릭");

        _manager.GameStart();
    }
    #endregion
}
