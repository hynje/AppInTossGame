# 캐릭터 스킨 ScriptableObject 전환 설계

- 상태: 승인됨 (2026-12-31). 사용자가 직접 구현한다
- 구현 계획: `docs/superpowers/plans/2026-12-31-skin-scriptable-object.md`
- 브랜치: `refactor/skin-scriptable-object`
- 기존 계획과의 관계: `docs/superpowers/plans/2026-12-09-bugfix-and-refactor.md`의 Task 2·3을 이 문서가 대체한다.

## 1. 왜 바꾸나

목적은 **포트폴리오용 구조 개선**이다. 플레이어가 보는 게임은 그대로 두고, 무엇이 나아졌는지 숫자와 테스트로 보여줄 수 있어야 한다.

현재 문제는 세 가지다.

1. **가격이 곧 캐릭터 ID다.** `SkinType { PinkFrog = 50, Cat = 100, … }`이고 `GameManager`도 `kvp.Value == 50`으로 캐릭터를 구분한다. 가격만 바꿔도 구매가 깨진다.
2. **캐릭터 하나의 정보가 여러 파일에 흩어져 있다.** 이름·가격·아이콘은 `UI.prefab`, 스프라이트는 `Frog Character.prefab`, 효과음은 `FrogController`의 switch, 저장 키는 `GameManager`에 있다.
3. **구매 규칙을 따로 테스트할 수 없다.** 실제로 골드 차감이 저장되지 않는 버그가 있었다(`5543707`에서 수정).

| 작업 | 지금 고치는 곳 | 바꾼 뒤 |
|---|---|---|
| 캐릭터 추가 | `FrogController.cs`, `GameManager.cs`, `UI_Market.cs`, `Frog Character.prefab`, `UI.prefab` (새 효과음이면 `AudioBase.cs`, `AudioManager.prefab`도) | 스킨 에셋 1개 생성 + 카탈로그에 등록. **코드 0줄** |
| 가격 변경 | `UI.prefab`, `FrogController.cs`, `GameManager.cs` | 스킨 에셋의 숫자 1개 |

## 2. 범위

**한다**
- 캐릭터 스킨 정보를 ScriptableObject로 분리
- 골드·소유·선택 규칙을 `ShopState`로 분리하고 EditMode 테스트 추가
- 상점의 캐릭터 칸을 목록 개수만큼 생성

**하지 않는다**
- 플랫폼 스킨의 SO 전환. 구매 규칙만 `ShopState`로 옮기고 화면 전환 코드(`BackgroundManager`, `PlatformPooling`)는 그대로 둔다.
- 유지하기로 한 항목: 이동 발판 속도, 물 속도, 디버그 버튼 11개
- 상점 디자인, 가격, 조작감 변경

**이러면 실패다**
- 기존 플레이어의 골드·구매·선택이 사라지거나 바뀐다.
- 캐릭터를 추가할 때 여전히 코드를 고쳐야 한다.

## 3. 검토한 방법

| 방법 | 장단점 | 결정 |
|---|---|---|
| A. SO만 도입 | 가장 작다. 구매 규칙이 `GameManager`에 남아 테스트할 수 없다. | |
| **B. SO + `ShopState` + 테스트** | 정보·규칙·저장이 나뉘고 테스트로 증명할 수 있다. A보다 작업이 많다. | **선택** |
| C. B + 플랫폼 SO | 씬에 놓인 타일맵·Grid를 프리팹으로 바꿔야 해 위험이 크다. 스킨이 2개뿐이라 효과가 작다. | |

## 4. 바꾼 뒤의 구조

```
CharacterSkinData ×5 ─ CharacterCatalog      바뀌지 않는 정보 (에셋)
                            │
UI_Market ─ UIManager ─ GameManager ─ ShopState ─ ISaveStore ─ PlayerPrefs
 칸 표시                    │          구매 규칙      └ 테스트에서는 FakeSaveStore
                            └ OnCharacterSkinChanged(skin) → FrogController
```

### `CharacterSkinData` (SO)

| 필드 | 형식 | 용도 |
|---|---|---|
| `id` | `int` | 저장에 쓰는 고유 번호. **출시 후 바꾸지 않는다** |
| `displayName` | `string` | 상점 이름 |
| `price` | `int` | 가격 |
| `icon` | `Sprite` | 상점 그림 |
| `sprites` | `SpriteLibraryAsset` | 캐릭터 모습 |
| `pressSfx` | `AudioClip` | 누를 때 효과음 |

필드는 `[SerializeField] private`이고 읽기 전용 프로퍼티로 공개한다. 소유 여부나 현재 선택은 SO에 넣지 않는다. 에디터에서는 플레이 중 바꾼 값이 에셋에 남고, 빌드에서는 저장되지 않기 때문이다.

처음 만들 에셋 값은 현재와 같다.

| id | 이름 | 가격 | 스프라이트 | 효과음 |
|---|---|---|---|---|
| 0 | 청개구리 | 0 | Green Frog | crawk |
| 1 | 핑크개구리 | 50 | Pink Frog | crawk |
| 2 | 야옹이 | 100 | Cat | meow |
| 3 | 딜로 | 200 | Armadillo | armadillo |
| 4 | 스파이더 | 300 | Spider | spider |

