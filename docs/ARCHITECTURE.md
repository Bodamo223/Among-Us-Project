# Software Architecture

## Among Us — Unity Course Project

- النسخة: 1.1 — التصميم المعماري المعتمد للتنفيذ ضمن التفويض الهندسي
- التاريخ: 15 ديسمبر 2026
- المرجع: `GDD.md` v1.1 و`REQUIREMENTS_VALIDATION.md` v1.1
- النطاق: لعبة 2D Single Player بثلاث خرائط، مع Bots وأدوار Crewmate وImpostor وDoctor.

هذا المستند يوضح كيف سنبني اللعبة. يظل GDD المرجع لقواعد اللعب. لا يتضمن هذا المستند كود اللعبة أو نتائج اختبارات فعلية.

## 1. القرار المعماري (Architecture Decision)

نستخدم Lightweight Component-Based Architecture، أي طريقة Unity المعتادة في بناء GameObjects وإضافة Components لها. كل Script له مسؤولية محددة، والأنظمة تستدعي بعضها باستخدام مراجع واضحة وMethods عادية.

- نفس Scripts وPrefabs في المستويات الثلاثة. الاختلاف في الخريطة وبيانات LevelSettings فقط.
- GameManager ينظم دورة المباراة، لكنه لا يحتوي على منطق كل الأنظمة.
- Character هو مصدر حالة كل شخصية، سواء Human أو Bot. لا نكرر قواعد القتل والإحياء والمهام داخل Controllers.
- لا نستخدم Event Bus أو Dependency Injection Container أو ECS أو Networking أو قاعدة بيانات أو Framework إضافي.
- نستخدم MonoBehaviour للـ Components، وenum للحالات، وList للبيانات المتغيرة، وclass عادي للبيانات الصغيرة.
- لا نضيف Interface أو Base Class أو Manager جديد إلا عندما يكون له احتياج مباشر. لا يشترط عدد محدد من الأسطر لكل Script؛ الأهم أن يمكن فهمه وشرحه.

### تصور العلاقات

```mermaid
flowchart TD
    Menu[MainMenu / Settings] --> Config[GameConfiguration]
    Config --> GM[GameManager]
    Settings[LevelSettings] --> GM
    GM --> Spawn[CharacterSpawner]
    GM --> Roles[RoleAssigner]
    GM --> Tasks[TaskManager]
    GM --> Meeting[MeetingManager]
    GM --> Win[WinConditionManager]
    GM --> Score[ScoreManager]
    GM --> Intro[CutsceneController / RoleRevealUI]
    Player[PlayerController] --> Char[Character]
    Bot[BotController / BotMovement] --> Char
    Player --> Kill[KillSystem]
    Bot --> Kill
    Player --> Revive[ReviveSystem]
    Bot --> Revive
    Player --> Tasks
    Bot --> Tasks
    Player --> Meeting
    Bot --> Meeting
    Kill --> GM
    Revive --> GM
    Tasks --> GM
    Meeting --> Voting[VotingManager]
    Meeting --> GM
    GM --> HUD[GameplayUI / GameOverUI]
    GM --> Progress[LevelManager]
```

الأسهم تمثل استدعاءً أو مرجعًا مهمًا، وليست كل العلاقات الممكنة. الرسم لا يعني أن GameManager ينشئ كل المكونات بنفسه؛ مكونات المشهد موجودة مسبقًا ويتم ربطها عبر Inspector.

## 2. تنظيم المشروع (Project Structure)

```text
AmongUs/
├── Assets/
│   ├── Scenes/
│   │   ├── MainMenu.unity
│   │   ├── Level1.unity
│   │   ├── Level2.unity
│   │   └── Level3.unity
│   ├── Scripts/
│   │   ├── Core/
│   │   ├── Characters/
│   │   ├── Gameplay/
│   │   ├── Tasks/
│   │   ├── Levels/
│   │   ├── UI/
│   │   └── Audio/
│   ├── Prefabs/
│   │   ├── Characters/
│   │   ├── Gameplay/
│   │   └── UI/
│   ├── Art/              # Characters, Maps, Objects, Tasks, UI, Cutscenes
│   ├── Animations/
│   └── Audio/            # Music, SoundEffects
├── Packages/
├── ProjectSettings/
├── docs/
│   ├── GDD.md
│   ├── REQUIREMENTS_VALIDATION.md
│   └── ARCHITECTURE.md
└── .gitignore
```

ملفات Antigravity وTask Queue تضاف في المرحلة التالية في Root المشروع، خارج Assets. لا توضع المستندات داخل Assets لكي لا يعاملها Unity كأصول للعبة. نحتفظ بملفات `.meta` في Git ولا نرفع Library أو Temp أو Logs أو obj أو مجلدات Build الناتجة.

