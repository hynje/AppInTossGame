# 버그 수정 및 리팩토링 구현 계획

> **2026-12-31:** Task 1은 완료했고, Task 2·3은 `2026-12-31-skin-scriptable-object.md`로 대체했다.

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 2026-12-09 리뷰에서 나온 버그(골드 저장, 이동 발판 속도, 상점 선택 표시, 물 속도)를 고치고, 상점·저장 로직을 테스트 가능한 순수 C# 클래스로 분리한다.

**Architecture:** 저장/상점 규칙과 이동 발판 속도 공식을 `Game.Core` 어셈블리(asmdef)의 순수 C# 클래스로 옮기고 EditMode 테스트로 고정한다. `GameManager`, `UI_Market`, `MovingPlatform`은 이 클래스를 호출하는 얇은 MonoBehaviour로 남긴다. 기존 PlayerPrefs 키는 그대로 유지해 이미 플레이한 사용자의 저장 데이터가 깨지지 않게 한다.

**Tech Stack:** Unity 6000.1.9f1, C#, Unity Test Framework 1.5.1 (NUnit, EditMode), WebGL 빌드(앱인토스)

**Spec:** 별도 스펙 문서 없음. 근거는 2026-12-09 코드 리뷰 결과와 이 계획의 "결정 사항" 절.

## 결정 사항 (실행 전 사용자 확인 필요)

| # | 항목 | 이 계획의 기본값 | 근거 |
|---|------|------------------|------|
| D1 | 이동 발판 속도 공식 | 10층부터 등장, 기본 2, **20층마다 ×1.5**, 최대 10 (`2 × 1.5^⌊층/20⌋`) | 원래 코드 `Velocity * (1 + (score % 2) / 2)`가 20층마다 누적 곱을 의도한 것으로 해석 |
| D2 | 물 상승 속도 | 프리팹 값 유지(`baseSpeedPx 8`, `accelPerScore 0.05`)하고 코드 기본값만 프리팹에 맞춤 | 현재 체감 난이도를 사용자가 정하지 않았음. 바꿀 값이 있으면 Task 6에서 반영 |
| D3 | 숨겨진 디버그 버튼 11개(`UI.prefab`의 `Button`~`Button (10)`, 비활성, `AddScor123e` 연결) | 삭제 | 누르면 골드 +100 되는 치트. 실수로 활성화되면 경제가 깨짐 |

## Global Constraints

- Unity 에디터 버전 6000.1.9f1 고정. 패키지 추가 없음(이미 있는 `com.unity.test-framework` 1.5.1만 사용).
- PlayerPrefs 키 이름 변경 금지: `Gold`, `Option1`~`Option4`, `CurrentCharacterIndex`, `PurchasedPlatformSkin1`, `PlatformOption1`, `PlatformSkin`, `HighScore`, `MuteBgm`, `MuteSfx`.
- 저장 값을 바꾸는 모든 경로는 끝에서 `PlayerPrefs.Save()` 호출(WebGL은 이게 있어야 IndexedDB에 기록됨).
- 모든 `.cs` 파일은 UTF-8(BOM 없음). 주석·커밋 메시지는 한국어.
- 씬·프리팹 편집이 필요한 단계는 Unity 에디터에서 사람이 한다(각 단계에 "에디터 작업"으로 표시).
- 테스트 실행: Unity 에디터 `Window > General > Test Runner > EditMode > Run All`. 에디터가 닫혀 있을 때는 아래 명령도 가능:

```bash
"/Applications/Unity/Hub/Editor/6000.1.9f1/Unity.app/Contents/MacOS/Unity" -batchmode -projectPath "/Users/hynje/Projects/UnityProjects/AppInTossGame" -runTests -testPlatform EditMode -testResults "/Users/hynje/Projects/UnityProjects/AppInTossGame/Logs/editmode-results.xml" -logFile -
```

## Review Focus

