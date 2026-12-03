

## ترقية هذه الجولة

تمت ترقية النسخة من نموذج أولي إلى بنية أكثر قابلية للصيانة. أضيف مدير حالات صريح للقائمة واللعب والإيقاف والزعيم والموت والنهاية، وقائمة رئيسية وظيفية، وقائمة إيقاف، وشاشات تحكم وائتمانات، وبنية إعدادات صوتية. أضيفت Audio Buses باسم Master وMusic وSFX وAmbient مع حفظ إعداداتها.

أصبح هجوم اللاعب يعتمد على `Area2D` و`CollisionShape2D` بدل فحص المسافة وحده، مع مؤثرات hit/dash/collectible قابلة لإعادة الاستخدام. أضيف wall jump، وAnimationPlayer لحركة idle، وسلوك أعداء بحالات patrol/detect/chase/attack/hurt/dead. الزعيم الآن يملك intro وtelegraph وattack وrecovery وstagger ومرحلتين، والبوابة لا تُفتح إلا بعد جمع الشظايا الثلاث فعليًا.

تمت إضافة حفظ بإصدار schema رقم 2 مع نسخة احتياطية `.bak`، والتحقق من البيانات، وحفظ checkpoint والتقدم والشظايا وحالة الزعيم. أضيفت أزرار لمس متعددة اللمس تظهر على شاشات اللمس فقط، مع بقاء لوحة المفاتيح والتحكم التقليدي متاحين. أضيف شيدر hit flash خفيف وهيكل مجلدات أصول منظم.

## نتيجة الاختبار بعد الترقية

تم تشغيل اختبار سلوكي فعلي، وليس اختبار وجود ملفات فقط، ونجح بنتيجة `16 passed, 0 failed`. الاختبار تحقق من إنشاء اللاعب، حالة القائمة، الضرر، الاستعادة عند الإحياء، الشظايا، cooldown الاندفاع، ضرر الزعيم، انتقال مرحلة الزعيم، وحجب إدخال اللاعب من القائمة. كما نجح استيراد Godot وsmoke run للمشهد دون أخطاء GDScript أو runtime errors.

## ما لم أزعم تنفيذه

لم أضع LimboAI أو Phantom Camera أو Dialogue Manager داخل المشروع كملفات غير مستخدمة. تم التحقق من توافق إصداراتها، ثم اختيار البدائل الأصلية المختبرة لأن نسخ إضافة GDExtension أو نظام حوار كامل دون استخدام فعلي سيزيد المخاطر ولا يحسن النسخة. التفاصيل والمراجع موجودة في `docs/TOOL_INTEGRATION.md`.

لا يوجد APK مختبر حتى الآن، لأن Android SDK وkeystore غير متوفرين في بيئة البناء. أزرار اللمس موجودة في الكود ومخفية تلقائيًا على سطح المكتب، لكن اختبارها على جهاز Android فعلي ما زال مطلوبًا بعد توفير SDK والقالب وتشغيل اللعبة على الجهاز.

## Visual Content Upgrade — Stage 12

- Added a high-resolution ruined-shore panorama.
- Added arch, crystal cluster, root bridge, and lantern environmental props.
- Expanded the encounter route with two additional enemy placements.
- Added ambient floating motes and atmospheric accents.
- Refined the player silhouette, mask, cloak, blade, and attack arcs.
- Added four additional region concept backgrounds for later level expansion.
- Stage 12 assets are under `assets/stage12/`.


## Stage 13 — Movement / Combat Feel Upgrade
This package adds double-jump, landing feedback, two-hit combo timing, dash direction locking, brief camera hit shake, enemy visual movement feedback, Sentinel phase-two attack variety, and expanded story beats. See `docs/STAGE13_INTEGRATION_REPORT.md` and `docs/STORY_AND_COMBAT_STAGE13.md`.
