using System;

/// <summary>골드, 소유, 선택 상태와 구매 규칙</summary>
public sealed class ShopState
{
    private readonly ISaveStore store;

    public ShopState(ISaveStore store)
    {
        this.store = store;
        Gold = store.GetInt(SaveKeys.Gold, 0);
        CurrentCharacterId = store.GetInt(SaveKeys.CurrentCharacter, 0);
        CurrentPlatformId = store.GetInt(SaveKeys.CurrentPlatform, 0);
    }

    public int Gold               { get; private set; }
    public int CurrentCharacterId { get; private set; }
    public int CurrentPlatformId  { get; private set; }

    public bool IsCharacterOwned(int id) => IsOwned(id, SaveKeys.OwnedCharacter(id));
    public bool IsPlatformOwned(int id)  => IsOwned(id, SaveKeys.OwnedPlatform(id));

    /// <summary>캐릭터를 선택한다. 없으면 먼저 구매하고, 골드가 부족하면 false를 돌려준다.</summary>
    public bool TrySelectCharacter(int id, int price)
    {
        if (!TryBuy(id, price, SaveKeys.OwnedCharacter(id))) return false;

        CurrentCharacterId = id;
        store.SetInt(SaveKeys.CurrentCharacter, id);
        store.Save();
        return true;
    }

    /// <summary>플랫폼을 선택한다. 규칙은 캐릭터와 같다.</summary>
    public bool TrySelectPlatform(int id, int price)
    {
        if (!TryBuy(id, price, SaveKeys.OwnedPlatform(id))) return false;

        CurrentPlatformId = id;
        store.SetInt(SaveKeys.CurrentPlatform, id);
        store.Save();
        return true;
    }

    public void AddGold(int amount)
    {
        Gold += amount;
        store.SetInt(SaveKeys.Gold, Gold);
        store.Save();
    }

    private bool IsOwned(int id, string ownedKey) => id == 0 || store.GetInt(ownedKey, 0) == 1;

    // 이미 소유했거나 새로 샀으면 true. Save()는 선택까지 적은 뒤 호출한 쪽에서 한 번만 한다
    private bool TryBuy(int id, int price, string ownedKey)
    {
        if (id < 0) throw new ArgumentOutOfRangeException(nameof(id));
        if (price < 0) throw new ArgumentOutOfRangeException(nameof(price));

        if (IsOwned(id, ownedKey)) return true;
        if (Gold < price) return false;

        Gold -= price;
        store.SetInt(SaveKeys.Gold, Gold);
        store.SetInt(ownedKey, 1);
        return true;
    }
}
