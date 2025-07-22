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

    [Header("캐릭터 옵션 데이터")]
    public List<Sprite> CharacterSprites = new List<Sprite>();
    public List<string> CharacterNames   = new List<string>();
    public List<int>    CharacterCosts   = new List<int>();

    [Header("플랫폼 옵션 데이터")]
    public List<Sprite> PlatformSprites = new List<Sprite>();
    public List<string> PlatformNames   = new List<string>();
    public List<int>    PlatformCosts   = new List<int>();
    public class MarketOption
    {
        public Button          ItemButton;
        public Image           ItemSprite;
        public TextMeshProUGUI ItemName;
        public TextMeshProUGUI ItemCost;
        public GameObject      Selected;
        public GameObject      Purchased;
    }

    [Header("캐릭터 옵션 리스트")]
    private List<MarketOption> _charactorOptions = new List<MarketOption>();

    [Header("플랫폼 옵션 리스트")]
    private List<MarketOption> _platformOptions = new List<MarketOption>();

    [Header("현재 포인트")]
    private TextMeshProUGUI _currentPoint;

    [Header("상점 탭")]
    private GameObject _charactorTap;
    private GameObject _platformTap;
    private Button     _charactorButton;
    private Button     _platformButton;
    #endregion




    #region MONOBEHAVIOUR
    private void Awake()
    {
        // 나가기 버튼 연결
        {
            transform.GetChild(3).GetComponent<Button>().onClick.AddListener(OnReturnButtonClick);
        }
        // 상점 탭 버튼 연결
        {
            _charactorButton = transform.GetChild(5).GetComponent<Button>();
            _charactorButton.onClick.AddListener(()=> OnMarketButtonClick(0));

            _platformButton  = transform.GetChild(6).GetComponent<Button>();
            _platformButton.onClick.AddListener(()=> OnMarketButtonClick(1));
        }
        // 상점 탭 연결
        {
            _charactorTap = transform.GetChild(1).gameObject;
            _platformTap  = transform.GetChild(2).gameObject;
        }
        // 현재 포인트 텍스트 연결
        {
            _currentPoint = transform.GetChild(4).GetChild(1).GetComponent<TextMeshProUGUI>();
        }
        // 캐릭터 데이터 연결
        for(int i = 0; i < 4; ++i)
        {
            MarketOption option = new MarketOption();
            {
                Transform item = transform.GetChild(1).GetChild(0).GetChild(0).GetChild(0).GetChild(i).transform;

                option.ItemSprite        = item.GetChild(0).GetChild(0).GetComponent<Image>();
                option.ItemSprite.sprite = CharacterSprites[i];

                option.ItemName      = item.GetChild(1).GetComponent<TextMeshProUGUI>();
                option.ItemName.text = CharacterNames[i];

                option.ItemCost      = item.GetChild(2).GetComponent<TextMeshProUGUI>();
                option.ItemCost.text = CharacterCosts[i].ToString();

                option.ItemButton = item.GetComponent<Button>();
                int buttonIndex = i;
                option.ItemButton.onClick.AddListener(() => OnCharactorButtonClick(buttonIndex));

                option.Selected  = item.GetChild(4).gameObject;
                option.Purchased = item.GetChild(5).gameObject;
            }
            _charactorOptions.Add(option);
        }
        // 플랫폼 데이터 연결
        for (int i = 0; i < 3; ++i)
        {
            MarketOption option = new MarketOption();
            {
                Transform item = transform.GetChild(2).GetChild(0).GetChild(0).GetChild(0).GetChild(i).transform;

                option.ItemSprite = item.GetChild(0).GetChild(0).GetComponent<Image>();
                option.ItemSprite.sprite = PlatformSprites[i];

                option.ItemName = item.GetChild(1).GetComponent<TextMeshProUGUI>();
                option.ItemName.text = PlatformNames[i];

                option.ItemCost = item.GetChild(2).GetComponent<TextMeshProUGUI>();
                option.ItemCost.text = PlatformCosts[i].ToString();

                option.ItemButton = item.GetComponent<Button>();
                int buttonIndex = i;
                option.ItemButton.onClick.AddListener(() => OnPlatformButtonClick(buttonIndex));

                option.Selected = item.GetChild(4).gameObject;
                option.Purchased = item.GetChild(5).gameObject;
            }
            _platformOptions.Add(option);
        }
    }

    private void Start()
    {
        UpdateMarketItem();

        _charactorTap.SetActive(true);
        _platformTap.SetActive(false);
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

    private void OnCharactorButtonClick(int idx)
    {
        KeyValuePair<string, int> kvp = new KeyValuePair<string, int>(_charactorOptions[idx].ItemName.text, int.Parse(_charactorOptions[idx].ItemCost.text));

        AudioManager.PlaySfx(AudioBase.SFX.UI.Click1);

        _manager.OnCharactorButtonClick(kvp);

        UpdateMarketItem();
    }

    private void OnPlatformButtonClick(int idx)
    {
        KeyValuePair<string, int> kvp = new KeyValuePair<string, int>(_platformOptions[idx].ItemName.text, int.Parse(_platformOptions[idx].ItemCost.text));

        AudioManager.PlaySfx(AudioBase.SFX.UI.Click1);

        _manager.OnPlatformButtonClick(kvp);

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

        // 캐릭터
        {
            // 가격이 더 비싸면 버튼은 비활성화
            // 골드가 더 많다면 버튼은 활성화
            for (int i = 1; i <= 3; ++i)
            {
                if (int.Parse(_charactorOptions[i].ItemCost.text) > GameManager.I.Gold)
                {
                    _charactorOptions[i].ItemButton.interactable = false;
                }
            }

            // 이미 구매한 이력이 있다면 버튼은 활성화 + 구매완료 UI 표시해주기
            for (int i = 0; i < 4; ++i)
            {
                if (GameManager.I.IsPurchased[i] == true)
                {
                    _charactorOptions[i].ItemButton.interactable = true;
                    _charactorOptions[i].Purchased.gameObject.SetActive(true);
                }
            }

            // 현재 사용중인 캐릭터의 버튼은 비활성화 + 선택됨 UI 표시해주기
            {
                _charactorOptions[GameManager.I.CurrentCharacterIndex].ItemButton.interactable = false;
                _charactorOptions[GameManager.I.CurrentCharacterIndex].Selected.SetActive(true);
                _charactorOptions[GameManager.I.CurrentCharacterIndex].Purchased.SetActive(false);
            }
            {
                // _platformOptions[GameManager.I.CurrentPlatformIndex].ItemButton.interactable = false;
                // _platformOptions[GameManager.I.CurrentPlatformIndex].Selected.SetAcive(true);
                // _platformOptions[GameManager.I.CurrentPlatformIndex].Purchased.SetActive(false);
            }
        }
        // 플랫폼
        {
            // 가격이 더 비싸면 버튼은 비활성화
            // 골드가 더 많다면 버튼은 활성화
            for (int i = 1; i <= 2; ++i)
            {
                if (int.Parse(_platformOptions[i].ItemCost.text) > GameManager.I.Gold)
                {
                    _platformOptions[i].ItemButton.interactable = true;
                }
            }

            // 이미 구매한 이력이 있다면 버튼은 활성화 + 구매완료 UI 표시해주기
            for (int i = 0; i < 3; ++i)
            {
                // if(GameManager.I.IsPlatformPurchased[i] == true)
                // {
                //      _platformOptions[i].ItemButton.interactable = true;
                //      _platformOptions[i].Purchased.gameObject.SetActive(true);
                // }
            }

            // 현재 사용중인 캐릭터의 버튼은 비활성화 + 선택됨 UI 표시해주기
            {
                // _platformOptions[GameManager.I.CurrentPlatformIndex].ItemButton.interactable = false;
                // _platformOptions[GameManager.I.CurrentPlatformIndex].Selected.SetAcive(true);
                // _platformOptions[GameManager.I.CurrentPlatformIndex].Purchased.SetActive(false);
            }
        }
        
    }

    private void OnMarketButtonClick(int idx)
    {
        switch(idx)
        {
            // 캐릭터 버튼
            case 0:

                // 캐릭터 버튼이 눌리면 자신은 비활성화
                // 플랫폼 버튼이 활성화
                _charactorButton.interactable = false;
                _platformButton.interactable  = true;

                // 캐릭터 상점이 활성화 되고
                // 플랫폼 상점이 비활성화 돼야 함
                _charactorTap.SetActive(true);
                _platformTap.SetActive(false);

                break;
            
            // 플랫폼 버튼
            case 1:

                // 플랫폼 버튼이 눌러지면 자신은 비활성화
                // 캐릭터 버튼이 활성화
                _charactorButton.interactable = true;
                _platformButton.interactable  = false;

                // 플랫폼 상점이 활성화 되고
                // 캐릭터 상점이 비활성화 돼야 함
                _charactorTap.SetActive(false);
                _platformTap.SetActive(true);

                break;
        }

        UpdateMarketItem();
    }   
    #endregion
}
