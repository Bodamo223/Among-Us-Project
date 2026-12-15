# Member 4: UI, Levels & Audio (`Assets/Scripts/UI/`, `Levels/`, `Audio/`)

- **`LevelSettings.cs`**: يحفظ إعدادات كل مشهد (رقم المستوى، الاسم، اللون، صورة المقدمة، سرعة البوت، Kill Cooldown، عدد المهام، عدد الغرف، `SpawnPoints`، `CentralHallPoint`) مع دالة `ValidateSettings()`.
- **`LevelManager.cs`**: يدير فتح المستويات عبر `PlayerPrefs` (`HighestUnlockedLevel`, افتراضي `1`, من `1` إلى `3`)، يفتح المستوى التالي عند الفوز فقط، ويعيد `Time.timeScale = 1f` عند تحميل أي مشهد.
- **`CutsceneController.cs` & `RoleRevealUI.cs`**: مشهد المقدمة غير القابل للتخطي لمدة 3 ثوانٍ (`0.5s` Fade In، `2s` عرض الصورة والاسم، `0.5s` Fade Out) يليه عرض الدور لمدة ثانيتين (Cyan للـ Crewmate، Green للـ Doctor، Red للـ Impostor) قبل بدء اللعب والمؤقتات.
- **`MainMenu.cs` / `LevelSelectionUI.cs` / `SettingsUI.cs`**: القائمة الرئيسية، بطاقات المستويات (Locked/Unlocked)، إعداد المباراة (6/8/10 و1/2/3 مع رفض `6/3`)، وتخصيص الاسم (بحد 15 حرفًا، افتراضي `Player`) واللون (12 لونًا بـ HEX) ومستويات الصوت في `PlayerPrefs`، مع إخفاء التخصيص أثناء Pause.
- **`GameplayUI.cs` / `VotingUI.cs` / `PauseMenu.cs` / `GameOverUI.cs`**: واجهات العرض فقط (Health، Score، Team Task Progress، قائمة المهام، أزرار القدرات مع الاختصارات `[K]`/`[F]`/`[R]`/`[E]`، شاشة `YOU ARE DEAD`، بطاقات التصويت والنتائج، قائمة التوقف المؤقت، وشاشة `VICTORY` / `YOU LOSE!!!` مع الإحصائيات و`Play Again`).
- **`AudioManager.cs`**: يشغل الموسيقى والمؤثرات الصوتية عبر `AudioSource` مع قراءة `MusicVolume` و`SFXVolume` من `PlayerPrefs` وإيقاف صوت الخطوات أثناء الاجتماعات.
