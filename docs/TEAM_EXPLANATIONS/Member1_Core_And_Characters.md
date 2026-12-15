# Member 1: Core & Characters (`Assets/Scripts/Core/` & `Characters/`)

- **`GameTypes.cs`**: يضم كل الـ `Enums` (`Role`, `CharacterStatus`, `GameState`, `BotState`, `TaskType`, `Team`) وثوابت اللعبة في `GameConstants` (مثل مدى التفاعل `1.5f`، مدة الإحياء `3f`، مدة التصويت `30f`، والنقاط `10/50/100/150/500`).
- **`GameConfiguration.cs`**: يحفظ إعدادات المباراة المختارة (`SelectedLevel`, `TotalPlayers`, `ImpostorCount`) بين المشاهد، ويتحقق من قبول `6/8/10` لاعبين مع `1/2/3` Impostors مع رفض `(6, 3)` لمنع تساوي الفريقين من البداية.
- **`GameManager.cs`**: المنسق الرئيسي لدورة المباراة (`Intro -> Playing -> Voting -> MeetingResult -> GameOver`)، يدير `IsPaused` و`Time.timeScale`، يستقبل نتائج القتل والإحياء والاستبعاد والمهام، ويثبت الفائز مرة واحدة فقط.
- **`ScoreManager.cs`**: يحسب نقاط وإحصائيات اللاعب البشري فقط (`+10` منشفة، `+50` مهمة، `+100` قتل، `+150` إحياء، `+500` فوز مرة واحدة عبر `VictoryBonusAwarded`).
- **`WinConditionManager.cs`**: يفحص شروط الفوز بالترتيب المعتمد: (1) خروج آخر Crewmate -> فوز Impostors أولًا، (2) خروج كل Impostors -> فوز Crewmates، (3) اكتمال المهام المطلوبة (`requiredTasks > 0`) -> فوز Crewmates، مع حماية القسمة على صفر.
- **`MatchBootstrap.cs`**: يهيئ المباراة عند بدء كل مستوى: يعطل تصادم الشخصيات مع بعضها (`Physics2D.IgnoreLayerCollision(9, 9, true)`), يستدعي Spawner وRoleAssigner وTaskManager، يربط اللاعب والـ Bots بالأنظمة، ويبدأ Cutscene المقدمة.
- **`Character.cs`**: المصدر الوحيد لهوية وحالة كل شخصية (`Id`, `Role`, `Status`, `Health` = `100` حي / `0` ميت، `Team`, `KillCooldownRemaining`, `HasRevived`, `EmergencyUsed`).
- **`CharacterSpawner.cs`**: ينشئ اللاعب البشري (`Id = 0`) والـ Bots (`1..N-1`) على `SpawnPoints` عشوائية بأسماء وألوان فريدة من الـ 12 لونًا المعتمدة مع قراءة `PlayerPrefs`.
- **`RoleAssigner.cs`**: يوزع الأدوار عشوائيًا (عدد `ImpostorCount` ثم `Doctor` واحد بالضبط ثم `Crewmates`) ويلون أسماء زملاء Impostor بالأحمر للاعب البشري Impostor فقط.
