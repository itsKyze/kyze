KYZE v1.0.0 — Windows NVIDIA (GTX 16 / RTX)
===========================================

NVIDIA GPUs only (GTX 16xx / RTX). AMD cards are not supported by this build.
No game files, code, assets, or shader caches are included.

بطاقات NVIDIA فقط (GTX 16xx / RTX). هذا البناء لا يدعم بطاقات AMD.
لا يتضمن هذا الإصدار أي ملفات لعبة أو شيفرة محمية أو أصول أو ذاكرة تظليل.

Tested & tuned on:
NVIDIA GeForce GTX 1650 4 GB | AMD Ryzen 5 5600G | 16 GB DDR4 RAM | Windows 10 Build 19045
(Ready-made presets in options.ini / launcher\settings-recommended.ini are tuned for this setup.)

Source & Releases: https://github.com/itsKyze/kyze (tag v1.0.0)
License: GPL-3.0-or-later

================================================================================
ENGLISH
================================================================================

FRESH INSTALL
1. Extract the entire KYZE-v1.0.0-NVIDIA-windows.zip archive into a clean folder
   (do not run files from inside WinRAR / 7-Zip).
   Do not extract over an older version — back up data\7952987A\saves first.
2. Run fix-nvidia-crash-ADMIN.cmd once as Administrator to raise the NVIDIA
   shader heap to 1024 MiB (prevents 0x887A0005 Device Removed crashes).
   Re-run it whenever you update or reinstall your NVIDIA driver.
3. Open KyzeLauncher.exe:
   - On first start, go to Installations and select your game folder
     (the folder containing game_scarlett_master.exe).
   - Check PC requirements on the home page and click Play.
   (First launch compiles GPU pipelines and shaders — wait until it reaches 100%.)
4. Without the launcher:
   - Run bin\configure.cmd once and enter the folder with game_scarlett_master.exe.
   - Start the game with kyze.cmd.

UPDATING
- Close the game and launcher first.
- Back up your saves from data\7952987A\saves.
- Extract the new release into a clean folder and copy your saves back.
- Do not copy old cache folders (cache-kyze\ or engine\cache\).

REQUIREMENTS & NOTES
- Memory: RAM + Windows page file should total at least 32 GB (40 GB recommended).
- GTX 16xx cards: Turn Frame Generation off in F10 and prefer FSR Balanced if
  experiencing instability or 0x887A0006 hangs.
- Requirements check: Run verify-requirements.cmd or check PC requirements in
  KyzeLauncher.exe.
- Controls & overlays:
  * F9  — Performance overlay (FPS, frame time)
  * F10 — In-game settings menu (confirm changes with Enter; Esc cancels)
- Logs: logs\play.log (previous runs are stored in logs\old\).
- Third-party runtimes (inside engine\):
  D3D12\D3D12Core.dll, SDL3.dll, xess\, fsr\, dlss\, streamline\, optiscaler\, mfg\.
  Verify download integrity with SHA256SUMS.txt.

MODS & OPTIONAL ADD-ONS
- The base release runs the game cleanly without mods.
- Mods and localization patches are optional and not bundled in the official release:
  * Put mod files (*.dll / *.asi) inside: mods\
  * Put hook loaders (ViceHook.dll, vise_core.dll, winmm.dll, xinput1_4.dll)
    and extra folders (cars\, plugins\, scripts\, gtavi_ar_*) inside: engine\
- If a crash happens, test with mods disabled before reporting an issue.

================================================================================
العربية
================================================================================

التثبيت من الصفر
1. فك ضغط ملف KYZE-v1.0.0-NVIDIA-windows.zip بالكامل داخل مجلد نظيف ومستقل
   (لا تشغّل الملفات من داخل WinRAR أو 7-Zip).
   لا تفك الضغط فوق نسخة قديمة — احتفظ بمجلد الحفظ data\7952987A\saves أولاً.
2. شغّل ملف fix-nvidia-crash-ADMIN.cmd كمسؤول مرة واحدة لرفع ذاكرة مظللات
   NVIDIA (shader heap) إلى 1024 MiB لمنع كراش 0x887A0005.
   أعد تشغيله كلما قمت بتحديث أو إعادة تثبيت تعريف NVIDIA.
3. افتح برنامج KyzeLauncher.exe:
   - عند أول تشغيل، اذهب إلى Installations وحدد مجلد اللعبة
     (المجلد الذي يحتوي على game_scarlett_master.exe).
   - تحقّق من متطلبات الجهاز في الصفحة الرئيسية ثم اضغط Play / تشغيل.
   (أول تشغيل يبني الـ Pipelines والمظللات — انتظر حتى يكتمل إلى 100%.)
4. بدون اللانشر:
   - شغّل bin\configure.cmd مرة واحدة وأدخل مسار مجلد game_scarlett_master.exe.
   - شغّل اللعبة عبر kyze.cmd.

التحديث
- أغلق اللعبة واللانشر أولاً.
- احتفظ بنسخة احتياطية من الحفظ في data\7952987A\saves.
- فك ضغط الإصدار الجديد في مجلد نظيف ثم أعد نسخ مجلد الحفظ.
- لا تنسخ مجلدات الكاش القديمة (cache-kyze\ أو engine\cache\).

المتطلبات والملاحظات
- الذاكرة: يُنصح بأن يكون مجموع RAM + ملف الصفحة (Page File) في ويندوز 32 GB على الأقل (40 GB موصى به).
- بطاقات GTX 16xx: يُفضّل إيقاف توليد الإطارات (Frame Generation) من قائمة F10
  واستخدام FSR Balanced في حال حدوث تقطّع أو كراش 0x887A0006.
- فحص المتطلبات: شغّل verify-requirements.cmd أو راجع قسم متطلبات الجهاز داخل اللانشر.
- القوائم داخل اللعبة:
  * F9  — شاشة مراقبة الأداء (FPS وزمن الإطار)
  * F10 — قائمة الإعدادات داخل اللعبة (أكد التغيير بـ Enter وألغِ بـ Esc)
- السجلات (Logs): logs\play.log (السجلات السابقة محفوظة في logs\old\).
- حزم التشغيل المدمجة (داخل engine\):
  D3D12\D3D12Core.dll, SDL3.dll, xess\, fsr\, dlss\, streamline\, optiscaler\, mfg\.
  يمكنك التحقق من سلامة الملف عبر SHA256SUMS.txt.

المودات والإضافات الاختيارية
- النسخة الأساسية تشغّل اللعبة كاملة بدون الحاجة إلى مودات.
- المودات وملفات التعريب اختيارية وغير مدمجة في الإصدار الرسمي:
  * ضع ملفات المودات (*.dll / *.asi) داخل مجلد: mods\
  * ضع ملفات تحميل الخطافات (ViceHook.dll، vise_core.dll، winmm.dll، xinput1_4.dll)
    والمجلدات المساعدة (cars\، plugins\، scripts\، gtavi_ar_*) داخل مجلد: engine\
- في حال حدوث كراش، جرّب اللعبة بدون مودات أولاً قبل الإبلاغ عن المشكلة.