## 3. المشاهد (Scene Architecture)

| Scene | مسؤوليتها |
|---|---|
| MainMenu | القائمة، اختيار المستوى، إعداد المباراة، Settings وHow to Play |
| Level1 | Spaceship، أربع غرف، LevelSettings للمستوى الأول |
| Level2 | Space Station، خمس غرف، LevelSettings للمستوى الثاني |
| Level3 | Alien Base، ست غرف، LevelSettings للمستوى الثالث |

كل Level Scene تستخدم نفس GameSystems Prefab ونفس GameplayCanvas Prefab، مع مراجع محلية للخريطة. لا يوجد Scene مستقل للتصويت أو المهام أو Game Over أو Cutscene؛ كلها Panels داخل المستوى.

### شكل Level Scene

```text
Level
├── GameSystems                 # shared prefab
│   ├── GameManager
│   ├── CharacterSpawner + RoleAssigner
│   ├── TaskManager + ScoreManager
│   ├── KillSystem + ReviveSystem
│   ├── MeetingManager + VotingManager
│   └── WinConditionManager
├── LevelSettings               # scene-specific settings and references
├── Map
│   ├── Background / Floor
│   ├── Walls                   # Collider2D, Walls layer
│   ├── CentralHall
│   │   └── EmergencyButton
│   ├── Rooms
│   │   ├── TaskLocations
│   │   └── Waypoints
│   └── SpawnPoints             # 10 positions, including meeting return
├── Characters                  # runtime instances
├── DeadBodies                  # runtime instances
├── MainCamera                  # orthographic + CameraFollow
├── GameplayCanvas             # shared prefab with panels
├── EventSystem
└── AudioManager
```

GameSystems وCanvas مكونات قابلة لإعادة الاستخدام. مراجع الخريطة المحلية (نقاط الظهور، أماكن المهام، المسارات) تربط من LevelSettings عند تهيئة المشهد؛ لا تحفظ مراجع Scene داخل Prefab Asset. يتحقق GameManager من المراجع المطلوبة قبل بدء المباراة، ويظهر خطأ واضح في Console عند نقصها.

## 4. بيانات المباراة (Data Model)

| البيانات | المالك | التفاصيل |
|---|---|---|
| Match configuration | GameConfiguration | level، totalPlayers، impostorCount؛ قيم static بسيطة تنتقل بين المشاهد فقط |
| Player settings | SettingsUI / PlayerPrefs | الاسم واللون ومستوى الموسيقى والمؤثرات |
| Level settings | LevelSettings | السرعة، cooldown، عدد المهام، مراجع الخريطة وصورة المقدمة |
| Active roster | GameManager | List<Character> لكل المشاركين، بمن فيهم الموتى والمستبعدون |
| Character | Character | id، name، color، role، isHuman، status، killCooldownRemaining، hasRevived، emergencyUsed |
| Task assignment | TaskManager | قائمة TaskAssignment: characterId، taskType، isCompleted، حالة المناشف الأربع (bool لكل منشفة أو IDs) |
| Body | DeadBody | مرجع Character المقتول، وموقع الجثة من Transform |
| Vote | VotingManager | صوت لكل voterId؛ targetId أو Skip، مع منع تكرار الصوت |
| Match score | ScoreManager | نقاط وإحصائيات اللاعب البشري فقط |
| Result | GameManager | الفريق الفائز بعد إنهاء المباراة؛ لا يتغير بعد تثبيته |

### Enums

- `Role`: Crewmate, Impostor, Doctor.
- `CharacterStatus`: Alive, Killed, Ejected.
- `GameState`: Intro, Playing, Voting, MeetingResult, GameOver.
- `BotState`: Idle, Moving, PerformingTask, Reviving, Voting, Dead.
- `TaskType`: Wiring, SwipeCard, Download, Towels.
- `Team`: Crewmates, Impostors.

Health لا يحتاج نظام Damage مستقل. `Health` ترجع 100 عندما status هو Alive، و0 في غير ذلك. Doctor ينتمي إلى Crewmates. الهوية id ثابتة خلال المباراة ولا تستخدم الأسماء أو الألوان كمفاتيح منطقية.

## 5. إدارة حالة المباراة (Game State)

```text
Intro (3s cutscene + 2s role reveal)
    ↓
Playing ───────────────→ GameOver
    ↓ report / emergency
Voting (30s max)
    ↓ all votes / timeout
MeetingResult (3s)
    ├── match continues → Playing
    └── match finished  → GameOver
```

