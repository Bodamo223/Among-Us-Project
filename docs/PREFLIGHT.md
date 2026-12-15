# Preflight Report (T00)

## Among Us — Unity Course Project

- التاريخ: 15 ديسمبر 2026
- المهمة: `T00` — Inspect Unity project and plan foundation
- الحالة: مكتمل الفحص، وبانتظار موافقة صاحب المشروع على خطة الـ Foundation (`T01`) قبل بدء التنفيذ.

---

## 1. الحقائق المؤكدة (Verified Facts)

### بيئة Unity والإعدادات
- **Unity Version**: `2022.3.62f2` (`7670c08855a9`) حسب `ProjectSettings/ProjectVersion.txt`.
- **Unity Executable**: متوفر محليًا في المسار `C:\Program Files\Unity\Hub\Editor\2022.3.62f2\Editor\Unity.exe` (وتوجد نسخة أخرى `6000.6.10f1` لا تُستخدم لهذا المشروع).
- **Unity Editor Process**: لا يوجد أي Process لـ Unity يعمل حاليًا.
- **Render Pipeline**: Built-in Render Pipeline (2D)، حيث `m_CustomRenderPipeline: {fileID: 0}` في `ProjectSettings/GraphicsSettings.asset` ولا توجد حزمة URP.
- **Input System**: Legacy Input Manager (`activeInputHandler: 0` في `ProjectSettings/ProjectSettings.asset`)، وحزمة `com.unity.inputsystem` غير مثبتة.
- **Reference Resolution & Product Name**: `1920x1080` (نسبة 16:9)، و`productName: My project`.

### الحزم المثبتة (Packages — `Packages/manifest.json`)
- `com.unity.feature.2d`: `2.0.1`
- `com.unity.textmeshpro`: `3.0.7`
- `com.unity.ugui`: `1.0.0`
- `com.unity.test-framework`: `1.1.33`
- `com.unity.timeline`: `1.7.7`
- `com.unity.visualscripting`: `1.9.4`
- `com.unity.ide.visualstudio`: `2.0.22`
- `com.unity.ide.rider`: `3.0.36`
- `com.unity.collab-proxy`: `2.12.4`
- وحدات Unity القياسية: `physics2d`, `animation`, `audio`, `tilemap`, `ui`, وغيرها.

### المشاهد والأصول الحالية (Scenes & Assets)
- يحتوي مجلد `Assets/` حاليًا على `Assets/Scenes/SampleScene.unity` فقط (مع ملفات `.meta`).
- يحتوي `ProjectSettings/EditorBuildSettings.asset` على `Assets/Scenes/SampleScene.unity` فقط.
- لا توجد أي Scripts أو Prefabs أو Art أو Animations أو Audio أو Tests حتى الآن.

### إعدادات Git
- **Branch**: `main` على الـ Commit `22c1f64` (`chore: initialize Unity project and AI engineering framework`).
- **Working Tree**: نظيف (لا توجد تعديلات غير محفوظة).
- **Worktrees**: يوجد Worktree رئيسي واحد فقط (`C:/Users/kingt/Desktop/AmongUs_project/My project`).
- **Remote**: لا يوجد `remote` مضبوط محليًا (`git remote -v` فارغ).
- **gitignore**: ملف `.gitignore` قياسي لـ Unity يتجاهل `Library/` و`Temp/` و`Obj/` و`Logs/` و`UserSettings/` و`Build/` و`Builds/`.

### قدرات الاختبار (Testing Capabilities)
- حزمة `com.unity.test-framework` (`1.1.33`) مثبتة وجاهزة لاختبارات EditMode وPlayMode عبر Unity Test Runner أو عبر سطر الأوامر (`-batchmode -nographics -runTests`).
- لا يوجد مجلد `Assets/Tests/` أو ملفات `.asmdef` حاليًا؛ سنحتاج عند بدء الاختبارات الآلية إلى تنظيم `.asmdef` بسيط أو تشغيل اختبارات EditMode/PlayMode وفق الحاجة.

---

## 2. القرارات والملاحظات المعتمدة (Decisions & Caveats)

