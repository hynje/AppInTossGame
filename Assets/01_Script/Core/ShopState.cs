using System.Collections.Generic;

public sealed class ShopState
{
    private readonly ISaveStore store;
    public ShopState(ISaveStore store)
    {
        this.store = store;                 // 받은 저장소를 보관
        Gold = store.GetInt("Gold", 0);     // "Gold" 칸을 읽고, 없으면 0
        CurrentCharacterId = store.GetInt("CurrentCharacterIndex", 0);
        CurrentPlatformId = store.GetInt("PlatformSkin", 0);
    }

    public int  Gold               { get; private set; }
    public int  CurrentCharacterId { get; private set; }
    public int  CurrentPlatformId  { get; private set; }
    
    public bool IsCharacterOwned(int id)
    {
        if (id == 0) return true;
        return store.GetInt("Option" + id, 0) == 1;
    }

    public bool IsPlatformOwned(int id)
    {
        if (id == 0) return true;
        return store.GetInt("PlatformOption" + id, 0) == 1 || store.GetInt("PurchasedPlatformSkin" + id, 0) == 1;
    }

    public bool TrySelectCharacter(int id, int price)
    {
        if (id < 0) throw new System.ArgumentOutOfRangeException(nameof(id));
        if(price < 0) throw new System.ArgumentOutOfRangeException(nameof(price));
        // price도 똑같이 검사

        if (!IsCharacterOwned(id))
        {
            // 골드가 부족하면 return false
            if (Gold < price) return false;
            // 골드 빼기, "Gold" 칸에 적기, "Option" + id 칸에 1 적기
            Gold -= price;
            store.SetInt("Gold", Gold);
            store.SetInt("Option" + id , 1);
        }

        // CurrentCharacterId 바꾸기, "CurrentCharacterIndex" 칸에 적기
        CurrentCharacterId = id;
        store.SetInt("CurrentCharacterIndex", CurrentCharacterId);
        // Save 한 번, return true
        store.Save();
        return true;
    }

    public bool TrySelectPlatform(int id, int price)
    {
        if (id < 0) throw new System.ArgumentOutOfRangeException(nameof(id));
        if (price < 0) throw new System.ArgumentOutOfRangeException(nameof(price));

        if (!IsPlatformOwned(id))
        {
            if (Gold < price) return false;
            Gold -= price;
            store.SetInt("Gold", Gold);
            store.SetInt("PlatformOption" + id, 1);
            store.SetInt("PurchasedPlatformSkin" + id, 1);
        }
        
        CurrentPlatformId = id;
        store.SetInt("PlatformSkin", CurrentPlatformId);
        store.Save();
        return true;
    }

    public void AddGold(int amount)
    {
        Gold += amount;
        store.SetInt("Gold", Gold);
        store.Save();
    }

    public void ClearAll(IEnumerable<int> characterIds)
    {
        // 1. foreach로 characterIds를 돌며 "Option" + id 지우기
        foreach (var i in characterIds)
        {
            store.DeleteKey("Option" + i);
        }
        // 2. 나머지 칸 지우기: Gold, CurrentCharacterIndex, PlatformSkin,
        //    PurchasedPlatformSkin0, PurchasedPlatformSkin1, PlatformOption1, Skin
        store.DeleteKey("Gold");
        store.DeleteKey("CurrentCharacterIndex");
        store.DeleteKey("PlatformSkin");
        store.DeleteKey("PurchasedPlatformSkin0");
        store.DeleteKey("PurchasedPlatformSkin1");
        store.DeleteKey("PlatformOption1");
        store.DeleteKey("Skin");
        // 3. Save()
        store.Save();
        // 4. Gold, CurrentCharacterId, CurrentPlatformId를 0으로
        Gold = 0;
        CurrentCharacterId = 0;
        CurrentPlatformId = 0;
    }
}