1. **기존 저장 데이터 호환**: 리팩토링 전 빌드에서 캐릭터 2개, 구름 플랫폼을 산 사용자가 업데이트 후에도 같은 골드·소유·선택 상태를 봐야 한다. → Task 2 `Load_LegacyKeys_RestoresOwnershipAndSelection`
2. **이미 산 아이템 다시 선택**: 골드가 다시 빠지면 안 된다. → Task 2 `SelectCharacter_Owned_DoesNotChargeAgain`
3. **골드 부족한데 버튼이 눌린 경우**(UI 갱신 누락 등): 구매가 거절되고 골드가 음수가 되면 안 된다. → Task 2 `SelectCharacter_NotEnoughGold_ReturnsFalseAndKeepsState`
4. **구매 직후 앱 종료**: 재시작했을 때 차감된 골드가 남아 있어야 한다. → Task 2 `SelectCharacter_Unowned_ChargesAndPersistsGold`
5. **캐릭터를 바꿨을 때 이전 캐릭터의 "선택됨" 표시**: 새로 고른 것 하나에만 남아야 한다. → Task 3 Step 6(에디터 확인)

---

## 파일 구조

| 파일 | 역할 | 작업 |
|------|------|------|
| `Assets/01_Script/Core/Game.Core.asmdef` | 순수 로직 어셈블리 | 생성 |
| `Assets/01_Script/Core/ISaveStore.cs` | 저장소 인터페이스 | 생성 |
| `Assets/01_Script/Core/PlayerPrefsSaveStore.cs` | `ISaveStore`의 PlayerPrefs 구현 | 생성 |
| `Assets/01_Script/Core/ShopState.cs` | 골드·소유·선택 상태와 구매 규칙 | 생성 |
| `Assets/01_Script/Core/MovingPlatformSpeed.cs` | 층수 → 이동 발판 속도 | 생성 |
| `Assets/Tests/EditMode/Game.Core.Tests.asmdef` | EditMode 테스트 어셈블리 | 생성 |
| `Assets/Tests/EditMode/FakeSaveStore.cs` | 메모리 저장소(테스트용) | 생성 |
| `Assets/Tests/EditMode/ShopStateTests.cs` | 상점 규칙 테스트 | 생성 |
| `Assets/Tests/EditMode/MovingPlatformSpeedTests.cs` | 속도 공식 테스트 | 생성 |
| `Assets/01_Script/Managers/GameManager.cs` | `ShopState` 위임으로 축소 | 수정 |
| `Assets/01_Script/UI/UI_Market.cs` | 인덱스 기반 호출, 선택 표시 초기화 | 수정 |
| `Assets/01_Script/UI/UIManager.cs` | 상점 콜백 시그니처 변경 | 수정 |
| `Assets/01_Script/Character/FrogController.cs` | `SkinType`을 가격 대신 0~4 순번으로 | 수정 |
| `Assets/01_Script/Platform/MovingPlatform.cs` | `MovingPlatformSpeed` 사용, 재사용 시 방향 초기화 | 수정 |
| `Assets/01_Script/Rain/RisingWater.cs` | 코드 기본값을 프리팹 값과 맞춤 | 수정 |
| CP949 파일 9개 | UTF-8로 변환 | 수정 |

`Game.Core`는 `autoReferenced: true`(기본값)라서 asmdef가 없는 `Assembly-CSharp`의 기존 스크립트가 바로 쓸 수 있다. 반대로 `Game.Core`는 `Assembly-CSharp`를 참조할 수 없으므로 `FrogController.SkinType` 같은 게임 타입을 쓰지 않는다(인덱스 `int`로만 다룬다).

---

### Task 0: 작업 브랜치

- [ ] **Step 1: 브랜치 생성** — `main`에서 `git switch -c fix/shop-save-and-refactor`. 작업 트리의 `ProjectSettings.asset`·`.DS_Store` 변경은 이 작업과 무관하므로 커밋에 넣지 않는다.

---

### Task 1: CP949 스크립트를 UTF-8로 변환

이후 diff에서 한글 주석이 깨지지 않게 로직 변경 없이 먼저 처리한다.