- `GameManager.State` هو المرجع لمعرفة المرحلة الحالية. لا يقرر UI أو Bot حالة المباراة بمفرده.
- Pause عبارة عن `IsPaused` منفصلة عن GameState. يسمح بها أثناء اللعب والتصويت وعرض النتيجة الانتقالية، ولا تعمل أثناء Intro أو GameOver. تستخدم `Time.timeScale = 0` للإيقاف و1 عند الاستئناف أو قبل تغيير Scene. تستخدم واجهة Pause مدخلات UI العادية، وأي Fade داخلها يستخدم unscaled time إن وجد.
- Task Panel وRevival ليست مراحل للمباراة كلها. اللاعب يتوقف أثناءها، لكن Bots تظل تلعب. يظل اللاعب معرضًا للقتل أثناء المهمة.
- عند الخروج من Playing تتوقف سرعة Rigidbody2D وتتعطل الحركة والقدرات والمؤقتات المرتبطة باللعب. لا نعتمد على إخفاء الأزرار وحده لمنع تنفيذ Action.
- Kill Cooldown يتناقص فقط أثناء Playing وعدم Pause، ويبدأ بعد Role Reveal وليس أثناء Cutscene.
- GameOver حالة نهائية. يثبت الفائز مرة واحدة، ويتوقف اللعب وتضاف نقاط الفوز وتفتح المرحلة التالية مرة واحدة فقط.

## 6. Scripts & Responsibilities

القائمة تحدد الملكية قبل التنفيذ. لا تعني ضرورة إنشاء ملفات فارغة من البداية؛ ينشأ كل Script عند تنفيذ المهمة المرتبطة به. الأسماء أدناه مرجع مبدئي موحد للـ Agents.

### Core

| Script | المسؤولية |
|---|---|
| GameManager.cs | بدء المباراة، تسجيل الشخصيات، حالة المباراة، استقبال نتائج Actions، إنهاء المباراة |
| GameConfiguration.cs | إعدادات المباراة والتحقق من الخيارات 6/8/10 و1/2/3، ورفض 6 مع 3 |
| WinConditionManager.cs | فحص الفوز من قائمة الشخصيات وتقدم المهام وإرجاع الفريق الفائز إن وجد، دون تغيير UI أو الحفظ |
| ScoreManager.cs | النقاط والإحصائيات البشرية وتصفيرها عند بدء مباراة جديدة |

### Characters

| Script | المسؤولية |
|---|---|
| Character.cs | بيانات الشخصية وحالتها، مراجع SpriteRenderer وCollider2D وAnimator والاسم فوق الجسم، تغيير الحالة وتحديث المظهر |
| CharacterSpawner.cs | إنشاء اللاعب والـ Bots من Prefabs، واستخدام spawn points والأسماء والألوان الفريدة |
| RoleAssigner.cs | توزيع Impostors عشوائيًا ثم Doctor واحد ثم Crewmates |
| PlayerController.cs | قراءة لوحة المفاتيح، الحركة، طلب التفاعل والقتل والإحياء والإبلاغ |
| BotController.cs | اختيار السلوك باستخدام enum وswitch، وطلب Actions من نفس أنظمة اللاعب |
| BotMovement.cs | تنفيذ مسار محدد من Waypoints دون اتخاذ قرارات القتل أو المهام |
| Waypoint.cs | نقطة مسار تستخدم ضمن قائمة نقاط الغرفة المرتبة؛ لا تحتاج خوارزمية Graph أو A* |
| CameraFollow.cs | متابعة الشخصية البشرية أو شخصية حية عند Spectator |

### Gameplay

| Script | المسؤولية |
|---|---|
| KillSystem.cs | صلاحية القتل، المسافة، الحائط، cooldown، تنفيذ القتل وإرسال نتيجة ناجحة |
| ReviveSystem.cs | تحديد الجثة الصالحة، انتظار 3 ثوانٍ، إلغاء الإحياء أو إتمامه مرة واحدة |
| DeadBody.cs | ربط الجثة بالشخصية المقتولة؛ لا يقرر الإحياء أو الاجتماع |
| MeetingManager.cs | قبول التقرير أو زر الطوارئ، إدارة مرحلتي التصويت والنتائج وتنظيف الجثث وإعادة الأحياء للقاعة |
| EmergencyButton.cs | تعريف موقع زر الطوارئ وإرسال طلب الاجتماع |
| VotingManager.cs | استقبال الأصوات والتحقق منها وحساب النتيجة والتعادل وSkip |

### Tasks

