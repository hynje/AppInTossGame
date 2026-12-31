# 캐릭터 스킨 ScriptableObject 전환 구현 계획

> **직접 구현하며 공부하는 용도의 계획이다.** 테스트는 완성본을 주고, 구현은 시그니처·규칙·힌트만 준다. 에이전트가 대신 실행할 때는 superpowers:executing-plans를 쓴다.

**Goal:** 캐릭터를 추가하거나 가격을 바꿀 때 코드를 고치지 않아도 되게 하고, 구매 규칙을 자동 테스트로 지킨다.

**Architecture:** 바뀌지 않는 정보는 ScriptableObject(`CharacterSkinData`, `CharacterCatalog`), 구매 규칙은 순수 C# 클래스(`ShopState`), 저장은 인터페이스(`ISaveStore`) 뒤로 나눈다. `GameManager`는 셋을 연결하고 이벤트를 보내는 일만 한다.

**Tech Stack:** Unity 6000.1.9f1, 2D Animation(SpriteLibrary), Unity Test Framework 1.5.1

**Spec:** `docs/superpowers/specs/2026-12-31-skin-scriptable-object-design.md`

## Global Constraints

- 저장 키는 기존과 같다: `Gold`, `Option{id}`, `CurrentCharacterIndex`, `PlatformSkin`, `PurchasedPlatformSkin1`, `PlatformOption1`. `Skin`은 더 이상 읽거나 쓰지 않고, 전체 초기화 때만 지운다.
- 캐릭터 id 0~4는 기존 순번과 같다. 출시 후 id는 바꾸지 않는다.
- `AddScor123e`의 이름은 바꾸지 않는다(`UI.prefab` 버튼 11개가 이름으로 연결됨).
- 플랫폼 화면 전환 코드(`BackgroundManager`, `PlatformPooling`), 이동 발판 속도, 물 속도는 건드리지 않는다.
- 새 파일은 UTF-8, 주석과 커밋 메시지는 한국어. Unity가 만든 `.meta`도 함께 커밋한다. `.DS_Store`는 커밋하지 않는다.

## Review Focus

테스트로 다 잡히지 않아 직접 확인해야 하는 것들이다.

1. 업데이트 전에 산 캐릭터·플랫폼·골드가 그대로 있는가 → Task 0에서 만든 데이터로 Task 6에서 확인
2. 플레이 중이 아닐 때 인스펙터의 Clear Saved Data를 눌러도 오류가 없는가 → Task 4
3. 카탈로그가 연결되지 않은 테스트 씬에서 오류로 멈추지 않는가 → Task 3
4. 칸을 자동 생성한 뒤 어느 칸을 눌러도 맞는 캐릭터가 선택되는가 → Task 5
5. 효과음을 끈 상태에서 새 재생 함수도 조용한가 → Task 3

## 진행 순서

```
Task 0 비교 기준 → 1 ShopState ─┐
                 → 2 SO 에셋 → 3 캐릭터 연결 → 4 상점 연결 → 5 칸 자동 생성 → 6 확인 → 7 시연
```

Task 1과 2는 순서를 바꿔도 된다. 스크립트 인코딩은 이미 모두 UTF-8로 바꿨다.

---

### Task 0: 비교 기준 만들기

바꾼 뒤 "이전과 같다"고 말하려면 이전 상태가 있어야 한다.

- [ ] **Step 0: 초기화(이미 산 것이 있으면).** 플레이를 멈춘 상태에서 `GameScene`의 `GameManager` 인스펙터 > Clear Saved Data. 최고 점수와 소리 설정도 지워진다. 지금 코드의 초기화는 `PlatformOption1` 키를 지우지 않으므로, Step 2에서 구름 플랫폼을 꼭 산다. 안 사면 새 코드에서만 "구매 완료"로 보인다.
- [ ] **Step 1: 골드 모으기.** `GameScene`을 플레이하고, Hierarchy의 `UI` 아래에서 꺼져 있는 디버그 `Button`을 켜서 6번 누른다(한 번에 +100). 플레이 중에 켠 것이라 멈추면 원래대로 돌아온다.
- [ ] **Step 2: 구매하기.** 핑크개구리(50)와 구름 플랫폼(500)을 사고, 핑크개구리를 선택한 채로 둔다.
- [ ] **Step 3: 기록하기.** 플레이를 멈췄다 다시 시작해 골드·선택·구매 완료 표시를 확인하고, 상점의 두 탭을 화면으로 남긴다. 에디터의 PlayerPrefs는 브랜치를 바꿔도 유지되므로 Task 6에서 그대로 쓴다.