**Files:**
- Modify: `Assets/01_Script/Bridge.cs`, `UI/UI_GameOver.cs`, `UI/UI_Title.cs`, `UI/UI_InGame.cs`, `UI/UI_SettingPanel.cs`, `UI/UI_LoadingUI.cs`, `UI/UI_Market.cs`, `Platform/MovingPlatform.cs`, `Platform/Platform.cs` (경로는 `Assets/01_Script/` 기준)

- [ ] **Step 1: 변환** — 각 파일에 `iconv -f CP949 -t UTF-8 "$f" > "$f.tmp" && mv "$f.tmp" "$f"`. 9개 모두 사전 점검에서 변환 오류 없음 확인됨.
- [ ] **Step 2: 확인** — `file Assets/01_Script/**/*.cs | grep -v UTF-8 | grep -v ASCII` 출력이 비어 있어야 한다. `git diff --stat`에서 9개 파일만 바뀌었는지 보고, `git diff`에서 한글 주석이 정상으로 보이는지 확인.
- [ ] **Step 3: 컴파일 확인(에디터 작업)** — Unity 포커스 후 Console에 컴파일 에러 0개.
- [ ] **Step 4: 커밋** — `git commit -m "[Chore] CP949 스크립트 9개를 UTF-8로 변환"`

---

### Task 2: `Game.Core` 어셈블리와 `ShopState` (TDD)

**Files:**
- Create: `Assets/01_Script/Core/Game.Core.asmdef`, `ISaveStore.cs`, `PlayerPrefsSaveStore.cs`, `ShopState.cs`
- Create: `Assets/Tests/EditMode/Game.Core.Tests.asmdef`, `FakeSaveStore.cs`, `ShopStateTests.cs`

**Interfaces:**
- Produces:
  - `public interface ISaveStore { int GetInt(string key, int defaultValue); void SetInt(string key, int value); void DeleteKey(string key); void Save(); }`
  - `public sealed class PlayerPrefsSaveStore : ISaveStore` — `PlayerPrefs`에 그대로 위임
  - `public sealed class ShopState`
    - `public const int CharacterCount = 5; public const int PlatformCount = 2;`
    - `public ShopState(ISaveStore store)` — 생성 시 저장소에서 읽음
    - `public int Gold { get; }`, `public int CurrentCharacter { get; }`, `public int CurrentPlatform { get; }`
    - `public event Action<int> GoldChanged;`
    - `public bool IsCharacterOwned(int index)`, `public bool IsPlatformOwned(int index)`
    - `public bool TrySelectCharacter(int index, int price)` — 미소유면 `Gold >= price`일 때만 차감·소유 처리. 성공하면 선택을 바꾸고 저장 후 `true`. 골드 부족이면 아무것도 바꾸지 않고 `false`
    - `public bool TrySelectPlatform(int index, int price)` — 같은 규칙
    - `public void AddGold(int amount)` — 더하고 저장, `GoldChanged` 발생
    - `public void ClearAll()` — 이 클래스가 쓰는 키 전부 `DeleteKey` 후 `Save`, 메모리 상태를 기본값으로

**저장 키 규칙(기존과 동일):**
- 골드 `Gold`. 캐릭터 i(1~4) 소유 `Option{i}`=1. 선택 캐릭터 `CurrentCharacterIndex`.
- 플랫폼 1 소유는 `PurchasedPlatformSkin1`=1 **또는** `PlatformOption1`=1이면 소유로 읽는다(기존 코드가 두 키에 나눠 썼음). 쓸 때는 둘 다 1로 쓴다. 선택 플랫폼 `PlatformSkin`.
- 인덱스 0(기본 개구리, 우물 플랫폼)은 항상 소유, 가격 무시.
- 범위 밖 인덱스는 `ArgumentOutOfRangeException`. 저장된 선택 인덱스가 범위 밖이면 0으로 읽는다.

