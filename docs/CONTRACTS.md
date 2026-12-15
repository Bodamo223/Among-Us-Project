# عقود الأنظمة الأساسية (Core Contracts — T01)

هذا المستند يوثّق العقود البرمجية الأساسية (`Enums` و`Constants` و`Classes` و`Method Signatures`) التي تعتمد عليها بقية المهام (`T02`–`T13`)، وفق `GDD.md` v1.1 و`ARCHITECTURE.md` v1.1.

---

## 1. الأنواع والثوابت (`Assets/Scripts/Core/GameTypes.cs`)

### `Enums`
- **`Role`**: `Crewmate`, `Impostor`, `Doctor`
- **`CharacterStatus`**: `Alive`, `Killed`, `Ejected`
- **`GameState`**: `Intro`, `Playing`, `Voting`, `MeetingResult`, `GameOver`
- **`BotState`**: `Idle`, `Moving`, `PerformingTask`, `Reviving`, `Voting`, `Dead`
- **`TaskType`**: `Wiring`, `SwipeCard`, `Download`, `Towels`
- **`Team`**: `Crewmates`, `Impostors`

### `GameConstants` (`public static class`)
| Constant | Value | الاستخدام |
|---|---:|---|
| `SkipVoteId` | `-1` | معرف خيار `Skip` في التصويت |
| `ActionRange` | `1.5f` | مسافة `Kill` و`Report` و`Revive` |
| `ReviveDuration` | `3f` | مدة عملية الإحياء بالثواني |
| `VotingDuration` | `30f` | الحد الأقصى لمدة التصويت |
| `MeetingResultDuration` | `3f` | مدة عرض نتيجة التصويت |
| `CutsceneDuration` | `3f` | مدة `Cutscene` بداية المستوى |
| `RoleRevealDuration` | `2f` | مدة شاشة `Role Reveal` |
| `DefaultPlayerSpeed` | `4f` | سرعة حركة اللاعب البشري |
| `ScoreTowel` | `10` | نقاط جمع منشفة واحدة |
| `ScoreTaskComplete` | `50` | نقاط إكمال مهمة |
| `ScoreKill` | `100` | نقاط القتل للـ `Impostor` البشري |
| `ScoreRevive` | `150` | نقاط الإحياء للـ `Doctor` البشري |
| `ScoreWin` | `500` | مكافأة الفوز لمرة واحدة |
| `MaxPlayerNameLength` | `15` | الحد الأقصى لطول اسم اللاعب |

---

## 2. إعدادات المباراة (`Assets/Scripts/Core/GameConfiguration.cs`)

`public static class GameConfiguration` — تحفظ إعدادات المباراة عند الانتقال من `MainMenu` إلى مشاهد المستويات:
- **Properties**:
  - `SelectedLevel` (الافتراضي `1`)
  - `TotalPlayers` (الافتراضي `6`)
  - `ImpostorCount` (الافتراضي `1`)
- **Methods**:
  - `bool IsValidLevel(int level)` — يقبل `1..3` فقط.
  - `bool IsValidConfiguration(int totalPlayers, int impostorCount)` — يقبل `totalPlayers` من `{6, 8, 10}` و`impostorCount` من `{1, 2, 3}`، ويرفض صراحةً `(6, 3)`.
  - `bool TrySetMatchConfiguration(int level, int totalPlayers, int impostorCount)` — يحدّث القيم فقط إذا كانت صالحة.
  - `void ResetToDefaults()` — يعيد القيم إلى `(1, 6, 1)`.

---

## 3. نموذج الشخصية (`Assets/Scripts/Characters/Character.cs`)

`public class Character : MonoBehaviour` — المصدر الوحيد للحقيقة (`Single Source of Truth`) لهوية الشخصية وحالتها:
- **Identity & State Properties**:
  - `Id` (`int`), `DisplayName` (`string`), `BodyColor` (`Color`), `BodyColorName` (`string`), `Role` (`Role`), `IsHuman` (`bool`), `Status` (`CharacterStatus`)
  - `Health` (`int`) — مشتق من `Status`: `100` إذا كان `Alive` و`0` غير ذلك.
  - `IsAlive` (`bool`) — `Status == CharacterStatus.Alive`.
  - `Team` (`Team`) — `Impostors` إذا كان `Role.Impostor`، و`Crewmates` لـ `Crewmate` و`Doctor`.
  - `KillCooldownRemaining` (`float`), `HasRevived` (`bool`), `EmergencyUsed` (`bool`).
