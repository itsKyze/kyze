# KYZE v1.0.0 — NVIDIA (GTX 16 / RTX)

> **No game files, code, assets, or shader caches are included.**
> **لا يتضمن هذا الإصدار أي ملفات لعبة أو شيفرة محمية أو أصول أو ذاكرة تظليل.**
>
> **Tested & tuned on:** NVIDIA GeForce GTX 1650 4 GB · AMD Ryzen 5 5600G · 16 GB DDR4 · Windows 10 Build 19045

---

## 🇺🇸 English

### Core Engine & Runtime (`v1.1.6` Base)
- **Software Ray Tracing (DXR Tier 1.0):** Enables ray tracing on NVIDIA GTX 16xx GPUs without hardware RT cores (`LARP_SOFT_RT=1`, `LARP_SOFT_RT_MISS=1`); skips ray-hit color evaluation that caused `0x887A0006` hangs in interiors, gyms, clothing stores, and near mirrors, and omits the 64 driver-rejected shaders (`0x80070057`) via `engine\shader-replace-softrt\`.
- **Lighting, Shadows & Reflections:** Single-pass lighting calculation to eliminate flicker, dedicated indirect lighting for pause-menu characters, blown-out white/green indoor light fix with highlight clamping extended to XeSS, full GPU pipeline state restoration after mirror reflections, and `MVFG 2x` frame-buffer release synchronization.
- **Direct3D 12 Agility SDK `1.620.2`:** Bundles `D3D12Core.dll` (`1.620.2`) directly beside `kyze.exe` to prevent `0x887E0003` SDK version mismatches and Windows 10 root-signature errors.
- **Resolutions & Memory Tuning:** Adds native support for downscaled resolutions (`1152×648`, `1024×576`, `960×540`, `640×360`) via `larp-ultrawide` without reverting to `1920×1080`, paired with a `GTX 1650 4 GB` baseline preset (`stream_budget = 2200`).
- **Native Codecs & CPU Translation:** Includes `libdeflate-1.27` for DirectStorage zlib decompression, `opus-1.5.2` for console audio on a dedicated decode thread, and runtime AMD x86-64 instruction patching (`SSE4A`, `CLZERO`, `MWAITX`).
- **NVIDIA Shader Heap Fix (`0x887A0005`):** Includes `fix-nvidia-crash-ADMIN.cmd` (runs `kyze.exe nvprofile` to set the driver shader heap to `1024 MiB`). Re-run after GPU driver updates.
- **Bundled Runtimes (`engine\`):** `D3D12\D3D12Core.dll`, `SDL3.dll`, `Intel XeSS`, `NVIDIA Streamline / DLSS`, `AMD FidelityFX FSR`, `OptiScaler`, and `MFGUnlocker`.
- **Offline Shader Preparation:** Built-in background `prepare-shaders` runner (`Fast`, `Balanced`, and `Full` modes in **Diagnostics**, plus a quick **Prepare shaders** button on **Play**) with a live two-phase progress bar (archive scanning + exact `0%–100%` pipeline count, elapsed time, remaining ETA, and cancel support).
- **Hooks & Runtime Checker:** Added an automatic checker in the **Mods** page showing which optional mod loaders (`ViceHook.dll`, `vise_core.dll`, `winmm.dll`, `xinput1_4.dll`), localization files (`gtavi_ar_*`), and core runtimes are present in `engine\`.
- **Process Detection & Session Handling:** Tracks `engine\kyze.exe` accurately for live **Playing** status, hides the launcher while the game is running, and restores it automatically on exit.

### Installation (Clean Folder)
1. Extract **`KYZE-v1.0.0-NVIDIA-windows.zip`** into a clean folder. Do not extract over an older version (back up `data\7952987A\saves\` first).
2. Run **`fix-nvidia-crash-ADMIN.cmd`** once as Administrator (and again after updating NVIDIA drivers).
3. Launch **`KyzeLauncher.exe`**, select your game folder (`game_scarlett_master.exe`), verify PC requirements, and click **Play**. *(First launch compiles GPU pipelines and shaders — wait until completion.)*
4. Without the launcher: run `bin\configure.cmd` once, then `kyze.cmd`.
5. Verify archive integrity with **`SHA256SUMS.txt`**.

### Troubleshooting & Requirements
- **Memory:** RAM + Windows page file should total at least **32 GB** (**40 GB** recommended).
- **GTX 16xx:** Disable Frame Generation and prefer **FSR Balanced** if experiencing instability or `0x887A0006` hangs.
- **Optional Mods & Localization:** Not bundled in the official release. Place mod files (`*.dll` / `*.asi`) in `mods\`, and hook loaders (`ViceHook.dll`, `vise_core.dll`, `winmm.dll`, `xinput1_4.dll`) or extra folders (`cars\`, `plugins\`, `scripts\`, `gtavi_ar_*`) in `engine\`. Test without mods before reporting crashes.
- **Logs:** `logs\play.log` (previous runs are archived in `logs\old\`).

---

## 🇸🇦 العربية

### أبرز الإصلاحات التقنية في المحرك (نواة `v1.1.6`)
- **تتبع الأشعة البرمجي (DXR 1.0):** تشغيل تتبع الأشعة على بطاقات GTX 16xx بدون أنوية عتادية (`LARP_SOFT_RT=1`, `LARP_SOFT_RT_MISS=1`)، وتخطي مراحل تظليل تصادم الأشعة المسببة لكراش `0x887A0006` داخل المتاجر والجيم وبيت جايسون وقرب المرايا، واستثناء الـ 64 Shader المرفوضة (`0x80070057`) عبر `engine\shader-replace-softrt\`.
- **الإضاءة والظلال والانعكاسات:** حساب الإضاءة في تمريرة واحدة لمنع الوميض، إضاءة غير مباشرة لشخصيات قائمة التوقف (`Pause`)، معالجة الإضاءة البيضاء/الخضراء الفاقعة مع توسيع فلتر الحد من البكسلات الفاقعة ليشمل `XeSS`، استعادة حالة الكرت كاملة بعد انعكاسات المرايا، وإصلاح مزامنة تحرير الإطارات في `MVFG 2x`.
- **حزمة Direct3D 12 Agility SDK `1.620.2`:** تضمين `D3D12Core.dll` (`1.620.2`) بجانب `kyze.exe` لمنع خطأ `0x887E0003` وفشل تواقيع الجذر على ويندوز 10.
- **الدقّات المنخفضة وضبط الذاكرة:** دعم دقّات العرض الصغيرة (`1152×648`، `1024×576`، `960×540`، `640×360`) عبر `larp-ultrawide` دون رجوع اللعبة إلى `1920×1080`، مع إعداد أساسي مضبوط لبطاقة `GTX 1650 4 GB` (`stream_budget = 2200`).
- **فك الضغط والصوت وترجمة المعالج:** دمج `libdeflate-1.27` لتسريع فك ضغط DirectStorage، و`opus-1.5.2` على خيط صوت مستقل، وترجمة تعليمات معالج AMD الخاصة (`SSE4A`، `CLZERO`، `MWAITX`).
- **إصلاح كراش NVIDIA (`0x887A0005`):** مرفق أداة `fix-nvidia-crash-ADMIN.cmd` التي تشغّل `kyze.exe nvprofile` لرفع `shader heap` إلى `1024 MiB`. أعد تشغيلها بعد تحديث التعريف.
- **حزم التشغيل المدمجة (`engine\`):** `D3D12\D3D12Core.dll`، `SDL3.dll`، `Intel XeSS`، `NVIDIA Streamline / DLSS`، `AMD FidelityFX FSR`، `OptiScaler`، و`MFGUnlocker`.
- **تحضير الشيدرز مسبقاً في الخلفية:** أداة مدمجة لتشغيل `prepare-shaders` بدون نافذة أوامر (بثلاثة أوضاع **`Fast`** / **`Balanced`** / **`Full`** داخل **Diagnostics**، واختصار **`Prepare shaders`** في الصفحة الرئيسية) مع شريط تقدم حي من مرحلتين (الفحص + نسبة دقيقة من `0%` إلى `100%` والوقت المنقضي والمتبقي وزر إلغاء).
- **فاحص الخطافات وحزم التشغيل:** قسم تلقائي داخل صفحة **Mods** يتحقق من وجود ملفات تحميل الخطافات (`ViceHook.dll`، `vise_core.dll`، `winmm.dll`، `xinput1_4.dll`) والتعريب (`gtavi_ar_*`) وحزم التشغيل الأساسية داخل `engine\`.
- **إدارة جلسة اللعب:** رصد `engine\kyze.exe` بدقة لحالة **Playing**، وإخفاء اللانشر تلقائياً أثناء اللعب ثم إعادته فور إغلاق اللعبة.

### التثبيت (في مجلد نظيف)
1. فك ضغط **`KYZE-v1.0.0-NVIDIA-windows.zip`** في مجلد نظيف ومستقل، ولا تفك الضغط فوق نسخة قديمة (احتفظ بمجلد الحفظ `data\7952987A\saves\` أولاً).
2. شغّل **`fix-nvidia-crash-ADMIN.cmd`** كمسؤول مرة واحدة (وأعد تشغيله بعد تحديث تعريف NVIDIA).
3. افتح **`KyzeLauncher.exe`**، حدّد مجلد اللعبة (`game_scarlett_master.exe`)، تحقّق من متطلبات الجهاز، ثم اضغط **Play / تشغيل**. *(أول تشغيل يبني الـ Pipelines والمظللات — انتظر حتى يكتمل.)*
4. بدون اللانشر: شغّل `bin\configure.cmd` مرة واحدة ثم `kyze.cmd`.
5. تحقّق من سلامة التحميل عبر ملف **`SHA256SUMS.txt`**.

### المتطلبات والملاحظات
- **الذاكرة:** يجب أن يكون مجموع RAM + ملف الصفحة (Page File) **32 GB** على الأقل (**40 GB** موصى به).
- **بطاقات GTX 16xx:** أوقف توليد الإطارات واستخدم **FSR Balanced** عند حدوث عدم استقرار أو تعليق `0x887A0006`.
- **المودات والتعريب الاختياري:** غير مدمجة في الإصدار الرسمي. ضع ملفات المودات (`*.dll` / `*.asi`) في `mods\`، وملفات تحميل الخطافات (`ViceHook.dll`، `vise_core.dll`، `winmm.dll`، `xinput1_4.dll`) والمجلدات المساعدة (`cars\`، `plugins\`، `scripts\`، `gtavi_ar_*`) في `engine\`. جرّب اللعبة بدون مودات قبل الإبلاغ عن أي كراش.
- **السجلات (Logs):** `logs\play.log` (تُحفظ السجلات السابقة في `logs\old\`).
