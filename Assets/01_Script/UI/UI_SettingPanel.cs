using UnityEngine;
using UnityEngine.UI;

public class UI_SettingPanel : MonoBehaviour
{
    #region VARIABLES
    [Header("UI 매니저")]
    private UIManager _manager;

    [Header("토글 이미지")]
    private Image _soundOnImage;
    private Image _soundOffImage;

    [Header("버튼")]
    private Button _toggleButton;
    private Button _returnButton;

    [Header("토글 플래그")]
    private Image _toggleButtonImage;
    private bool  _isOn = true;
    #endregion





    #region MONOBEHAVIOUR
    private void Awake()
    {
        _soundOnImage  = transform.GetChild(1).GetChild(1).GetComponent<Image>();
        _soundOffImage = transform.GetChild(1).GetChild(2).GetComponent<Image>();

        _toggleButtonImage = transform.GetChild(1).GetChild(3).GetComponent<Image>();
        _toggleButton = transform.GetChild(1).GetChild(3).GetComponent<Button>();
        _toggleButton.onClick.AddListener(OnToggleButtonClick);

        _returnButton = transform.GetChild(1).GetChild(4).GetComponent<Button>();
        _returnButton.onClick.AddListener(OnReturnButtonClick);
    }
    #endregion





    #region FUNCTIONS
    public void SetManager(UIManager manager)
    {
        _manager = manager;
    }
    public void OnToggleButtonClick()
    {
        _isOn = !_isOn;

        _toggleButtonImage.sprite = _isOn == true ? _soundOnImage.sprite : _soundOffImage.sprite;

        // AudioManager.I.ToggleBgmMute(_isOn);
        // AudioManager.I.ToggleSfxMute(_isOn);
    }
    public void OnReturnButtonClick()
    {
        gameObject.SetActive(false);
    }
    #endregion
}