- **Serialized Optional References**:
  - `bodyRenderer` (`SpriteRenderer`), `visorRenderer` (`SpriteRenderer`), `bodyCollider` (`Collider2D`), `characterAnimator` (`Animator`), `nameLabel` (`TMP_Text`).
- **Methods**:
  - `void Initialize(int id, string displayName, Color bodyColor, string bodyColorName, bool isHuman)`
  - `void AssignRole(Role role)`
  - `void SetNameColor(Color color)`
  - `void MarkKilled()`
  - `void MarkEjected()`
  - `void Revive(Vector3 revivePosition)`
  - `void SetKillCooldown(float cooldownSeconds)`
  - `void TickKillCooldown(float deltaTime)`
  - `void MarkReviveUsed()`
  - `void MarkEmergencyUsed()`
  - `void SetVisualActive(bool isActive)`
- **قاعدة الهوية**: يُمنع استخدام الاسم أو اللون كمفتاح للبحث أو المقارنة؛ يتم التعريف عبر `Id` فقط.

---

## 4. النقاط والإحصائيات (`Assets/Scripts/Core/ScoreManager.cs`)

`public class ScoreManager : MonoBehaviour` — يتتبع نقاط وإحصائيات اللاعب البشري فقط:
- **Properties**: `Score`, `TasksCompleted`, `KillsCount`, `RevivalsCount`, `VictoryBonusAwarded`.
- **Methods**:
  - `void ResetScore()`
  - `void AddTowelPickupPoints()` (`+10`)
  - `void AddTaskCompletedPoints()` (`+50` وزيادة `TasksCompleted`)
  - `void AddKillPoints()` (`+100` وزيادة `KillsCount`)
  - `void AddRevivePoints()` (`+150` وزيادة `RevivalsCount`)
  - `void AwardVictoryBonusOnce()` (`+500` مرة واحدة فقط عبر `VictoryBonusAwarded`)

---

## 5. فحص شروط الفوز (`Assets/Scripts/Core/WinConditionManager.cs`)

`public class WinConditionManager : MonoBehaviour` — يفحص الفوز دون تعديل الواجهة أو الحفظ:
- **Methods**:
  - `bool EvaluateWinner(List<Character> characters, int completedTasks, int requiredTasks, out Team winner)`
    - يرجع `false` إذا كانت القائمة فارغة أو `null`.
    - الأولوية المعتمدة:
      1. `livingCrewmates <= 0` ← يفوز `Team.Impostors` (له الأولوية على المهام).
      2. `livingImpostors <= 0` ← يفوز `Team.Crewmates`.
      3. `requiredTasks > 0 && completedTasks >= requiredTasks` ← يفوز `Team.Crewmates`.
  - `float CalculateTaskProgressPercent(int completedTasks, int requiredTasks)` — يرجع `0f` عند `requiredTasks <= 0` لتجنب القسمة على صفر، ومقيد بين `0..100`.

---

## 6. إعدادات المستوى (`Assets/Scripts/Levels/LevelSettings.cs`)

`public class LevelSettings : MonoBehaviour` — إعدادات المستوى ومراجع الخريطة عبر `Inspector`:
- **Serialized Fields & Read-Only Properties**:
  - `LevelNumber` (`1..3`), `LevelName`, `ThemeColor`, `CutsceneSprite`
  - `BotMoveSpeed`, `KillCooldown`, `TasksPerCrewmate`, `RoomCount`
  - `SpawnPoints` (`Transform[]`), `CentralHallPoint` (`Transform`)
- **Methods**:
  - `bool ValidateSettings()` — يتحقق من القيم والمراجع الأساسية ويسجل أخطاء واضحة في `Console` عند النقص.

---

## 7. منسق المباراة (`Assets/Scripts/Core/GameManager.cs`)

