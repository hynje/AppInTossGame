using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_Market : MonoBehaviour
{
    #region VARIABLES
    [Header("UI 매니저")]
    private UIManager _manager;

    [Header("아이템 버튼")]
    private Button _itemButton0;
    private Button _itemButton1;
    private Button _itemButton2;

    [Header("아이템 옵션")]
    public Sprite _itemSprite0;
    public Sprite _itemSprite1;
    public Sprite _itemSprite2;
    //public Sprite _itemSprite3;
    public string _itemName0;
    public string _itemName1;
    public string _itemName2;
    //public string _itemName3;
    public int _itemCost0;
    public int _itemCost1;
    public int _itemCost2;
    //public int _itemCost3;

    [Header("현재 포인트")]
    private TextMeshProUGUI _currentPoint;

    [Header("옵션 리스트")]
    private List<KeyValuePair<string, int>> _itemOptions = new List<KeyValuePair<string, int>>();
    #endregion




    #region MONOBEHAVIOUR
    private void Awake()
    {
        // 나가기 버튼 연결
        {
            transform.GetChild(2).GetComponent<Button>().onClick.AddListener(OnReturnButtonClick);
        }
        // UI 연결
        {
            Transform item0 = transform.GetChild(1).GetChild(0).transform;

            item0.GetChild(0).GetChild(0).GetComponent<Image>().sprite = _itemSprite0;
            item0.GetChild(1).GetComponent<TextMeshProUGUI>().text     = _itemName0;
            item0.GetChild(2).GetComponent<TextMeshProUGUI>().text     = _itemCost0.ToString();

            _itemButton0 = item0.GetComponent<Button>();
            _itemButton0.onClick.AddListener(() => OnItemButtonClick(0));
        }
        {
            Transform item1 = transform.GetChild(1).GetChild(1).transform;

            item1.GetChild(0).GetChild(0).GetComponent<Image>().sprite = _itemSprite1;
            item1.GetChild(1).GetComponent<TextMeshProUGUI>().text = _itemName1;
            item1.GetChild(2).GetComponent<TextMeshProUGUI>().text = _itemCost1.ToString();

            _itemButton1 = item1.GetComponent<Button>();
            _itemButton1.onClick.AddListener(() => OnItemButtonClick(1));
        }
        {
            Transform item2 = transform.GetChild(1).GetChild(2).transform;

            item2.GetChild(0).GetChild(0).GetComponent<Image>().sprite = _itemSprite2;
            item2.GetChild(1).GetComponent<TextMeshProUGUI>().text = _itemName2;
            item2.GetChild(2).GetComponent<TextMeshProUGUI>().text = _itemCost2.ToString();
 
            _itemButton2 = item2.GetComponent<Button>();
            _itemButton2.onClick.AddListener(() => OnItemButtonClick(2));
        }
        //{
        //    Transform item3 = transform.GetChild(1).GetChild(3).transform;

        //    item3.GetChild(0).GetChild(0).GetComponent<Image>().sprite = _itemSprite3;
        //    item3.GetChild(1).GetComponent<TextMeshProUGUI>().text = _itemName3;
        //    item3.GetChild(2).GetComponent<TextMeshProUGUI>().text = _itemCost3.ToString();

        //    _itemButton2 = item3.GetComponent<Button>();
        //    _itemButton2.onClick.AddListener(() => OnItemButtonClick(3));
        //}

        // 데이터 연결
        {
            _itemOptions.Add(new KeyValuePair<string, int>(_itemName0, _itemCost0));
            _itemOptions.Add(new KeyValuePair<string, int>(_itemName1, _itemCost1));
            _itemOptions.Add(new KeyValuePair<string, int>(_itemName2, _itemCost2));
            //_itemOptions.Add(new KeyValuePair<string, int>(_itemName3, _itemCost3));
        }
    }

    private void Start()
    {
        // 현재 포인트 텍스트 연결
        {
            _currentPoint = transform.GetChild(3).GetChild(1).GetComponent<TextMeshProUGUI>();
            _currentPoint.text = GameManager.I.AccPoint.ToString();
        }
        // 버튼 활성화
        {
            if(_itemCost1 > GameManager.I.AccPoint)
            {
                _itemButton1.interactable = false;
            }
            if(_itemCost2 > GameManager.I.AccPoint)
            {
                _itemButton2.interactable = false;
            }
        }
    }
    #endregion





    #region FUNCTIONS
    public void SetManager(UIManager manager)
    {
        _manager = manager;
    }

    private void OnItemButtonClick(int idx)
    {
        _manager.OnItemButtonClick(_itemOptions[idx]);
    }

    public void OnReturnButtonClick()
    {
        AudioManager.PlaySfx(AudioBase.SFX.UI.Click1);

        gameObject.SetActive(false);
    }
    #endregion
}