**asmdef 내용:**
- `Game.Core.asmdef`: `{"name": "Game.Core", "rootNamespace": "", "references": [], "autoReferenced": true}`
- `Game.Core.Tests.asmdef`: `name "Game.Core.Tests"`, `references ["Game.Core", "UnityEngine.TestRunner", "UnityEditor.TestRunner"]`, `includePlatforms ["Editor"]`, `overrideReferences true`, `precompiledReferences ["nunit.framework.dll"]`, `defineConstraints ["UNITY_INCLUDE_TESTS"]`, `autoReferenced false`

- [ ] **Step 1: 테스트 작성** — `FakeSaveStore`는 `Dictionary<string,int>`와 `public int SaveCount`를 가진다. `ShopStateTests`:

```csharp
[Test] public void Load_EmptyStore_DefaultsToZeroGoldAndIndexZero()
// Gold==0, CurrentCharacter==0, CurrentPlatform==0, IsCharacterOwned(0), IsPlatformOwned(0), !IsCharacterOwned(1)

[Test] public void Load_LegacyKeys_RestoresOwnershipAndSelection()
// store: Gold=120, Option2=1, Option4=1, CurrentCharacterIndex=4, PlatformOption1=1, PlatformSkin=1
// → Gold==120, IsCharacterOwned(2), IsCharacterOwned(4), !IsCharacterOwned(1), CurrentCharacter==4, IsPlatformOwned(1), CurrentPlatform==1

[Test] public void Load_OnlyPurchasedPlatformSkin1_PlatformOwned()
// store: PurchasedPlatformSkin1=1 → IsPlatformOwned(1)

[Test] public void SelectCharacter_Unowned_ChargesAndPersistsGold()
// Gold=500 → TrySelectCharacter(4, 300)==true; Gold==200; store["Gold"]==200; store["Option4"]==1;
// store["CurrentCharacterIndex"]==4; SaveCount>=1; new ShopState(store).Gold==200

[Test] public void SelectCharacter_Owned_DoesNotChargeAgain()
// Gold=500, Option1=1 → TrySelectCharacter(1, 50)==true; Gold==500; CurrentCharacter==1

[Test] public void SelectCharacter_NotEnoughGold_ReturnsFalseAndKeepsState()
// Gold=40 → TrySelectCharacter(1, 50)==false; Gold==40; CurrentCharacter==0; !IsCharacterOwned(1); SaveCount==0

[Test] public void SelectCharacter_IndexZero_IsFree()
// Gold=0, CurrentCharacterIndex=2, Option2=1 → TrySelectCharacter(0, 999)==true; Gold==0; CurrentCharacter==0

[Test] public void SelectPlatform_Unowned_ChargesAndPersists()
// Gold=300 → TrySelectPlatform(1, 200)==true; store["Gold"]==100; store["PurchasedPlatformSkin1"]==1; store["PlatformOption1"]==1; store["PlatformSkin"]==1

[Test] public void Select_OutOfRange_Throws()
// TrySelectCharacter(5, 0), TrySelectPlatform(2, 0) → ArgumentOutOfRangeException

[Test] public void AddGold_PersistsAndRaisesEvent()
// AddGold(30) → Gold==30, store["Gold"]==30, GoldChanged 인자 30으로 1회

[Test] public void ClearAll_RemovesKeysAndResetsState()
// 구매 후 ClearAll → Gold==0, CurrentCharacter==0, !IsCharacterOwned(1), store에 "Gold"/"Option1" 키 없음
```

- [ ] **Step 2: 실패 확인** — Test Runner(EditMode)에서 실행. 기대: `ShopState`가 없어 컴파일 에러.
- [ ] **Step 3: 구현** — `ISaveStore`, `PlayerPrefsSaveStore`, `ShopState`를 위 Interfaces대로 작성. 소유 상태는 `bool[]` 두 개로 들고, 쓰는 메서드는 키 기록 → `Save()` → 필요하면 `GoldChanged` 순서.
- [ ] **Step 4: 통과 확인** — EditMode 전체 통과(11개).
- [ ] **Step 5: 커밋** — `git add Assets/01_Script/Core Assets/Tests` (`.meta` 포함) → `git commit -m "[Feat] 상점·저장 로직을 ShopState로 분리하고 테스트 추가"`

---