| Script | المسؤولية |
|---|---|
| TaskManager.cs | توزيع المهام، حالات الإكمال، احتساب العدد المطلوب، فتح وإغلاق واجهات المهام |
| TaskLocation.cs | تعريف نوع المهمة وموقعها في الخريطة |
| WiringTask.cs | توصيل الأسلاك والتحقق من إكمال الأربعة |
| SwipeCardTask.cs | قياس سحب الكارت والتحقق من السرعة |
| DownloadTask.cs | التحميل لمدة 5 ثوانٍ وعرض التقدم |
| CollectTowelsTask.cs | جمع المناشف الأربعة وتسجيل كل منشفة مرة واحدة |

`TaskAssignment` class صغير قابل للقراءة يوضع في ملف TaskManager أو ملف مستقل إذا احتاج أكثر من Script الوصول إليه. لا نستخدم Inheritance Framework للـ Mini-games. كل Mini-game يبلغ TaskManager عند نجاحه.

### Levels, UI, Audio

| Script | المسؤولية |
|---|---|
| LevelSettings.cs | قيم المستوى ومراجع أماكنه عبر Inspector |
| LevelManager.cs | قراءة وحفظ HighestUnlockedLevel؛ يستخدم من MainMenu وGameManager، ويمكن أن يكون static helper |
| CutsceneController.cs | Fade وتقديم صورة وعنوان المستوى لمدة 3 ثوانٍ |
| RoleRevealUI.cs | عرض دور اللاعب لمدة ثانيتين |
| MainMenu.cs | أزرار القائمة والتنقل بين Panels وتحميل Scene |
| LevelSelectionUI.cs | عرض المستويات وحالة الفتح |
| SettingsUI.cs | الاسم واللون ومعاينتهما وحفظ الصوت؛ تخصيص الشخصية أثناء القائمة، الصوت فقط أثناء Pause |
| GameplayUI.cs | عرض Health وScore والمهام والدور وتوافر القدرات ورسالة Spectator |
| VotingUI.cs | عرض المشاركين والاختيار والتأكيد والعداد والنتيجة |
| PauseMenu.cs | إظهار القائمة وتوجيه طلبات Pause/Resume/Restart/Main Menu إلى GameManager |
| GameOverUI.cs | النتيجة والإحصائيات والمستوى المفتوح والأزرار |
| AudioManager.cs | تشغيل Music وSFX وضبطهما باستخدام AudioSource وAudioClip |

لا يوجد HealthManager أو CombatManager أو GhostManager أو InventoryManager. لا يوجد SaveManager إضافي؛ PlayerPrefs كافٍ. UI لا يغير حالات الشخصيات أو النقاط مباشرة، عدا إرسال طلبات للمكونات المسؤولة.

## 7. Prefab Architecture

| Prefab | Components / purpose |
|---|---|
| HumanPlayer | Character، PlayerController، Rigidbody2D، Collider2D، Animator، body sprite، visor sprite، name label |
| BotPlayer | Character، BotController، BotMovement، ونفس عناصر الشكل والفيزياء |
| CharacterVisual (اختياري كـ nested prefab) | رسومات الجسم والزجاج والاسم والـ Animations المشتركة لتجنب اختلاف الشكل بين Human وBot |
| DeadBody | DeadBody وSpriteRenderer؛ لا يتحرك ولا ينفذ Actions |
| TaskLocation | TaskLocation وعلامة مكان المهمة |
| EmergencyButton | EmergencyButton ومظهر الزر |
| GameSystems | مكونات الأنظمة المشتركة بين الخرائط |
| GameplayCanvas | HUD وTask Panels وVoting وSpectator وPause وGame Over وCutscene وRole Reveal |
| VotingCard | اسم الشخصية ولونها وحالتها وزر الاختيار |

نستخدم Rigidbody2D بدون Gravity مع تجميد دوران Z. الحركة في FixedUpdate وتطبيع الاتجاه القطري؛ إدخال اللاعب يقرأ في Update. الكاميرا Orthographic وتتابع الهدف في LateUpdate. يتم فصل لون الجسم عن زجاج الخوذة ولون الاسم. مراجع المكونات المحلية تضبط على Prefab أو عبر GetComponent مرة واحدة، لا كل Frame.

## 8. التواصل بين Scripts (Communication)

نعتمد Direct Method Calls و[SerializeField] references بدل Event Bus أو Service Locator. GameManager يربط مكونات المشهد مرة واحدة ويمرر بيانات البدء. الأنظمة تعيد نتيجة الطلب إلى Controller أو تستدعي GameManager بعد نجاح الحدث.