- **الالتزام بالبيئة الحالية**: نعمل على `Unity 2022.3.62f2` مع Built-in 2D Render Pipeline وLegacy Input Manager (`Input.GetAxisRaw` / `Input.GetKeyDown`) دون ترقية Unity أو تثبيت حزم إضافية أو تعديل `ProjectSettings` إلا بموافقة صريحة.
- **نقاط التحقق المفتوحة (Rubric Caveats — `docs/REQUIREMENTS_VALIDATION.md`)**:
  1. **Health / YOU LOSE!!!**: الالتزام بقواعد `GDD.md` v1.1 (100% حي، 0% ميت، 100% بعد الإحياء، والخسارة حسب نتيجة الفريق) مع توثيق الملاحظة للعرض على الـ TA.
  2. **Skybox**: اللعبة 2D وتستخدم خلفيات فضائية، مع إبقاء التحقق من اشتراط Unity Skybox حرفيًا مفتوحًا للـ TA.
  3. **Business Model**: غير مضاف داخل اللعبة؛ يمكن تجهيز صفحة قصيرة منفصلة لاحقًا عند التسليم إذا لزم.
- **أصول اللعبة والتراخيص (Asset Provenance)**: لا توجد أصول فنية أو صوتية حاليًا؛ أي أصل يُضاف في `T12` / `T14` / `T15` يجب أن يكون مرخصًا أو منتجًا محليًا مع توثيق مصدره في `docs/ASSET_LICENSES.md`.

---

## 3. المعوقات والمخاطر الحالية (Blockers & Risks)

- **لا توجد معوقات تقنية تمنع بدء `T01`**: بيئة Unity `2022.3.62f2`، الحزم المطلوبة (`2D`, `TextMeshPro`, `uGUI`, `Test Framework`)، وGit كلها جاهزة.
- **مخاطر يجب الانتباه لها لاحقًا**:
  - لا توجد أصول فنية أو صوتية جاهزة بعد (سيتم التعامل معها في `T12` وما بعدها).
  - عدم وجود `git remote` محلي يعني أن الحفظ حاليًا محلي فقط على الجهاز.
  - عند إنشاء Scripts في `T01`، يجب التأكد من عدم كسر الـ Compile (بدون مراجع لأنواع لم تُنشأ بعد).

---

## 4. خطة التأسيس المقترحة — Foundation Plan (`T01`)

بعد موافقتك، ستكون الخطوة التالية تنفيذ المهمة **`T01: Establish core contracts and match state`** بواسطة **`software-architect`** على فرع/Worktree مخصص (أو تسلسليًا على فرع عمل جديد بعد `main` دون المساس بـ `main` مباشرة):

### الملفات المملوكة في `T01`
- `Assets/Scripts/Core/GameTypes.cs` (الـ `enum`s: `Role`, `CharacterStatus`, `GameState`, `BotState`, `TaskType`, `Team`، وثوابت بسيطة مثل `SkipVoteId`).
- `Assets/Scripts/Core/GameConfiguration.cs` (إعدادات المباراة والتحقق من 6/8/10 و1/2/3، ومنع `6` مشاركين مع `3` Impostors).
- `Assets/Scripts/Core/GameManager.cs` (إدارة `GameState`، `IsPaused`، قائمة `Character`، استقبال نتائج Actions، إنهاء المباراة مرة واحدة).
- `Assets/Scripts/Core/ScoreManager.cs` (نقاط وإحصائيات اللاعب البشري فقط وتصفيرها عند بدء مباراة).
- `Assets/Scripts/Core/WinConditionManager.cs` (فحص شروط الفوز بالترتيب المعتمد في GDD/Architecture دون تعديل UI أو الحفظ).
- `Assets/Scripts/Characters/Character.cs` (الهوية `id`، الاسم، اللون، الدور، `isHuman`، `status`، `Health`، `killCooldownRemaining`، `hasRevived`، `emergencyUsed`، وتحديث المظهر).
- `Assets/Scripts/Levels/LevelSettings.cs` (إعدادات المستوى: سرعة البوت، Kill Cooldown، عدد المهام، ومراجع الخريطة عبر Inspector).
- `docs/CONTRACTS.md` (توثيق التوقيعات والـ APIs المتفق عليها بين الأنظمة والـ Callbacks المؤجلة للربط في `T13`).

### معايير القبول والتحقق لـ `T01`
- تغطية عقود `AC-01`, `AC-02`, `AC-10` على مستوى الكود والمنطق الأساسي.
- تجميع المشروع (Compile) بنجاح دون أخطاء ودون مراجع لأنواع غير موجودة بعد.
- التحقق من رفض `(6, 3)` وقبول الإعدادات الصالحة، وملكية الحالة والصحة والنقاط.
- مراجعة مستقلة (`code-reviewer`) قبل الدمج في فرع التكامل.

> **بانتظار موافقتك لاعتماد `T00` والبدء في `T01`.**
