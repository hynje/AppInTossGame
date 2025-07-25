using UnityEngine;
using UnityEngine.UI;

public class UI_Tutorial : MonoBehaviour
{
    #region VARIABLES
    [Header("UI �Ŵ���")]
    private UIManager _manager;

    private bool _dismissed;
    public GameObject[] deactivateObjects;
    #endregion





    #region MONOBEHAVIOUR
    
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

    public void DeactivateObjects()
    {
        _dismissed = false;
        foreach (GameObject obj in deactivateObjects)
        {
            obj.SetActive(false);
        }
    }
    #endregion
}