---

### Task 1: `ShopState` — 구매 규칙 분리

> **배우는 것: 의존성 역전.** `ShopState`가 `PlayerPrefs`를 직접 부르면 테스트할 때마다 실제 저장 데이터가 바뀐다. "저장할 수 있는 무언가"(`ISaveStore`)에만 의존하게 하면, 게임에서는 진짜를, 테스트에서는 메모리 저장소를 넣을 수 있다.

**Files:**
- Create: `Assets/01_Script/Core/` — `Game.Core.asmdef`, `ISaveStore.cs`, `PlayerPrefsSaveStore.cs`, `ShopState.cs`
- Test: `Assets/Tests/EditMode/` — `Game.Core.Tests.asmdef`, `FakeSaveStore.cs`, `ShopStateTests.cs`

**Interfaces (Produces):**

```csharp
public interface ISaveStore
{
    int  GetInt(string key, int defaultValue);
    void SetInt(string key, int value);
    void DeleteKey(string key);
    void Save();
}
public sealed class PlayerPrefsSaveStore : ISaveStore   // PlayerPrefs에 그대로 전달
public sealed class ShopState
{
    public ShopState(ISaveStore store);
    public int  Gold               { get; private set; }
    public int  CurrentCharacterId { get; private set; }
    public int  CurrentPlatformId  { get; private set; }
    public bool IsCharacterOwned(int id);
    public bool IsPlatformOwned(int id);
    public bool TrySelectCharacter(int id, int price);
    public bool TrySelectPlatform(int id, int price);
    public void AddGold(int amount);
    public void ClearAll(IEnumerable<int> characterIds);
}
```

- [ ] **Step 1: asmdef 두 개 만들기.** 테스트 어셈블리는 기본 어셈블리(`Assembly-CSharp`)를 참조할 수 없다. 그래서 테스트할 코드를 `Game.Core`로 따로 뺀다. 반대로 `Game.Core`에서는 `GameManager` 같은 기존 클래스를 쓸 수 없다.

`Game.Core.asmdef`
```json
{
    "name": "Game.Core",
    "references": ["Unity.2D.Animation.Runtime"],
    "autoReferenced": true
}
```
`Game.Core.Tests.asmdef`
```json
{
    "name": "Game.Core.Tests",
    "references": ["Game.Core", "Unity.2D.Animation.Runtime", "UnityEngine.TestRunner", "UnityEditor.TestRunner"],
    "includePlatforms": ["Editor"],
    "overrideReferences": true,
    "precompiledReferences": ["nunit.framework.dll"],
    "autoReferenced": false,
    "defineConstraints": ["UNITY_INCLUDE_TESTS"]
}
```

- [ ] **Step 2: 테스트 작성.** `FakeSaveStore.cs`
```csharp
using System.Collections.Generic;

public sealed class FakeSaveStore : ISaveStore
{
    public readonly Dictionary<string, int> Data = new();
    public int SaveCount { get; private set; }

    public int GetInt(string key, int defaultValue) => Data.TryGetValue(key, out var v) ? v : defaultValue;
    public void SetInt(string key, int value) => Data[key] = value;
    public void DeleteKey(string key) => Data.Remove(key);
    public void Save() => SaveCount++;
}
```
`ShopStateTests.cs`
```csharp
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
```

- [ ] **Step 3: 실패하는 것 보기.** `ISaveStore`와 `ShopState`를 위 시그니처대로 만들되 메서드 안은 `throw new System.NotImplementedException();`으로 둔다. **Window > General > Test Runner > EditMode > Run All**. 기대: 모두 실패.