### `CharacterCatalog` (SO)

- `IReadOnlyList<CharacterSkinData> Skins`: 이 순서가 상점 표시 순서다. 순서를 바꿔도 저장에는 영향이 없다.
- `CharacterSkinData FindById(int id)`: 없는 번호면 id 0(기본 개구리)을 돌려준다.
- `OnValidate`: 빈 항목, 중복 id, id 0 누락을 콘솔 오류로 알린다.

### `ShopState` (순수 C#)

```csharp
ShopState(ISaveStore store)
int  Gold / CurrentCharacterId / CurrentPlatformId
bool IsCharacterOwned(int id)
bool IsPlatformOwned(int id)
bool TrySelectCharacter(int id, int price)   // 골드가 부족하면 false, 상태는 그대로
bool TrySelectPlatform(int id, int price)
void AddGold(int amount)
void ClearAll(IEnumerable<int> characterIds)
```

- 미소유면 골드를 확인하고 차감 → 소유 → 선택을 모두 기록한 뒤 `Save()`를 한 번 부른다.
- 이미 소유했으면 가격과 상관없이 선택만 바꾼다.
- id 0은 항상 소유, 무료다. 음수 id나 음수 가격은 `ArgumentOutOfRangeException`이다.
- 캐릭터 개수를 모른다. 기존 계획의 `CharacterCount = 5`는 없앤다.

### 저장 데이터 호환

| 정보 | 키 | 규칙 |
|---|---|---|
| 골드 | `Gold` | 그대로 |
| 캐릭터 소유 | `Option{id}` | 기존 `Option1~4`와 같고, 새 캐릭터는 `Option5`부터 |
| 선택한 캐릭터 | `CurrentCharacterIndex` | 기존 순번 0~4가 새 id 0~4와 같다 |
| 플랫폼 소유 | `PurchasedPlatformSkin1`, `PlatformOption1` | 하나라도 1이면 소유. 쓸 때는 둘 다 쓴다 |
| 선택한 플랫폼 | `PlatformSkin` | 그대로 |
| (사용 중단) | `Skin` | 가격을 저장하던 키. 더 이상 읽거나 쓰지 않고, 전체 초기화 때만 지운다 |

키를 옮기는 변환 코드는 필요 없다. 이전 버전으로 되돌려도 골드와 소유는 유지되지만, 이전 버전은 `Skin`을 읽으므로 캐릭터를 다시 골라야 할 수 있다.

## 5. 고칠 곳

### 새로 만드는 파일

| 파일 | 내용 |
|---|---|
| `Assets/01_Script/Core/Game.Core.asmdef` | `Unity.2D.Animation.Runtime` 참조 |
| `Assets/01_Script/Core/ISaveStore.cs`, `PlayerPrefsSaveStore.cs` | 저장소 |
| `Assets/01_Script/Core/ShopState.cs` | 구매 규칙 |
| `Assets/01_Script/Core/CharacterSkinData.cs`, `CharacterCatalog.cs` | SO 정의 |
| `Assets/02_Resource/Data/Skins/*.asset` | 스킨 5개, 카탈로그 1개 |
| `Assets/Tests/EditMode/` | 테스트 asmdef, `FakeSaveStore`, `ShopStateTests`, `CharacterCatalogTests` |

별도 asmdef가 필요한 이유는 테스트 어셈블리가 기본 `Assembly-CSharp`를 참조할 수 없기 때문이다.

### 고치는 파일

| 파일 | 위치 | 변경 |
|---|---|---|
| `GameManager.cs` | 17~36, 63~71행 | `Option1~4`, `IsPurchased` 등 삭제. `ShopState` 생성, `[SerializeField] CharacterCatalog` 추가 |
| | 102~105행 | 골드 적립을 `Shop.AddGold`로 |
| | 122~135행 | 상점 관련 키 상수 삭제 |
| | 154~176행 | `Shop.ClearAll` 사용. **인스펙터 버튼은 플레이 중이 아닐 때도 눌리므로 `Shop`이 없으면 새로 만들어 지운다** |
| | 186~289행 | 가격 분기와 이름 switch 약 100줄을 `SelectCharacter(skin)`, `SelectPlatform(id, price)`로 교체 |
| | 314~318행 | `AddScor123e` 이름은 유지(프리팹 버튼 11개가 연결됨), 내용만 `Shop.AddGold(100)` |
| `FrogController.cs` | 73~76행 | `skinAssets`, `SkinType` 삭제. 현재 스킨을 `CharacterSkinData`로 보관 |
| | 91~94행 | `GameManager.I.CurrentSkin`으로 시작 |
| | 162~183행 | switch 대신 `sl.spriteLibraryAsset = skin.Sprites` |
| | 254~269행 | switch 대신 `AudioManager.PlaySfx(skin.PressSfx)` |
| `UI_Market.cs` | 13~21행 | 캐릭터 목록 3개 삭제. 플랫폼 목록은 유지 |
| | 76~99행 | 첫 칸을 복제해 카탈로그 개수만큼 칸 생성 |
| | 156~176행 | 텍스트를 숫자로 바꾸는 대신 스킨 또는 플랫폼 번호·가격 전달 |
| | 188~262행 | `Shop` 상태로 표시. 매번 `Selected`, `Purchased`를 먼저 끄고 다시 켠다 |
| `UIManager.cs` | 172~184행 | 두 콜백의 인자 변경 |
| `AudioManager.cs` | 129~140행 | `PlaySfx(AudioClip)` 추가. 기존 문자열 버전은 이것을 부른다 |
| `UI.prefab` | 캐릭터 상점 `Content` | 칸 5개 중 첫 칸만 남긴다 |
| `GameScene.unity` | `GameManager` | 카탈로그 연결 |

