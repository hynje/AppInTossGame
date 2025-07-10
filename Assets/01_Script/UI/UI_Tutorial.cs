using UnityEngine;
using UnityEngine.UI;

public class UI_Tutorial : MonoBehaviour
{
    #region VARIABLES
    [Header("UI �Ŵ���")]
    private UIManager _manager;

    [Header("��ư")]
    private Button _nextButton;

    private bool _dismissed;
    #endregion





    #region MONOBEHAVIOUR
    private void Awake()
    {
        _nextButton = transform.GetChild(4).GetComponent<Button>();
        _nextButton.onClick.AddListener(OnNextButtonClick);
    }
    
    private void Update()
    {
        if (_dismissed) return;

        // 첫 번째 입력(터치·마우스) 발생 시 튜토리얼 종료
        if (Input.GetMouseButtonDown(0) || Input.touchCount > 0)
        {
            _manager.CloseTutorial();
            _dismissed = true;
        }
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