أسماء Methods التالية عقود مقترحة، وليست كودًا مكتملًا:

| Method | المسؤول |
|---|---|
| InitializeMatch() / BeginGameplay() | GameManager |
| TryKill(Character attacker) | KillSystem |
| TryStartRevive(Character doctor) | ReviveSystem |
| TryOpenTask(Character actor, TaskLocation location) | TaskManager |
| CompleteTask(Character actor, TaskType type) | TaskManager |
| TryReport(Character reporter) / TryEmergencyMeeting(Character actor) | MeetingManager |
| TryVote(int voterId, int targetId) | VotingManager؛ Skip له قيمة محجوزة |
| OnCharacterKilled / OnCharacterRevived / OnCharacterEjected / OnTaskCompleted | GameManager |
| CheckWinner() | WinConditionManager؛ لا يعلن النتيجة بنفسه |
| EndMatch(Team winner) | GameManager |

الـ Controllers لا يكتبون `status` أو `isCompleted` أو Score مباشرة. Character يغير حالته عندما يطلب منه النظام المسؤول؛ TaskManager هو الوحيد الذي يكمل أو يحسب المهام؛ ScoreManager هو الوحيد الذي يزيد النقاط؛ GameManager هو الذي يثبت نهاية المباراة. التحقق من الفوز يتم بعد اكتمال تحديث البيانات المرتبطة بالحدث، لا أثناء تحديث نصفها.

## 9. تدفق أهم العمليات (Data Flow)

### بدء مباراة

1. MainMenu يتحقق من اختيار مستوى مفتوح وإعدادات صحيحة. يحفظ الإعدادات في GameConfiguration ويحمّل Scene.
2. GameManager يقرأ LevelSettings والإعدادات، ويصفر النقاط والأنظمة المحلية.
3. CharacterSpawner ينشئ N مشاركين من 10 نقاط جاهزة، ويخصص أسماء وألوانًا لا تتكرر. اللاعب البشري واحد فقط.
4. RoleAssigner يختار Impostors دون تكرار ثم Doctor من الباقين. TaskManager يوزع المهام على Crewmates وDoctor ويجهز Fake Task List للـ Impostor لا تدخل في تقدم الفريق.
5. تظهر Cutscene 3 ثوانٍ ثم Role Reveal ثانيتين، ثم تبدأ الحركة وKill Cooldown.

### القتل والإحياء

```text
Controller → KillSystem (validate) → Character.Killed + DeadBody
           → GameManager → Task progress / human score / win check

Controller → ReviveSystem (validate, wait 3s, revalidate)
           → Character.Alive + remove DeadBody + consume revival
           → GameManager → Task progress / human score / win check
```

المسافة 1.5 Unity Units، ويستخدم Physics2D Linecast على Walls layer لمنع القتل عبر الحائط، وكذلك التقرير والإحياء كقرار تنفيذي. أثناء الإحياء يتوقف Doctor عن الحركة، ويعاد التحقق قبل الإكمال؛ الاجتماع أو موت الطبيب أو إزالة الجثة أو فقدان صلاحيتها أو الخروج من النطاق يلغي العملية. Pause يوقف الوقت ولا يستهلك القدرة. عند نجاح القتل أو الإحياء تسجل النتيجة مرة واحدة. Character يظل مسجلًا في roster عند الموت؛ نخفي جسمه واسمه ونعطل الحركة والتصادم بدل حذف مرجعه. عند الإحياء يعود إلى موقع الجثة، ويمسح أي Action قديم.

### المهام والنقاط

- تحتفظ TaskManager بكل TaskAssignment حتى نهاية المباراة؛ لا نحذف المهام عند الموت.
- Required = المكتملة من جميع Crewmates وDoctor + غير المكتملة للشخصيات الحية فقط. Completed = كل المكتملة. تحسب القيم من القائمة عند الحدث، بدل الحفاظ على عدة عدادات قابلة للتعارض.
- بعد الإحياء تصبح المهام غير المكتملة مطلوبة تلقائيًا لأن الشخصية حية مرة أخرى. لا تعاد نقاط المهام المكتملة. عند Required = 0 نتجنب القسمة على صفر ونطبق ترتيب شروط الفوز؛ موت آخر Crewmate له الأولوية.
- تجمع المناشف بترتيب ثابت بسيط أو بمعرف لكل منشفة؛ نخزن أي المناشف جمعت (أربع قيم bool أو قائمة IDs) حتى لا تتكرر +10 عند إعادة فتح Panel. تضاف +50 فقط عند إكمال المهمة لأول مرة.
- مهمة Bot تنتظر 5–10 ثوانٍ عند موقعها ثم تستخدم CompleteTask نفسها؛ لا تحصل على نقاط بشرية. تعاد الـ Mini-games غير المكتملة من البداية عند فتحها مجددًا، باستثناء حالة المناشف المحفوظة.
- تعرض HUD البيانات، ويمكن تحديث عداد Cooldown كل Frame للعرض فقط؛ لا يعاد فحص الفوز كل Frame.