- `Content`에는 자동 정렬과 크기 맞춤 컴포넌트가 이미 있어 칸 위치를 계산하는 코드는 필요 없다.
- `GameManager`는 테스트 씬 4개에도 있다. 카탈로그가 비어 있으면 경고만 남기고 `Frog Character.prefab`의 기본 모습을 쓴다. 착지 튐 테스트 씬이 계속 돌아가야 하기 때문이다.
- CP949였던 파일 10개는 모두 UTF-8로 바꾸고, `UIManager.cs`와 `UI_Tutorial.cs`의 깨진 주석은 git 기록에서 원문을 찾아 복구했다.

## 6. 작업 순서

각 단계는 게임이 정상 동작하는 상태로 끝내고 따로 커밋한다.

| 단계 | 내용 | 끝났다는 기준 | 게임 영향 |
|---|---|---|---|
| 1 | 모든 스크립트를 UTF-8로 변환 (완료) | 코드 변화 없음, 한글 정상 | 없음 |
| 2 | `ShopState`, 저장소: 테스트를 먼저 쓰고 구현 | 테스트 13개(14건) 통과 | 없음 (아직 연결 안 함) |
| 3 | SO 정의, 에셋 6개 생성 | 에셋 검사 테스트 3개 통과 | 없음 |
| 4 | `FrogController`, `AudioManager`를 SO로 연결. `GameManager`에는 카탈로그와 `CurrentSkin`, 스킨 변경 이벤트만 먼저 추가 | 캐릭터 5종의 모습·소리가 이전과 같음 | 캐릭터 |
| 5 | `GameManager`, `UIManager`, `UI_Market`을 `ShopState`로 연결 | 구매·선택·저장 정상 | 상점 |
| 6 | 상점 칸 자동 생성, 프리팹의 남는 칸 삭제 | 5칸이 이전과 같게 보임 | 상점 화면 |
| 7 | 전체 확인 (7절) | 모두 통과 | |
| 8 | 6번째 캐릭터 추가 시연 | `.cs` 변경 0줄 | 병합하지 않음 |

2와 3은 서로 독립적이다. 4는 3이, 5는 2와 4가, 6은 5가 끝나야 한다. 문제가 생기면 마지막 단계의 커밋부터 차례로 되돌린다.

**Unity 에디터에서 할 일**
- 3단계: Create 메뉴로 에셋 6개 생성
- 4단계: `GameScene`의 `GameManager`에 카탈로그 연결
- 6단계: `UI.prefab`에서 남는 칸 4개 삭제
- 7단계: WebGL 빌드

## 7. 확인 방법

**자동 테스트: `ShopState` 13개**
1. 빈 저장소는 골드 0, 기본 캐릭터
2. 기존 저장 데이터를 그대로 읽음
3. 플랫폼 키가 하나만 있어도 소유
4. 구매하면 골드·소유·선택이 저장되고 다시 읽어도 같음 (**골드 저장 버그 재발 방지**)
5. 소유한 캐릭터는 다시 차감하지 않음
6. 구매한 뒤 **가격이 바뀌어도** 소유 유지
7. 골드가 부족하면 아무것도 바뀌지 않음
8. 골드가 가격과 같으면 구매 가능
9. id 0은 항상 무료
10. 플랫폼 구매 저장
11. 골드 적립 저장
12. 전체 초기화
13. 잘못된 id·가격은 예외

**자동 테스트: 실제 카탈로그 에셋 3개**
1. id 중복이 없고, id 0이 무료로 존재
2. 이름·아이콘·스프라이트·효과음이 모두 채워짐
3. 없는 id는 기본 캐릭터로 처리

**직접 확인**
- `main`에서 캐릭터와 구름 플랫폼을 산 저장 데이터로 이 브랜치를 실행해 골드·구매·선택이 같은지 확인
- 캐릭터 5종의 모습과 소리, 상점 화면을 `main`과 비교
- 새 WebGL 빌드에서 구매 → 새로고침 → 유지
- `LandingTestScene`이 이전처럼 동작

## 8. 구현하면서 정할 것

- 각 클래스의 내부 구현과 비공개 이름
- 카탈로그 누락 등 경고 문구
- 시연용 6번째 캐릭터의 그림 (새 그림이 없으면 기존 스프라이트 사용)