### Task 3: `GameManager`·상점 UI를 `ShopState`로 연결 (골드 저장 버그 수정)

**Files:**
- Modify: `Assets/01_Script/Managers/GameManager.cs` (Awake 9-37, 상태 43-71, TriggerGameOver 101-105, 키 상수 122-135, ClearPlayerPrefs 154-176, OnItemButtonClick/OnPlatformItemButtonClick 186-287, AddScor123e 312-316)
- Modify: `Assets/01_Script/UI/UI_Market.cs` (OnCharactorButtonClick, OnPlatformButtonClick, UpdateMarketItem)
- Modify: `Assets/01_Script/UI/UIManager.cs:172-184`
- Modify: `Assets/01_Script/Character/FrogController.cs:76, 92`
- Modify: `Assets/Editor/GameManagerEditor.cs` (다이얼로그 문구만)

**Interfaces:**
- Consumes: Task 2의 `ShopState`, `PlayerPrefsSaveStore`
- Produces:
  - `GameManager.Shop` (`public ShopState Shop { get; private set; }`) — UI가 소유·선택·골드를 읽는 곳
  - `GameManager.Gold => Shop.Gold` (기존 읽기 코드 유지용)
  - `public bool SelectCharacter(int index, int price)`, `public bool SelectPlatform(int index, int price)` — 성공 시 각각 `OnCharacterSkinChanged((FrogController.SkinType)index)`, `OnBackgroundSkinChanged`/`OnPlatformSkinChanged`를 발생
  - `UIManager.OnCharactorButtonClick(int index, int price)`, `UIManager.OnPlatformButtonClick(int index, int price)`
  - `FrogController.SkinType { GreenFrog = 0, PinkFrog = 1, Cat = 2, Armadillo = 3, Spider = 4 }` (가격과 분리)

- [ ] **Step 1: `GameManager` 축소** — `Awake`에서 `Shop = new ShopState(new PlayerPrefsSaveStore())`, `Shop.GoldChanged += g => OnGoldChanged?.Invoke(g)`. 삭제: `Skin`, `PlatformSkin` setter 로직, `Option1~4`, `PlatformOption1`, `IsPurchased`, `IsPurchasedPlatform`, `KeyGold`/`KeySkin`/`KeyOption*`/`KeyHasPSkin`/`KeyPSkin`/`KeyCurrentCharacterIndex`/`KeyPlatformOption1` 상수, `OnItemButtonClick`, `OnPlatformItemButtonClick`. (`AddScor123e`, `Test1234`는 프리팹 연결 때문에 Task 5에서 지운다. 남겨 둘 동안 `AddScor123e` 본문은 `Shop.AddGold(100)`으로 바꾼다.) `PlatformSkin`은 `=> Shop.CurrentPlatform`, `CurrentCharacterIndex`는 `=> Shop.CurrentCharacter`로 남긴다(`PlatformPooling`, `BackgroundManager`가 읽음). `TriggerGameOver`의 골드 적립은 `Shop.AddGold(CurrentScore)`. `ClearPlayerPrefs`는 `Shop.ClearAll()` + `HighScore`/`MuteBgm`/`MuteSfx`/`Skin` 키 삭제 + `Save()`.

- [ ] **Step 2: `FrogController`** — enum 값을 0~4 순번으로 바꾸고, 92행을 `(SkinType)GameManager.I.CurrentCharacterIndex`로. `skinAssets[0..4]` 순서와 enum 순서가 같은지 `ChangeCharacterSkin` 분기로 확인. 기존 `Skin` 키(가격 값)는 더 이상 읽지 않는다 — 구버전도 `CurrentCharacterIndex`를 함께 저장해 왔으므로 정보 손실 없음.

- [ ] **Step 3: `UIManager`·`UI_Market`** — `UI_Market`은 `KeyValuePair` 대신 `_manager.OnCharactorButtonClick(idx, CharacterCosts[idx])` / `OnPlatformButtonClick(idx, PlatformCosts[idx])` 호출(이름 문자열 `"구름 플랫폼"` 비교 제거). `UpdateMarketItem`은 `GameManager.I.Shop`의 `IsCharacterOwned`/`IsPlatformOwned`/`CurrentCharacter`/`CurrentPlatform`을 읽는다. 가격 비교는 `ItemCost.text` 파싱 대신 `CharacterCosts[i]`/`PlatformCosts[i]`.