- [ ] **Step 4: 구현.** 한 번에 다 쓰지 말고 테스트를 위에서부터 하나씩 통과시킨다. 규칙은 다음과 같다.
  - id 0은 항상 소유. 나머지 캐릭터는 `Option{id}`가 1이면 소유
  - 플랫폼은 `PurchasedPlatformSkin{id}`나 `PlatformOption{id}` 중 하나만 1이어도 소유. 살 때는 둘 다 1로 쓴다
  - 저장된 선택 번호가 음수면 0으로 읽는다
  - 구매는 확인 → 골드·소유·선택을 모두 `SetInt` → 마지막에 `Save()` 한 번
  - `ClearAll`은 받은 id의 `Option{id}`와 상점 키 전부(`Skin`, `PurchasedPlatformSkin0` 포함)를 지우고 `Save()`, 메모리 값도 0으로
  - 힌트: 소유 여부를 `List<bool>`에 따로 들고 있지 말고 저장소에서 바로 읽는다. 같은 정보가 두 군데 있으면 어긋날 수 있다. 캐릭터 개수를 알 필요도 없어진다.

- [ ] **Step 5: 통과 확인.** Run All → **14개 통과**(테스트 13개, 그중 하나가 2건).

- [ ] **Step 6: 테스트를 시험해 보기.** 골드를 저장하는 `SetInt("Gold", …)` 줄을 구매 메서드에서 잠깐 지우고 돌린다. `구매하면_골드_소유_선택이_저장된다`가 빨간색이 되어야 한다. 예전에 실제로 있었던 버그다. 확인 후 되돌린다. **실패 화면을 캡처해 두면 포트폴리오에 쓸 수 있다.**

- [ ] **Step 7: 커밋**
```bash
git add Assets/01_Script/Core Assets/01_Script/Core.meta Assets/Tests Assets/Tests.meta && git commit -m "[Feat] 구매 규칙을 ShopState로 분리하고 테스트 추가"
```

**스스로 답해 보기:** `Save()`를 `SetInt`마다 부르지 않고 마지막에 한 번만 부르는 이유는? `TrySelect…`가 예외 대신 `false`를 돌려주는 경우와 예외를 던지는 경우는 어떻게 다른가?

---

### Task 2: 스킨 ScriptableObject와 에셋

> **배우는 것: 데이터와 상태의 구분.** SO에는 모든 플레이어에게 똑같은 정보(이름, 가격)만 넣는다. "샀는지"를 넣으면 에디터에서는 플레이를 멈춰도 값이 남고, 빌드에서는 저장되지 않는다.

**Files:**
- Create: `Assets/01_Script/Core/CharacterSkinData.cs`, `CharacterCatalog.cs`
- Create: `Assets/02_Resource/Data/Skins/` — 스킨 에셋 5개, `CharacterCatalog.asset`
- Test: `Assets/Tests/EditMode/CharacterCatalogTests.cs`

**Interfaces (Produces):**

```csharp
[CreateAssetMenu(fileName = "CharacterSkin", menuName = "Frog/Character Skin")]
public sealed class CharacterSkinData : ScriptableObject
// 필드는 [SerializeField] private, 읽기 전용 프로퍼티로 공개
// int Id, string DisplayName, int Price, Sprite Icon, SpriteLibraryAsset Sprites, AudioClip PressSfx

[CreateAssetMenu(fileName = "CharacterCatalog", menuName = "Frog/Character Catalog")]
public sealed class CharacterCatalog : ScriptableObject
// IReadOnlyList<CharacterSkinData> Skins
// CharacterSkinData FindById(int id)   없으면 id 0을 돌려준다
// OnValidate(): 빈 항목, 중복 id, id 0 누락을 Debug.LogError로 알린다
```