### الاجتماع والتصويت

1. MeetingManager يتحقق أن صاحب الطلب حي والمرحلة Playing وأن المسافة/الزر صالحان. لا يبدأ اجتماع ثانٍ أثناء الأول.
2. الانتقال إلى Voting يوقف الحركة والقدرات ويفرغ Actions المؤقتة ويغلق Task Panels. يسجل VotingManager قائمة الأحياء ويبدأ 30 ثانية.
3. Human يؤكد بالماوس، وBots تختار عشوائيًا من الأحياء غير نفسها أو Skip. صوت واحد لكل ID، والوقت المنتهي دون صوت يعني امتناعًا.
4. الخيار صاحب أكبر عدد من الأصوات يفوز إذا كان منفردًا وليس Skip. التعادل أو Skip أو عدم وجود أصوات يعني عدم استبعاد أحد.
5. إذا استبعدت شخصية، تصبح Ejected ولا تنشأ جثة. تزال الجثث القديمة بعد الاجتماع، وتحسب المهام والفوز بعد الاستبعاد؛ تعرض نتيجة التصويت 3 ثوانٍ قبل GameOver أو الاستئناف.
6. إذا استمرت المباراة، يعود الأحياء لنقاط القاعة وتبدأ Bots اختيار Actions جديدة. تبقى Kill Cooldowns بالقيمة التي كانت قبل الاجتماع.

### نهاية المباراة

ترتيب الفحص: عدم وجود Crewmates أحياء → Impostors Win؛ ثم عدم وجود Impostors أحياء → Crewmates Win؛ ثم اكتمال كل المهام المطلوبة → Crewmates Win. حالة انعدام الفريقين لا تنشأ في العمليات المعتمدة؛ إن وجدت تعالج بالأولوية نفسها. لا تقبل Actions بعد تثبيت النتيجة. إذا فاز فريق اللاعب يضيف ScoreManager 500 ويفتح LevelManager المستوى التالي عند الحاجة. Restart وPlay Again يعيدان تحميل المستوى نفسه بنفس الأعداد مع توزيع جديد وتصفير حالة المباراة.

## 10. Bot Navigation بدون تعقيد

كل خريطة تتكون من Central Hall وممرات تصل إلى الغرف. نستفيد من هذا الشكل لتجنب A* وNavMesh وأي حزمة مسارات خارجية.

- نحدد نقطة مركزية ومسارًا مرتبًا لكل غرفة من القاعة إلى موقع المهمة عبر نقاط الممر. نقاط مستقيمة قصيرة لا تمر عبر الجدران.
- Bot داخل غرفة يخرج عبر مسارها بالعكس إلى القاعة، ثم يدخل مسار الوجهة التالية. يمكن تبديل الوجهة بعد وصوله للقاعة، لا في منتصف الممر، ما لم يقطع اجتماع أو موت الرحلة.
- BotMovement يتحرك إلى waypoint التالي بـ Rigidbody2D في FixedUpdate، ويبلغ BotController عندما يصل. الاتجاه والسرعة من LevelSettings.
- الشخصيات لا تعوق بعضها في الممرات: نستخدم Layers بحيث تصطدم بالجدران لا ببعضها. القدرات تعتمد على المسافة وفحص الجدار وليس تصادم الجسمين.
- يختار Crewmate وجهات عشوائية من مواقع المهام المتبقية أولًا، وعند انتهائها يختار غرفًا عشوائية. ذلك يضمن إمكانية إكمال المهام دون استراتيجية AI.
- Doctor يتحقق من الجثة الصالحة قبل Report. Impostor يتحقق من أقرب هدف صالح أثناء اللعب. للتقليل من الاجتماعات غير الضرورية لا تتخذ Bots قرار Emergency Button عشوائيًا؛ تبلغ عن الجثث فقط. حد الزر مرة واحدة يبقى محفوظًا لكل شخصية لو توسع النظام لاحقًا.
- بعد الموت أو الاجتماع أو الإحياء يعاد تحديد مسار Bot من نقطة مناسبة ومتصلة بمكانه؛ لا يبدأ حركة مباشرة عبر الحائط. يتم اختبار ذلك عند بناء الخرائط.

## 11. Level Settings & Persistence