`public class GameManager : MonoBehaviour` — يدير دورة المباراة وحالتها دون استدعاء أنواع غير منفذة بعد:
- **Serialized References**: `levelSettings`, `scoreManager`, `winConditionManager`.
- **Properties**: `State`, `IsPaused`, `IsMatchInitialized`, `IsMatchEnded`, `HasWinner`, `Winner`, `Characters`, `HumanPlayer`, `CompletedTasks`, `RequiredTasks`, `CurrentLevelSettings`, `ScoreManager`.
- **Lifecycle & State Methods**:
  - `void InitializeMatch(List<Character> roster)` — يتحقق من الإعدادات، يصفر النقاط و`Time.timeScale = 1f`، يسجل اللاعبين، ويضبط `State = GameState.Intro` دون فحص الفوز.
  - `void BeginGameplay()` — ينقل الحالة من `Intro` إلى `Playing` ويضبط `KillCooldownRemaining` للـ `Impostors` من `LevelSettings.KillCooldown`.
  - `void SetPaused(bool paused)` — مسموح فقط في `Playing` و`Voting` و`MeetingResult`، ويحدّث `IsPaused` و`Time.timeScale`.
  - `void EnterVotingState()` — من `Playing` إلى `Voting`.
  - `void EnterMeetingResultState()` — من `Voting` إلى `MeetingResult`.
  - `void ResumePlayingAfterMeeting()` — من `MeetingResult` إلى `Playing`.
- **Action Callbacks**:
  - `void OnCharacterKilled(Character killer, Character victim, int completedTasks, int requiredTasks)`
  - `void OnCharacterRevived(Character doctor, Character revivedCharacter, int completedTasks, int requiredTasks)`
  - `void OnCharacterEjected(Character ejectedCharacter, int completedTasks, int requiredTasks)`
  - `void OnTaskCompleted(Character actor, int completedTasks, int requiredTasks)`
  - `void OnTowelPickedUp(Character actor)`
  - `void UpdateTaskProgress(int completedTasks, int requiredTasks)`
  - `void CheckAndHandleWinCondition()` — لا يعمل قبل التهيئة أو أثناء `Intro` أو بعد `GameOver`.
  - `void EndMatch(Team winner)` — يثبت النتيجة مرة واحدة فقط، يعيد `Time.timeScale = 1f`، ويمنح مكافأة الفوز إذا فاز فريق اللاعب البشري.
  - `Character GetCharacterById(int id)` — بحث بالمعرف فقط.

---

## 8. نقاط التكامل المؤجلة لـ `T13` (Deferred T13 Integration)

للحفاظ على استقلالية `T01` وعدم كسر الـ Compile قبل تنفيذ `T02`–`T12`:
1. **ربط المشهد في `Inspector`**: ربط `LevelSettings` و`ScoreManager` و`WinConditionManager` داخل `GameManager`، وربط `SpawnPoints` و`CentralHallPoint` في `LevelSettings`، وربط مكونات `Character` على الـ Prefabs.
2. **تشغيل `InitializeMatch` و`BeginGameplay`**: يتم استدعاء `InitializeMatch(roster)` بعد `CharacterSpawner` و`RoleAssigner`، ثم استدعاء `BeginGameplay()` بعد انتهاء `CutsceneController` و`RoleRevealUI`.
3. **ربط أنظمة اللعب**:
   - `KillSystem` يستدعي `GameManager.OnCharacterKilled(...)`
   - `ReviveSystem` يستدعي `GameManager.OnCharacterRevived(...)`
   - `MeetingManager` يستدعي `EnterVotingState()` و`EnterMeetingResultState()` و`OnCharacterEjected(...)` و`ResumePlayingAfterMeeting()`
   - `TaskManager` يستدعي `OnTaskCompleted(...)` و`OnTowelPickedUp(...)` و`UpdateTaskProgress(...)`
4. **فتح المستوى التالي وتحديث الواجهات**: عند `GameState.GameOver`، يتم استدعاء `LevelManager` لفتح المستوى التالي عند الفوز وعرض `GameOverUI`.