- [ ] **Step 1: 테스트 작성.** `CharacterCatalogTests.cs`. 코드가 아니라 **실제 에셋**을 검사해서, 나중에 아이콘 연결을 빼먹으면 바로 알려준다.
```csharp
using System.Linq;
using NUnit.Framework;
using UnityEditor;

public class CharacterCatalogTests
{
    private const string Path = "Assets/02_Resource/Data/Skins/CharacterCatalog.asset";
    private CharacterCatalog catalog;

    [SetUp]
    public void SetUp()
    {
        catalog = AssetDatabase.LoadAssetAtPath<CharacterCatalog>(Path);
        Assert.IsNotNull(catalog, $"카탈로그가 없음: {Path}");
    }

    [Test]
    public void 번호가_겹치지_않고_0번은_무료다()
    {
        Assert.That(catalog.Skins, Has.None.Null);
        Assert.That(catalog.Skins.Select(s => s.Id), Is.Unique);
        Assert.AreEqual(0, catalog.Skins.Single(s => s.Id == 0).Price);
    }

    [Test]
    public void 모든_스킨의_정보가_채워져_있다()
    {
        foreach (var s in catalog.Skins)
        {
            Assert.IsNotEmpty(s.DisplayName, s.name);
            Assert.IsTrue(s.Icon != null, $"{s.name}: 아이콘");
            Assert.IsTrue(s.Sprites != null, $"{s.name}: 스프라이트");
            Assert.IsTrue(s.PressSfx != null, $"{s.name}: 효과음");
            Assert.GreaterOrEqual(s.Price, 0, s.name);
        }
    }

    [Test]
    public void 없는_번호는_기본_캐릭터를_돌려준다()
    {
        Assert.AreEqual(0, catalog.FindById(9999).Id);
        Assert.AreEqual(2, catalog.FindById(2).Id);
    }
}
```

- [ ] **Step 2: 두 클래스 구현.** 힌트: `SpriteLibraryAsset`은 `UnityEngine.U2D.Animation`에 있다. 파일 이름과 클래스 이름이 같아야 한다. `FindById`는 목록에 빈 항목이 있어도 오류가 나지 않게 한다.

- [ ] **Step 3: 실패 확인.** Run All → 카탈로그 테스트 3개가 `카탈로그가 없음`으로 실패.

- [ ] **Step 4: 에셋 만들기.** `Assets/02_Resource/Data/Skins` 폴더에서 **우클릭 > Create > Frog**로 만들고 값을 채운다.

| 파일 | Id | Display Name | Price | Icon | Sprites | Press Sfx |
|---|---|---|---|---|---|---|
| `Skin_GreenFrog` | 0 | 청개구리 | 0 | `Character_Idle_0` | Green Frog | crawk |
| `Skin_PinkFrog` | 1 | 핑크개구리 | 50 | `Character_Pink_Idle0` | Pink Frog | crawk |
| `Skin_Cat` | 2 | 야옹이 | 100 | `Cat Sprite Sheet_Landing2` | Cat | meow |
| `Skin_Armadillo` | 3 | 딜로 | 200 | `Armadillo Sprite Sheet_20` | Armadillo | armadillo |
| `Skin_Spider` | 4 | 스파이더 | 300 | `Spider Sprite Sheet_62` | Spider | spider |

그다음 `CharacterCatalog`를 만들어 위 순서대로 넣는다. 아이콘은 `Assets/02_Resource/Sprite/Character`의 시트 안에 있다. **`UI.prefab`의 UI_Market 값과 비교해 두는 마지막 기회다.** Task 5에서 그 목록을 지운다.

- [ ] **Step 5: 통과 확인.** Run All → **17개 통과**.

- [ ] **Step 6: 커밋**
```bash
git add Assets/01_Script/Core Assets/Tests Assets/02_Resource/Data Assets/02_Resource/Data.meta && git commit -m "[Feat] 캐릭터 스킨 ScriptableObject와 카탈로그 추가"
```

**스스로 답해 보기:** id와 목록 순서를 따로 두면 무엇이 좋은가? 새 스킨을 만들고 id를 안 바꾸면 누가 알려주는가?

---

### Task 3: 캐릭터의 모습과 소리를 SO로 연결

