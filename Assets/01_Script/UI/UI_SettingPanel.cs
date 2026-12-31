using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UI_SettingPanel : MonoBehaviour
{
    #region VARIABLES
    [Header("매니저")]
    private UIManager _manager;

    [Header("토글 이미지")]
    public List<Sprite> Images;

    [Header("버튼")]
    private Button _toggleButton;
    private Button _returnButton;

    [Header("토글 플래그")]
    private Image _speakerIconImage;
    private Image _toggleButtonImage;
    private bool  _isOn = true;
    #endregion





    #region MONOBEHAVIOUR
    private void Awake()
    {
        _speakerIconImage = transform.GetChild(1).GetChild(0).GetComponent<Image>();

        _toggleButtonImage = transform.GetChild(1).GetChild(1).GetComponent<Image>();
        _toggleButton = transform.GetChild(1).GetChild(1).GetComponent<Button>();
        _toggleButton.onClick.AddListener(OnToggleButtonClick);

        _returnButton = transform.GetChild(1).GetChild(2).GetComponent<Button>();
        _returnButton.onClick.AddListener(OnReturnButtonClick);
    }

    private void OnEnable()
    {
        GameManager.I.SettingPanelState(true);

        Time.timeScale = 0f;
    }

    private void OnDisable()
    {
        GameManager.I.SettingPanelState(false);

        Time.timeScale = 1f;

        _manager.ButtonActivation(true);
    }
    #endregion





    #region FUNCTIONS
    public void SetManager(UIManager manager)
    {
        _manager = manager;
    }

    public void OnToggleButtonClick()
    {
        Bridge.Haptic("tickMedium");

        _isOn = !_isOn;

        AudioManager.I.ToggleBgmMute(!_isOn);
        AudioManager.I.ToggleSfxMute(!_isOn);

        AudioManager.PlaySfx(AudioBase.SFX.UI.Click1);

        _speakerIconImage.sprite  = _isOn == true ? Images[0] : Images[1];
        _toggleButtonImage.sprite = _isOn == true ? Images[2] : Images[3];
    }
    public void OnReturnButtonClick()
    {
        Bridge.Haptic("tickMedium");

        AudioManager.PlaySfx(AudioBase.SFX.UI.Click1);

        gameObject.SetActive(false);
    }
    #endregion
}
