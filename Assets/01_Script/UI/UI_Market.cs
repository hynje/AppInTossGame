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

    [Header("아이템 옵션")]
    public List<Sprite> ItemSprites = new List<Sprite>();
    public List<string> ItemNames   = new List<string>();
    public List<int>    ItemCosts   = new List<int>();
    public class MarketOption
    {
        public Button          ItemButton;
        public Image           ItemSprite;
        public TextMeshProUGUI ItemName;
        public TextMeshProUGUI ItemCost;
        public GameObject      Selected;
        public GameObject      Purchased;
    }

    [Header("옵션 리스트")]
    private List<MarketOption> _marketOptions = new List<MarketOption>();

    [Header("현재 포인트")]
    private TextMeshProUGUI _currentPoint;
    #endregion




    #region MONOBEHAVIOUR
    private void Awake()
    {
        // 나가기 버튼 연결
        {
            transform.GetChild(2).GetComponent<Button>().onClick.AddListener(OnReturnButtonClick);
        }
        // 현재 포인트 텍스트 연결
        {
            _currentPoint = transform.GetChild(3).GetChild(1).GetComponent<TextMeshProUGUI>();
        }
        // 데이터 연결
        for(int i = 0; i < 3; ++i)
        {
            MarketOption option = new MarketOption();
            {
                Transform item = transform.GetChild(1).GetChild(i).transform;

                option.ItemSprite        = item.GetChild(0).GetChild(0).GetComponent<Image>();
                option.ItemSprite.sprite = ItemSprites[i];

                option.ItemName      = item.GetChild(1).GetComponent<TextMeshProUGUI>();
                option.ItemName.text = ItemNames[i];

                option.ItemCost      = item.GetChild(2).GetComponent<TextMeshProUGUI>();
                option.ItemCost.text = ItemCosts[i].ToString();

                option.ItemButton = item.GetComponent<Button>();
                int buttonIndex = i;
                option.ItemButton.onClick.AddListener(() => OnItemButtonClick(buttonIndex));

                option.Selected  = item.GetChild(4).gameObject;
                option.Purchased = item.GetChild(5).gameObject;
            }
            _marketOptions.Add(option);
        }
    }

    private void Start()
    {
        UpdateMarketItem();
    }

    private void OnEnable()
    {
        UpdateMarketItem();
    }

    private void OnDisable()
    {
        _manager.ButtonActivation(true);
    }
    #endregion





    #region FUNCTIONS
    public void SetManager(UIManager manager)
    {
        _manager = manager;
    }

    private void OnItemButtonClick(int idx)
    {
        KeyValuePair<string, int> kvp = new KeyValuePair<string, int>(_marketOptions[idx].ItemName.text, int.Parse(_marketOptions[idx].ItemCost.text));

        AudioManager.PlaySfx(AudioBase.SFX.UI.Click1);

        _manager.OnItemButtonClick(kvp);

        UpdateMarketItem();
    }

    public void OnReturnButtonClick()
    {
        AudioManager.PlaySfx(AudioBase.SFX.UI.Click1);

        gameObject.SetActive(false);
    }

    private void UpdateMarketItem()
    {
        // 현재 포인트 텍스트 연결
        {
            _currentPoint.text = GameManager.I.Gold.ToString();
        }
        
        
        // 가격이 더 비싸면 버튼은 비활성화
        // 골드가 더 많다면 버튼은 활성화
        for(int i = 1; i <= 2; ++i)
        {
            if (int.Parse(_marketOptions[i].ItemCost.text) > GameManager.I.Gold)
            {
                _marketOptions[i].ItemButton.interactable = false;
            }
            else
            {
                _marketOptions[i].ItemButton.interactable = true;
            }
        }

        // 이미 구매한 이력이 있다면 버튼은 활성화 + 구매완료 UI 표시해주기
        for(int i = 0; i < 3; ++i)
        {
            if (GameManager.I.IsPurchased[i] == true)
            {
                _marketOptions[i].ItemButton.interactable = true;
                _marketOptions[i].Purchased.gameObject.SetActive(true);
            }
        }

        // 현재 사용중인 캐릭터의 버튼은 비활성화 + 선택됨 UI 표시해주기
        _marketOptions[GameManager.I.CurrentCharacterIndex].ItemButton.interactable = false;
        _marketOptions[GameManager.I.CurrentCharacterIndex].Selected.SetActive(true);
        _marketOptions[GameManager.I.CurrentCharacterIndex].Purchased.SetActive(false);
    }
    #endregion
}