- [ ] **Step 4: 선택 표시 버그 수정** — `UpdateMarketItem` 첫 부분에서 모든 항목의 `Selected.SetActive(false)`, `Purchased.SetActive(false)`를 먼저 한 뒤 기존 규칙을 적용한다. (현재는 `Selected`를 끄는 코드가 없어 이전에 고른 항목에도 "선택됨"이 남는 것으로 보임 — Step 6에서 수정 전 동작을 먼저 확인할 것.)

- [ ] **Step 5: 컴파일·테스트** — Console 에러 0개, EditMode 테스트 전체 통과.

- [ ] **Step 6: 에디터 플레이 확인(사람)** — `GameManager` 인스펙터의 Clear Saved Data → 플레이로 골드 60 이상 모으기(또는 테스트 중에만 `PlayerPrefs` `Gold`를 500으로 세팅):
  1. 50짜리 캐릭터 구매 → 상점 골드 표시가 즉시 줄어듦
  2. 플레이 정지 → 다시 플레이 → 골드가 줄어든 값 그대로, 해당 캐릭터 "구매완료"
  3. 기본 개구리 ↔ 구매한 캐릭터를 번갈아 선택 → "선택됨" 표시가 한 항목에만 있음, 골드 변화 없음
  4. 구름 플랫폼도 1~2 반복, 배경·발판 스킨 바뀜
- [ ] **Step 7: 커밋** — `git commit -m "[Fix] 상점 구매 시 골드 차감이 저장되지 않던 문제 수정 및 상점 로직 정리"`

---

### Task 4: 이동 발판 속도 (TDD)

**Files:**
- Create: `Assets/01_Script/Core/MovingPlatformSpeed.cs`
- Create: `Assets/Tests/EditMode/MovingPlatformSpeedTests.cs`
- Modify: `Assets/01_Script/Platform/MovingPlatform.cs` (Start 44-48, OnBecameVisible 58-65, SetVelocity 91-97)

**Interfaces:**
- Produces: `public static class MovingPlatformSpeed { public const float Min = 2f; public const float Max = 10f; public const int StepFloors = 20; public const float StepMultiplier = 1.5f; public static float ForFloor(int floor); }` — 값은 결정 사항 D1

- [ ] **Step 1: 테스트 작성**

```csharp
[TestCase(10, 2f)] [TestCase(19, 2f)] [TestCase(20, 3f)] [TestCase(39, 3f)]
[TestCase(40, 4.5f)] [TestCase(60, 6.75f)] [TestCase(80, 10f)] [TestCase(500, 10f)]
public void ForFloor_StepsEveryTwentyFloors(int floor, float expected)
// Assert.That(MovingPlatformSpeed.ForFloor(floor), Is.EqualTo(expected).Within(1e-4f))

[Test] public void ForFloor_NegativeFloor_ReturnsMin()  // ForFloor(-1) == 2f
```

- [ ] **Step 2: 실패 확인** — 컴파일 에러(`MovingPlatformSpeed` 없음).
- [ ] **Step 3: 구현** — `Mathf` 대신 `System.Math` 사용 가능(어느 쪽이든 `Game.Core`는 UnityEngine 참조 허용). `Clamp(Min * Pow(StepMultiplier, floor / StepFloors), Min, Max)`, 음수 층은 0으로 취급.
- [ ] **Step 4: 통과 확인** — 9개 케이스 통과.
- [ ] **Step 5: `MovingPlatform` 연결** — `SetVelocity(int score)`는 `Velocity = MovingPlatformSpeed.ForFloor(score)`만 한다. `Start()`의 `Velocity = minVelocity` 삭제(생성 직후 `SetVelocity`를 덮어쓰던 원인). `OnEnable()`에서 `isMove = false; flag = 0;` — 풀에서 재사용될 때 이전 이동 상태가 남지 않게. 벽 충돌 시 `Velocity = -Velocity`는 유지(속도 크기는 `SetVelocity`가 매번 양수로 다시 정함).
- [ ] **Step 6: 에디터 확인(사람)** — `Water_Surface` 프리팹의 Base Speed Px를 임시로 0(저장하지 말 것)으로 두고 플레이. 20층 이후 이동 발판이 10~19층 것보다 눈에 띄게 빠른지 확인.
- [ ] **Step 7: 커밋** — `git commit -m "[Fix] 이동 발판 속도가 항상 2로 고정되던 문제 수정"`