> **배우는 것: 분기를 데이터로 바꾸기.** "고양이면 야옹, 거미면…" 하는 switch는 캐릭터가 늘 때마다 길어진다. 스킨이 자기 소리를 갖고 있으면 코드는 "현재 스킨의 소리를 재생"한 줄이면 된다.

**Files:** (줄 번호는 이 계획을 쓴 시점 기준)
- Modify: `Assets/01_Script/Managers/GameManager.cs` 56, 256행
- Modify: `Assets/01_Script/Character/FrogController.cs` 73~76, 91~92, 162~183, 254~269행
- Modify: `Assets/01_Script/Managers/AudioManager.cs` 129행 `PlaySfx`
- Modify: `Assets/00_Scenes/GameScene.unity`

**Interfaces:**
- Consumes: Task 2의 `CharacterSkinData`, `CharacterCatalog`
- Produces:
  - `GameManager`: `[SerializeField] private CharacterCatalog catalog;`, `public CharacterCatalog Catalog`, `public CharacterSkinData CurrentSkin`(카탈로그가 없으면 `null`), `event Action<CharacterSkinData> OnCharacterSkinChanged`
  - `FrogController.ChangeCharacterSkin(CharacterSkinData skin)`
  - `AudioManager.PlaySfx(AudioClip clip)`

- [ ] **Step 1: `AudioManager`.** `PlaySfx(AudioClip)`을 만들고, 기존 `PlaySfx(string)`은 클립을 찾아 새 함수를 부르게 한다. 음소거 확인과 `null` 확인은 새 함수에도 있어야 한다.

- [ ] **Step 2: `GameManager`.** 위 세 멤버를 추가하고 이벤트 형식을 바꾼다. `CurrentSkin`은 아직 `CurrentCharacterIndex`로 찾는다. `OnItemButtonClick`의 마지막 줄은 `OnCharacterSkinChanged?.Invoke(CurrentSkin);`. 구매 분기는 Task 4까지 그대로 둔다.
  - 힌트: Unity 오브젝트의 빈 참조는 `catalog?.`로 걸러지지 않을 수 있다. `catalog != null`로 비교한다.

- [ ] **Step 3: `FrogController`.** `SkinType`, `skinAssets`, `selectedSkinAsset`을 지우고 `private CharacterSkinData currentSkin;`을 둔다. switch 두 개를 각각 한 줄로 바꾼다. `ChangeCharacterSkin`이 `null`을 받으면 경고만 남기고 아무것도 바꾸지 않는다. 그러면 프리팹에 이미 연결된 청개구리 모습으로 나온다.

- [ ] **Step 4: 씬 연결.** `GameScene`의 `GameManager`에 `CharacterCatalog`를 끌어다 넣고 씬을 저장한다.

- [ ] **Step 5: 확인**
  - 콘솔 오류 0개, 테스트 17개 통과
  - Task 0에서 고른 핑크개구리로 시작한다. 산 캐릭터를 바꾸면 모습과 누를 때 소리가 함께 바뀐다
  - 소리를 끄면 캐릭터 소리도 나지 않는다
  - `LandingTestScene`을 플레이하면 경고 하나만 나오고 측정이 이전처럼 끝난다

- [ ] **Step 6: 커밋**
```bash
git add Assets/01_Script/Managers Assets/01_Script/Character Assets/00_Scenes/GameScene.unity && git commit -m "[Refactor] 캐릭터 모습과 효과음을 스킨 에셋에서 읽도록 변경"
```

---

### Task 4: 상점을 `ShopState`로 연결

> **배우는 것: 얇은 MonoBehaviour.** `GameManager`는 규칙을 판단하지 않고, `ShopState`에 묻고 결과를 이벤트로 알리기만 한다. 이 Task에서 코드가 가장 많이 줄어든다.

**Files:**
- Modify: `Assets/01_Script/Managers/GameManager.cs`
- Modify: `Assets/01_Script/UI/UIManager.cs` 172~184행
- Modify: `Assets/01_Script/UI/UI_Market.cs` 156~262행

