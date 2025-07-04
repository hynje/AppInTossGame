using UnityEngine;
using UnityEngine.UI;

public class UI_ExitPanel : MonoBehaviour
{
    #region VARIABLES
    [Header("버튼")]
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
        Debug.Log("진짜 나가기 버튼 클릭");
    }

    public void OnReturnButtonClick()
    {
        Debug.Log("돌아가기 버튼 클릭");

        gameObject.SetActive(false);
    }
    #endregion
}