| Property | Level1 | Level2 | Level3 |
|---|---:|---:|---:|
| Rooms | 4 | 5 | 6 |
| Bot movement speed | 3 | 3.5 | 4 |
| Kill cooldown (s) | 30 | 25 | 20 |
| Tasks per crewmate | 2 | 3 | 4 |

تضبط القيم داخل LevelSettings لكل Scene. Player speed ثابتة عبر Prefab، وتقترح قيمة بدء 4 Unity units/sec قابلة للضبط بالتجربة. كل خريطة تحتاج مواقع للأنواع الأربعة من المهام حتى لو لم يحصل كل لاعب عليها.

PlayerPrefs keys: `HighestUnlockedLevel` (int 1–3)، `PlayerName` (string)، `PlayerColor` (اسم اللون من القائمة)، `MusicVolume` و`SFXVolume` (float 0–1 داخليًا؛ تعرض الواجهة 0–100%). تحفظ عند تطبيق التغيير أو فتح مستوى، ولا نحفظ المباراة. الاسم يقص الفراغات ويعود إلى Player إذا أصبح فارغًا، مع حد 15 حرفًا. اختيار اللون لا يغير دور الشخصية. عند اختيار أسماء Bots نستبعد الاسم البشري ونمنع التكرار دون حساسية لحالة الحروف. أسماء Impostors الحمراء تتحدد حسب دور الإنسان لا حسب لون أجسام الشخصيات.

## 12. System Dependencies & Parallel Work

التقسيم الآتي لتجهيز Task Queue لاحقًا، وليس إذنًا ببدء تنفيذ غير منسق.

| Work package | يعتمد على | يمكن العمل بالتوازي مع |
|---|---|---|
| Core + Character data + LevelSettings | GDD and architecture | MainMenu layouts، artwork، initial map blockouts |
| Player movement + Camera | Character and scene collision contract | Bot navigation، map blockouts |
| Spawn + Role assignment | Character, configuration, spawn points | UI art، task minigame prototypes |
| TaskManager + TaskLocations | Character and core contracts | Kill/Revive logic in isolated files |
| Kill + Revive | Character status, game state, shared Action contracts | Task UI، menu/UI panels |
| Bot AI | Movement/waypoints, task/kill/revive/meeting APIs | Level art، menu and HUD layout |
| Meeting + Voting | Character roster, game state | Task minigames، level selection UI |
| Win + Score + Progress | Character/task contract and successful Action callbacks | Audio assets، cutscene art |
| Integration + Level prefabs | All relevant gameplay and UI contracts | Documentation drafts، asset license checks |

الأولوية: بناء Level1 playable end-to-end أولًا، ثم دمج الخريطتين الأخريين باستخدام نفس الأنظمة. يمكن تجهيز خرائط Level2 و3 كعمل مستقل أثناء برمجة Level1، لكن لا تنسخ كل الـ Scripts داخلها. لا نحتاج Agent مستقل لكل Script؛ يكفي عدد قليل من Agents يعملون على حزم مستقلة.

### Git / Unity Integration Rules

- لكل مهمة برمجية Branch/Worktree معزول عندما يعمل أكثر من Agent. لا يعدل وكيلان نفس الملف أو Scene أو Prefab Asset أو ProjectSettings بالتوازي.
- تكامل المشاهد وربط Inspector وBuild Settings مسؤولية Agent واحد بعد دمج حزم الكود. لا تعتمد على حل تعارض YAML تلقائيًا.
- اتفق أولًا على أسماء Enums والـ Methods ومسؤولية الملفات. التغييرات على العقود المشتركة تراجع قبل الدمج.
- استخدم نسخة Unity الموجودة بالمشروع، ولا تغير Packages أو Input System أو Render Pipeline دون سبب. احتفظ بملفات `.meta` عند نقل الأصول عبر Unity.
- قبل الدمج: Compile، مراجعة التغييرات، ثم اختبار السيناريو المتأثر. لا تعتبر ملف Scene أو Prefab مكتملًا لمجرد وجوده.

## 13. Quality Gates & Integration Tests

| Gate | المطلوب للمرور |
|---|---|
| Foundation | يفتح المشروع، لا Compile Errors، مراجع المشهد موجودة، إعدادات المباراة صحيحة |
| Playable Slice | Level1: حركة وتصادم، Spawn، أدوار، مهمة واحدة على الأقل، قتل وإحياء وتصويت ونهاية قابلة للتجربة |
| Core Complete | المهام الأربع والنقاط وCooldown والاجتماعات وحالات الموت والـ Doctor وBot behavior مكتملة |
| Three Levels | الخرائط الثلاث مختلفة، settings صحيحة، فتح وحفظ المستويات، cutscenes وإعادة اللعب |
| Delivery | Build يعمل، الصوت والإعدادات والواجهات مكتملة، اختبارات GDD AC-01 إلى AC-16، وشرح الكود قابل للقراءة |

