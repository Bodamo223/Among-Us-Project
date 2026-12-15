# Member 2: Gameplay, Movement & Voting (`PlayerController`, `CameraFollow`, `Assets/Scripts/Gameplay/`)

- **`PlayerController.cs`**: يقرأ مدخلات الحركة (`WASD` / الأسهم) في `Update()`، يطبّع الحركة القطرية (`Normalize`)، ويحرك `Rigidbody2D` في `FixedUpdate()` بسرعة ثابتة (`4f`). يربط أزرار `E` (أقرب تفاعل صالح: مهمة أو زر طوارئ)، `K` (قتل)، `R` (إبلاغ)، `F` (إحياء)، و`Esc` (Pause)، ويتوقف تمامًا عند فتح مهمة أو أثناء الإحياء أو خارج حالة `Playing`.
- **`CameraFollow.cs`**: كاميرا Orthographic تتبع اللاعب البشري في `LateUpdate()`، وعند موته تتحول تلقائيًا لمتابعة شخصية حية (`Spectator`) وتعود للاعب إذا أحياه الـ Doctor.
- **`DeadBody.cs`**: يمثل الجثة في موقع القتل، يحتفظ بمرجع `Victim` و`IsRevivable` (تكون صالحة للإحياء فقط إذا مات بالقتل وليس بالاستبعاد).
- **`KillSystem.cs`**: ينقص `KillCooldownRemaining` أثناء `Playing` فقط، ويتحقق من القتل (Impostor حي، Cooldown `<= 0`، أقرب Crewmate حي ضمن `1.5f`، وعدم وجود حائط عبر `Physics2D.Linecast` على `wallsLayer`)، ثم يترك `DeadBody` ويحدث المهام و`GameManager`.
- **`ReviveSystem.cs`**: يتحقق من Doctor حي لم يستخدم الإحياء بعد أمام جثة صالحة ضمن `1.5f` بدون حائط، ويشغل عداد `3` ثوانٍ يتجمد مع `Pause` (`Time.deltaTime`) ويلغى دون استهلاك القدرة إذا مات الطبيب أو بدأ اجتماع أو ابتعد عن النطاق؛ وعند النجاح يعيد الشخصية بصحة `100%` ويستعيد مهامها.
- **`EmergencyButton.cs`**: يحدد موقع زر الطوارئ في Central Hall ومدى التفاعل `1.5f`.
- **`VotingManager.cs`**: يدير أصوات الأحياء (صوت واحد لكل `Id`، منع التصويت للنفس، `SkipVoteId = -1` كخيار مستقل)، ويحسب النتيجة (أعلى صوت منفرد يستبعد، والتعادل أو Skip أو صفر أصوات لا يستبعد أحدًا).
- **`MeetingManager.cs`**: يبدأ الاجتماع عند `TryReport` أو `TryEmergencyMeeting` (مرة واحدة لكل مشارك)، يغلق المهام المفتوحة، يدير مؤقت التصويت (`30s` أو انتهاء مبكر عند تصويت الجميع) ثم نتيجة التصويت (`3s`)، يزيل الجثث، ويعيد الأحياء إلى `SpawnPoints` إذا استمرت المباراة.