**Interfaces:**
- Consumes: Task 1의 `ShopState`, Task 3의 `Catalog`, `CurrentSkin`
- Produces:
  - `GameManager.Shop` (`public ShopState Shop { get; private set; }`)
  - `bool GameManager.SelectCharacter(CharacterSkinData skin)`, `bool GameManager.SelectPlatform(int id, int price)` — 성공했을 때만 이벤트를 보낸다
  - `void UIManager.OnCharactorButtonClick(CharacterSkinData skin)`, `void UIManager.OnPlatformButtonClick(int id, int price)`

- [ ] **Step 1: `GameManager`에 연결.** `Awake`에서 골드를 읽던 자리에 `Shop = new ShopState(new PlayerPrefsSaveStore());`를 넣고 두 `Select…` 메서드를 만든다. `CurrentSkin`은 `Shop.CurrentCharacterId`로 찾는다. `PlatformSkin`은 `=> Shop.CurrentPlatformId`로 남긴다(`BackgroundManager`, `PlatformPooling`이 읽는다).

- [ ] **Step 2: `UIManager`, `UI_Market` 수정.** 텍스트를 `int.Parse`하던 코드를 없앤다. 캐릭터 칸은 `Catalog.Skins[idx]`를, 플랫폼 칸은 `idx`와 `PlatformCosts[idx]`를 넘긴다. `UpdateMarketItem`은 두 탭이 같은 규칙을 쓰므로 메서드 하나로 묶는다.

| 표시 | 조건 |
|---|---|
| 버튼 누를 수 있음 | 선택 중이 아니고, 소유했거나 골드가 충분함 |
| "선택됨" | 선택 중 |
| "구매 완료" | 소유했고 선택 중이 아님 |

선택 중인지는 `CurrentSkin`과 비교한다. 켜기만 하지 말고 `SetActive(조건)`으로 매번 켜고 끈다.

- [ ] **Step 3: 옛 코드 삭제.** `GameManager`에서 `Gold`, `Skin`, `Option1~4`, `PlatformOption1`, `IsPurchased`, `IsPurchasedPlatform`, `CurrentCharacterIndex`, `OnGoldChanged`(구독하는 곳이 없음), 상점 키 상수, `OnItemButtonClick`, `OnPlatformItemButtonClick`을 지운다. 컴파일 오류를 따라가며 남은 사용처를 바꾼다.
  - `TriggerGameOver`: `Shop.AddGold(CurrentScore)`
  - `AddScor123e`: `Shop.AddGold(100)`
  - `ClearPlayerPrefs`: 상점 부분은 `ClearAll`에 카탈로그의 id 목록을 넘긴다. `HighScore`, `MuteBgm`, `MuteSfx`는 그대로 직접 지운다. **인스펙터 버튼은 플레이 중이 아닐 때도 눌리고, 그때는 `Awake`가 돌지 않아 `Shop`이 `null`이다.** 없으면 새로 만들어 쓴다.

- [ ] **Step 4: 확인**
  - 콘솔 오류 0개, 테스트 17개 통과
  - 아래 명령의 출력이 없다
```bash
grep -rnE "IsPurchased|Option[1-4]|kvp|SkinType\.(PinkFrog|Cat)" Assets/01_Script --include="*.cs"
```
  - Task 0의 골드·구매·선택이 그대로 보인다
  - 디버그 버튼으로 골드를 더해 야옹이를 사고, 플레이를 껐다 켜도 골드와 선택이 유지된다
  - 골드가 모자란 칸은 눌리지 않는다. "선택됨"은 한 칸에만 있다
  - 플랫폼을 우물 ↔ 구름으로 바꾸면 배경과 발판이 바뀐다
  - **아직 Clear Saved Data는 누르지 않는다.** Task 6에서 비교할 데이터가 지워진다

- [ ] **Step 5: 커밋**
```bash
git add Assets/01_Script && git commit -m "[Refactor] 상점 구매와 저장을 ShopState로 일원화"
```

**스스로 답해 보기:** 버튼이 이미 막혀 있는데 `ShopState`에서 골드를 또 확인하는 이유는?

