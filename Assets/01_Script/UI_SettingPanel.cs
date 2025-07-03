using UnityEngine;
using UnityEngine.UI;

public class UI_SettingPanel : MonoBehaviour
{
    #region VARIABLES
    [Header("토글 이미지")]
    private Image _soundOnImage;
    private Image _soundOffImage;

    [Header("버튼")]
    private Button _returnButton;
    #endregion





    #region MONOBEHAVIOUR
    private void Awake()
    {
        _soundOnImage  = transform.GetChild(0).GetChild(0).GetComponent<Image>();
        _soundOffImage = transform.GetChild(0).GetChild(1).GetComponent<Image>();

        _returnButton = transform.GetChild(0).GetChild(2).GetComponent<Button>();
        _returnButton.onClick.AddListener(OnReturnButtonClick);
    }
    #endregion





    #region FUNCTIONS
    public void OnReturnButtonClick()
    {
        Debug.Log("돌아가기 버튼 클릭");

        gameObject.SetActive(false);
    }
    #endregion
}
