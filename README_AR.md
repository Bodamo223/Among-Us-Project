# تشغيل Antigravity Engineering Framework

الحزمة جاهزة كملفات إعداد للمشروع، وليست لعبة Unity جاهزة. المستندات الثلاثة v1.1 مرفقة كما هي. لم نغير قواعد اللعبة.

## التثبيت
1. افتح أو أنشئ مشروع Unity 2D في Unity Hub. إذا لديك مشروع بالفعل لا تنشئ مشروعًا جديدًا ولا تغير إصداره.
2. فك ضغط الحزمة وانقل محتوياتها إلى Root المشروع، نفس المكان الذي يحتوي على Assets وPackages وProjectSettings. تأكد من نقل المجلد المخفي `.agents`. إذا يوجد AGENTS.md أو ملفات بنفس الاسم راجع الفرق قبل الدمج ولا تستبدل عملك.
3. افتح Root المشروع في Antigravity App أو IDE. في App استخدم Software Engineering layout إذا تحتاج Worktrees. استخدم Git محليًا مع تجاهل Library/Temp/Logs/obj والاحتفاظ بملفات .meta. لا ترفع المشروع على GitHub إلا إذا قررت ذلك.
4. راجع Customizations للتأكد من ظهور Skills وAgents. افتح `tasks/START_PROMPT.txt` وانسخ محتواه في المحادثة (Local mode). اختار engineering-orchestrator إذا ظهر ضمن قائمة Agents. أول مهمة T00 فحص فقط؛ بعدها وافق على خطة Foundation.
5. بعد الموافقة اطلب: `Use engineering-workflow. Plan the next eligible batch from tasks/queue.json and stop for approval.` بعد اعتماد الخطة اطلب تنفيذ الدفعة المعتمدة. لا تبدأ كل المهام دفعة واحدة.

## الملفات
- AGENTS.md: قواعد ملزمة للـ Agents كتعليمات، وليست قيودًا أمنية مفروضة برمجيًا.
- .agents/skills: 8 Skills للتخطيط والتنفيذ والمراجعة والاختبار والتسليم والتنسيق.
- .agents/agents: 10 أدوار قابلة للاكتشاف حسب إصدار Antigravity. Orchestrator واحد يدير الفريق؛ باقي الأدوار تُستدعى عند الحاجة وليس كلها في وقت واحد.
- tasks/queue.json: 18 مهمة واعتمادياتها ومسؤولياتها وحالتها. كل المهام تبدأ pending. الملف ليس Native Queue؛ Orchestrator يحدثه بعد التحقق.
- tasks/WORKFLOW.md: سياسة التنفيذ والـ Worktrees والـ Quality Gates.
- tasks/TEST_MATRIX.md: سيناريوهات التحقق، كل الاختبارات تبدأ NOT RUN.
- docs/: GDD وArchitecture وRequirements Validation باللغة العربية.

## طريقة التنفيذ
الأولوية Level 1 قابلة للعب ثم الخريطتان الأخريان بنفس الكود. عاملان كحد أقصى للتعديلات المستقلة، وAgent واحد فقط لربط Unity Scenes وPrefabs. يمكن تفعيل تنفيذ متوازٍ محدود في App/CLI باستخدام `/run-workflow` بعد مراجعة السكربت الذي ينشئه Antigravity والتأكد من Worktrees منفصلة. لو الخاصية غير متاحة في الإصدار، استخدم محادثات منفصلة أو تنفيذ متتابع. لا نحتاج خدمة Queue أو Scheduler أو Hooks أو Automation دائم في هذه المرحلة.

الـ Quality Gates: Foundation ثم Level 1 playable ثم Three Levels ثم Delivery. لا يعتبر المشروع مكتملًا لمجرد أن الكود موجود. تحتاج Unity Compile وPlay Mode وBuild فعليًا. أي اختبار غير متاح يسجل NOT RUN، وتبقى نقاط Health وSkybox وBusiness Model بحاجة لتأكيد تقييم المادة. لم نفحص جهازك أو نسخة Antigravity أو Unity أو الأصول الفعلية. أسماء الفريق غير متوفرة حتى الآن. لن نضيف ميزات خارج النطاق.

## مراجع Antigravity
- https://antigravity.google/docs/rules/
- https://antigravity.google/docs/skills/
- https://antigravity.google/docs/subagents/
- https://antigravity.google/docs/dynamic-workflows/
- https://antigravity.google/docs/projects/