---

### Task 5: 상점 칸 자동 생성

**Files:**
- Modify: `Assets/01_Script/UI/UI_Market.cs` 13~16, 75~99행
- Modify: `Assets/02_Resource/Prefab/UI.prefab` (에디터 작업)

- [ ] **Step 1: 칸 만들기.** `CharacterSprites/Names/Costs`를 지우고 `GameManager.I.Catalog.Skins`를 쓴다. `Content`의 자식이 모자라면 첫 칸을 `Instantiate(content.GetChild(0), content)`로 복제한다. 위치는 `Content`의 자동 정렬이 맞춰 준다.
  - 힌트: 버튼에 넘기는 번호는 지금처럼 반복문 안에서 새 변수에 담는다. `i`를 그대로 넘기면 모든 칸이 마지막 값을 쓴다(클로저).

- [ ] **Step 2: 프리팹이 5칸인 채로 확인.** 화면이 이전과 같아야 한다.

- [ ] **Step 3: 남는 칸 삭제.** `UI.prefab`의 `MarketUI > OptionBackground > Scroll View > Viewport > Content`에서 `ItemOption_0 (1)`~`(4)`를 지우고 저장한다. **`PlatformBackground` 쪽은 지우지 않는다.**

- [ ] **Step 4: 확인.** 5칸이 Task 0의 화면과 같다. 다섯 칸을 각각 눌러 맞는 캐릭터가 선택되는지, 스크롤이 끝까지 되는지 본다. 디버그 버튼 11개가 프리팹에 그대로 있는지도 본다.
```bash
grep -c "AddScor123e" Assets/02_Resource/Prefab/UI.prefab
```
기대: `11`

- [ ] **Step 5: 커밋**
```bash
git add Assets/01_Script/UI/UI_Market.cs Assets/02_Resource/Prefab/UI.prefab && git commit -m "[Refactor] 상점 캐릭터 칸을 카탈로그 개수만큼 생성"
```

---

### Task 6: 전체 확인

- [ ] **Step 1: 기존 저장 데이터.** `main`으로 바꿔 골드·선택·구매 상태를 적고, 이 브랜치로 돌아와 같은지 본다. 이전 버전은 `Skin` 키로 캐릭터를 그리므로 `main`에서 캐릭터를 한 번 다시 고른 뒤 비교한다.
- [ ] **Step 2: 전체 초기화.** 플레이를 멈춘 상태에서 Clear Saved Data → 오류 없음. 플레이하면 골드 0, 청개구리, 우물 플랫폼. 플레이 중에도 한 번 눌러 본다.
- [ ] **Step 3: WebGL 빌드.** 구매 → 새로고침 → 골드와 선택 유지. 캐릭터 5종의 모습과 소리 확인.
- [ ] **Step 4: 병합.** 여기까지 모두 통과한 뒤에만 `main`에 병합한다.

---

### Task 7: 포트폴리오 시연 (병합하지 않음)

- [ ] **Step 1: 시연 브랜치.** `git switch -c demo/sixth-character`
- [ ] **Step 2: 6번째 캐릭터.** 스킨 에셋을 하나 만들어 id 5, 이름, 가격 400을 넣고 카탈로그에 추가한다. 그림이 없으면 기존 스프라이트를 쓴다.
- [ ] **Step 3: 증거 남기기.** 테스트 17개 통과, 구매 → 재시작 → 유지. `git status --short`에 `.cs`가 하나도 없는 화면을 캡처한다.
- [ ] **Step 4: 전후 표 작성**

| | 이전 | 이후 |
|---|---|---|
| 캐릭터 추가 시 고치는 파일 | 스크립트 3개 + 프리팹 2개 | 스크립트 0개. 스킨 에셋 1개 추가, 카탈로그 1개 수정 |
| 가격 변경 시 고치는 파일 | 스크립트 2개 + 프리팹 1개 | 스킨 에셋 1개 |
| 구매 규칙 자동 테스트 | 0개 | `ShopState` 14건 + 에셋 3건 |