---

### Task 5: 디버그 코드 정리

**Files:**
- Modify: `Assets/02_Resource/Prefab/UI.prefab` (에디터 작업)
- Modify: `Assets/01_Script/Managers/GameManager.cs` (`Test1234`, `AddScor123e` 삭제)

- [ ] **Step 1: 디버그 버튼 삭제(에디터 작업, 결정 사항 D3)** — `UI.prefab`을 열고 비활성 오브젝트 `Button`, `Button (1)` ~ `Button (10)` 11개 중 `OnClick`에 `GameManager.AddScor123e`가 연결된 것만 삭제. 확인: `grep -c "AddScor123e" Assets/02_Resource/Prefab/UI.prefab` → `0`.
- [ ] **Step 2: 메서드 삭제** — `GameManager`에서 `Test1234`, `AddScor123e` 삭제.
- [ ] **Step 3: 확인** — `grep -rn "AddScor123e\|Test1234" Assets` 결과 없음. 플레이해서 타이틀·상점·게임오버 화면 정상.
- [ ] **Step 4: 커밋** — `git commit -m "[Chore] 골드 치트 디버그 버튼과 테스트 메서드 제거"`

---

### Task 6: 물 상승 속도 값 정리

**Files:**
- Modify: `Assets/01_Script/Rain/RisingWater.cs:7-8`
- Modify(선택): `Assets/02_Resource/Prefab/Water_Surface.prefab` (에디터 작업)

- [ ] **Step 1: 코드 기본값 맞춤** — `baseSpeedPx = 8f`, `accelPerScore = 0.05f`로 바꿔 프리팹 값과 일치시키고, 주석에 "8px/s = 1유닛/s, 발판 간격 4유닛 → 한 층 4초"를 적는다.
- [ ] **Step 2: 값 조정(결정 사항 D2에서 새 값을 정한 경우만)** — 프리팹 `Water_Surface`의 `Base Speed Px`/`Accel Per Score`를 정한 값으로, Step 1의 코드 기본값도 같은 값으로.
- [ ] **Step 3: 에디터 확인(사람)** — 0점에서 가만히 있을 때 게임오버까지 걸리는 시간을 재서 기대 값과 맞는지 확인(현재 값 기준 15~20초).
- [ ] **Step 4: 커밋** — `git commit -m "[Chore] 물 상승 속도 코드 기본값을 프리팹 값과 일치"`

---

### Task 7: 마무리 검증

- [ ] **Step 1: 테스트** — EditMode 전체 통과(ShopState 11 + MovingPlatformSpeed 9).
- [ ] **Step 2: 구버전 저장 데이터 호환(사람)** — `main` 빌드에서 캐릭터 1개·구름 플랫폼을 산 상태를 만든 뒤(또는 PlayerPrefs에 해당 키를 직접 세팅) 이 브랜치로 플레이 → 골드·소유·선택이 그대로.
- [ ] **Step 3: WebGL 빌드(사람)** — 메모리 [[webgl-github-pages-deploy]] 절차대로 빌드 후 브라우저에서 구매 → 새로고침 → 골드 유지 확인.
- [ ] **Step 4: 남은 범위 밖 항목 기록** — 재현 못 한 의심 버그(벽 접촉 후 `isGrounded` 유지, 높이 점프 시 발판 생성 지연)는 이 계획에서 다루지 않음.