اختبارات تكامل لا نتجاوزها: رفض 6/3؛ Doctor واحد؛ جسم أحمر لا يعني Impostor؛ منع Kill عبر الحائط؛ Pause أثناء Cooldown؛ انقطاع Revival عند اجتماع؛ عدم احتساب منشفة مرتين؛ احتساب المهام بعد الموت والإحياء؛ تعادل التصويت وSkip؛ إزالة الجثث؛ موت آخر Crewmate له الأولوية؛ إعلان نتيجة واحدة؛ Restart لا يحمل نقاطًا أو Time.timeScale قديمة؛ حفظ المستوى بعد إغلاق اللعبة؛ وعدم وجود أخطاء Console أثناء المسار الرئيسي. نبدأ باختبارات Play Mode اليدوية المنظمة، ونضيف اختبارات آلية للحسابات البسيطة إذا كان Unity Test Framework متاحًا دون تعقيد زائد.

## 14. قرارات تنفيذية حسمت لتقليل التعقيد

حسمت هذه النقاط ضمن الصلاحية المفوضة للتصميم؛ ليست تعديلات على أهداف اللعبة.

| النقطة | الاختيار |
|---|---|
| Revival range | 1.5 units مع فحص الحائط للتقرير والإحياء؛ إلغاء الإحياء إذا اختفت الجثة أو فقدت صلاحيتها أو مات Doctor أو بدأ اجتماع أو خرجت عن النطاق |
| Spectator | كاميرا تتابع شخصية حية، وتعود للبشري إذا أحياه الطبيب |
| E interaction | أقرب تفاعل صالح فقط؛ لا يفتح مهمتين أو اجتماعًا ومهمة في نفس اللحظة |
| Bot emergency | الحد مرة واحدة لكل شخصية؛ في السلوك الحالي يستخدم البشري الحي الزر، وBots لا تطلبه وتبلغ عن الجثث فقط |
| Timeout & Skip | الامتناع لا يعد صوتًا؛ Skip خيار مستقل؛ التعادل أو صفر أصوات لا يستبعد أحدًا |
| Towels | حالة كل منشفة تحفظ خلال المهمة في المباراة لمنع تكرار النقاط |
| Input | قراءة WASD/arrows وE/K/R/F/Esc عبر نظام الإدخال الموجود بالفعل؛ لا نمزج Input APIs بلا داعٍ |
| Settings أثناء المباراة | الصوت فقط؛ الاسم واللون يطبقان عند بدء المباراة التالية للحفاظ على الهوية الفريدة |
| Meeting interruptions | تلغى المهام المؤقتة والإحياء وتستأنف أنشطة Bots من جديد، مع حفظ المنجز فقط وحالة المناشف |

## 15. حدود التصميم والخطوة التالية

لم نفحص بعد مشروع Unity الفعلي أو إصدار المحرر أو Render Pipeline أو Input System أو Build Target أو الأصول المتاحة. لا ندعي أن هذه البنية تم تنفيذها أو اختبارها. يجب على Agent المرحلة الأولى فحص `ProjectSettings/ProjectVersion.txt` و`Packages/manifest.json` والمشاهد الحالية إن وجدت، ثم تطبيق الهيكل بدون ترقية غير مطلوبة.

تبقى ملاحظات التقييم كما هي في REQUIREMENTS_VALIDATION: صياغة Health/You Lose، Skybox في لعبة 2D، وBusiness Model. لا تعالج بتغيير Gameplay المعتمد دون سبب. يمكن إعداد Business Model بسيط خارج الكود عند الحاجة، واستخدام أصول فضائية مرخصة أو أصلية.

الخطوة التالية: إنشاء Antigravity Rules وSkills وWorkflow ثم Task Queue تعتمد على الحزم في القسم 12، مع Quality Gates من القسم 13. الأولوية دائمًا للعبة تعمل ويمكن لكل عضو شرحها، لا لعدد الـ Agents أو كثرة الملفات.

### سجل التحديث

- v1.0: التصميم المعماري الأول وتحديد قرارات التنفيذ الصغيرة.
- v1.1: مطابقة النسخة الجديدة من GDD، وتوحيد قواعد الإحياء والمهام والتصويت وزر الطوارئ؛ لا تغيير في نطاق اللعبة.
