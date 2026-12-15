# Member 3: Tasks & Bot AI (`Assets/Scripts/Tasks/` & `Waypoint`/`BotMovement`/`BotController`)

- **`TaskAssignment.cs`**: كائن بيانات بسيط يربط `characterId` و`taskType` و`isCompleted` ومصفوفة `towelsCollected[4]` لحفظ حالة المناشف داخل المباراة.
- **`TaskLocation.cs`**: يحدد نوع المهمة (`TaskType`) وموقعها ومدى التفاعل `1.5f`.
- **`TaskManager.cs`**: يوزع مهام غير مكررة على كل Crewmate وDoctor ومهام وهمية للـ Impostors، ويحسب `completedTasks` و`requiredTasks` (يستبعد المهام غير المكتملة للموتى والمستبعدين ويعيدها عند الإحياء)، ويمنع تكرار نقاط المناشف (`+10`) أو نقاط المهمة (`+50`).
- **`WiringTask.cs` / `SwipeCardTask.cs` / `DownloadTask.cs` / `CollectTowelsTask.cs`**: الألعاب المصغرة الأربع (4 أسلاك بألوان مطابقة، سحب الكارت ضمن نافذة سرعة، تحميل 5 ثوانٍ، وجمع 4 مناشف مع حفظ حالة كل منشفة في `TaskManager`). المهام الثلاث الأولى تعاد من البداية إذا أغلقت قبل الاكتمال، بينما المناشف تحفظ تقدمها الجزئي دون تكرار النقاط.
- **`Waypoint.cs` & `BotMovement.cs`**: مسارات مرتبة من القاعة للغرف وبالعكس عبر `BuildPathToThisFromHall` و`BuildReversePathToHall`، وحركة `Rigidbody2D` في `FixedUpdate` بسرعة المستوى (`3 / 3.5 / 4`) مع التوقف الآمن عند الاجتماعات أو Pause أو الموت.
- **`BotController.cs`**: سلوك الـ Bots باستخدام `BotState` و`switch` بسيطة (`Idle` 1–3s، `Moving`، `PerformingTask` 5–10s، `Reviving`، `Voting`، `Dead`). Impostor يحاول القتل ويحاكي المهام، Doctor يعطي الأولوية للإحياء قبل الإبلاغ، والـ Bots لا تضغط زر الطوارئ وتصوت عشوائيًا بين الخيارات القانونية.
