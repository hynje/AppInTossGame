using System;
using NUnit.Framework;

public class ShopStateTests
{
    private FakeSaveStore store;

    [SetUp]
    public void SetUp() => store = new FakeSaveStore();

    [Test]
    public void 빈_저장소는_골드0_기본캐릭터()
    {
        var shop = new ShopState(store);
        Assert.AreEqual(0, shop.Gold);
        Assert.AreEqual(0, shop.CurrentCharacterId);
        Assert.AreEqual(0, shop.CurrentPlatformId);
        Assert.IsTrue(shop.IsCharacterOwned(0));
        Assert.IsTrue(shop.IsPlatformOwned(0));
        Assert.IsFalse(shop.IsCharacterOwned(1));
        Assert.IsFalse(shop.IsPlatformOwned(1));
    }

    [Test]
    public void 기존_저장데이터를_그대로_읽는다()
    {
        store.Data["Gold"] = 120;
        store.Data["Option2"] = 1;
        store.Data["Option4"] = 1;
        store.Data["CurrentCharacterIndex"] = 4;
        store.Data["Skin"] = 300; // 옛 키. 무시되어야 한다
        store.Data["PlatformSkin"] = 1;
        var shop = new ShopState(store);
        Assert.AreEqual(120, shop.Gold);
        Assert.AreEqual(4, shop.CurrentCharacterId);
        Assert.AreEqual(1, shop.CurrentPlatformId);
        Assert.IsTrue(shop.IsCharacterOwned(2));
        Assert.IsTrue(shop.IsCharacterOwned(4));
        Assert.IsFalse(shop.IsCharacterOwned(1));
    }

    [TestCase("PurchasedPlatformSkin1")]
    [TestCase("PlatformOption1")]
    public void 플랫폼_키가_하나만_있어도_소유(string key)
    {
        store.Data[key] = 1;
        Assert.IsTrue(new ShopState(store).IsPlatformOwned(1));
    }

    [Test]
    public void 구매하면_골드_소유_선택이_저장된다()
    {
        store.Data["Gold"] = 500;
        Assert.IsTrue(new ShopState(store).TrySelectCharacter(4, 300));
        Assert.AreEqual(1, store.SaveCount);

        var reloaded = new ShopState(store); // 게임을 다시 켠 상황
        Assert.AreEqual(200, reloaded.Gold);
        Assert.IsTrue(reloaded.IsCharacterOwned(4));
        Assert.AreEqual(4, reloaded.CurrentCharacterId);
    }

    [Test]
    public void 소유한_캐릭터는_다시_차감하지_않는다()
    {
        store.Data["Gold"] = 500;
        store.Data["Option1"] = 1;
        var shop = new ShopState(store);
        Assert.IsTrue(shop.TrySelectCharacter(1, 50));
        Assert.AreEqual(500, shop.Gold);
        Assert.AreEqual(1, shop.CurrentCharacterId);
    }

    [Test]
    public void 가격이_바뀌어도_소유는_유지된다()
    {
        store.Data["Gold"] = 50;
        var shop = new ShopState(store);
        shop.TrySelectCharacter(1, 50);
        shop.TrySelectCharacter(0, 0);
        Assert.IsTrue(shop.TrySelectCharacter(1, 9999));
        Assert.AreEqual(0, shop.Gold);
    }

    [Test]
    public void 골드가_부족하면_아무것도_바뀌지_않는다()
    {
        store.Data["Gold"] = 49;
        var shop = new ShopState(store);
        Assert.IsFalse(shop.TrySelectCharacter(1, 50));
        Assert.IsFalse(shop.TrySelectPlatform(1, 500));
        Assert.AreEqual(49, shop.Gold);
        Assert.AreEqual(0, shop.CurrentCharacterId);
        Assert.AreEqual(0, shop.CurrentPlatformId);
        Assert.IsFalse(shop.IsCharacterOwned(1));
        Assert.AreEqual(0, store.SaveCount);
    }

    [Test]
    public void 골드가_가격과_같으면_살_수_있다()
    {
        store.Data["Gold"] = 50;
        var shop = new ShopState(store);
        Assert.IsTrue(shop.TrySelectCharacter(1, 50));
        Assert.AreEqual(0, shop.Gold);
    }

    [Test]
    public void 기본_캐릭터는_항상_무료()
    {
        var shop = new ShopState(store);
        Assert.IsTrue(shop.TrySelectCharacter(0, 999));
        Assert.AreEqual(0, shop.Gold);
    }

    [Test]
    public void 플랫폼을_사면_두_키에_모두_저장된다()
    {
        store.Data["Gold"] = 600;
        Assert.IsTrue(new ShopState(store).TrySelectPlatform(1, 500));
        Assert.AreEqual(100, store.Data["Gold"]);
        Assert.AreEqual(1, store.Data["PurchasedPlatformSkin1"]);
        Assert.AreEqual(1, store.Data["PlatformOption1"]);
        Assert.AreEqual(1, store.Data["PlatformSkin"]);
    }

    [Test]
    public void 골드를_얻으면_저장된다()
    {
        new ShopState(store).AddGold(30);
        Assert.AreEqual(30, new ShopState(store).Gold);
        Assert.AreEqual(1, store.SaveCount);
    }

    [Test]
    public void 전체_초기화()
    {
        store.Data["Gold"] = 1000;
        store.Data["Skin"] = 50;
        var shop = new ShopState(store);
        shop.TrySelectCharacter(1, 50);
        shop.TrySelectPlatform(1, 500);
        shop.ClearAll(new[] { 0, 1, 2, 3, 4 });
        Assert.AreEqual(0, shop.Gold);
        Assert.AreEqual(0, shop.CurrentCharacterId);
        Assert.AreEqual(0, shop.CurrentPlatformId);
        Assert.IsFalse(shop.IsCharacterOwned(1));
        Assert.IsFalse(shop.IsPlatformOwned(1));
        Assert.IsEmpty(store.Data);
    }

    [Test]
    public void 잘못된_번호와_가격은_예외()
    {
        var shop = new ShopState(store);
        Assert.Throws<ArgumentOutOfRangeException>(() => shop.TrySelectCharacter(-1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => shop.TrySelectCharacter(1, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => shop.TrySelectPlatform(-1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => shop.TrySelectPlatform(1, -1));
    }
}