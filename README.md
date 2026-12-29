# KYZE

> **Branch: `dev`** — Active development & testing branch (may contain unreleased changes). For stable releases, switch to [`main`](https://github.com/itsKyze/kyze/tree/main) or [Releases](https://github.com/itsKyze/kyze/releases).
> **الفرع: `dev`** — فرع التطوير والتجارب اليومية (قد يحتوي على تغييرات غير منشورة). للنسخ المستقرة انتقل إلى [`main`](https://github.com/itsKyze/kyze/tree/main) أو [Releases](https://github.com/itsKyze/kyze/releases).

> **(NOTE: THIS BUILD WAS TESTED AND TUNED FOR: NVIDIA GeForce GTX 1650 4 GB, AMD Ryzen 5 5600G, 16 GB DDR4 RAM, Windows 10 Build 19045)**
> **(ملاحظة: تم اختبار وضبط هذا البناء خصيصاً على: NVIDIA GeForce GTX 1650 4 GB، AMD Ryzen 5 5600G، 16 GB DDR4 RAM، Windows 10 Build 19045)**

> **Supported GPUs / البطاقات المدعومة:** NVIDIA GeForce GTX 16 series (DXR Tier 1.0) & RTX · [Releases](https://github.com/itsKyze/kyze/releases)
>
> **Not supported / غير مدعوم:** GTX 10xx / GTX 9xx (Shader Model 6.6, Mesh Shaders & `SV_Barycentrics` required), CPUs without AVX2.

**KYZE** is a custom Xbox Series → Windows Direct3D 12 compatibility runtime built on [larp](https://github.com/larpcity/larp) (`v1.1.6` engine base), tuned for **NVIDIA GeForce GTX 16 series** (DXR Tier 1.0) and **GTX 1650 4 GB**.

**KYZE** هو بيئة تشغيل وتوافق مخصصة لألعاب Xbox Series على نظام ويندوز (Direct3D 12)، مبنية على [larp](https://github.com/larpcity/larp) (نواة `v1.1.6`)، ومضبوطة خصيصاً لبطاقات **NVIDIA GeForce GTX 16** و**GTX 1650 4 GB**.

> KYZE contains **no game files, code or assets**, and **no shader or pipeline cache**: each PC compiles its own on first launch.
> لا يحتوي KYZE على **أي ملفات لعبة أو شيفرة محمية أو أصول (Assets)** ولا على **ذاكرة تظليل (Shader/Pipeline Cache)**؛ يقوم كل جهاز ببناء الكاش الخاص به عند أول تشغيل.

---

## English

### Technical Runtime & Engine Changes

| Subsystem | Technical Implementation |
| :--- | :--- |
| **Software Ray Tracing (DXR 1.0)** | Runs without hardware RT cores (`LARP_SOFT_RT=1`, `LARP_SOFT_RT_MISS=1`); skips ray-hit material shading passes that hang GTX 16xx GPUs with `0x887A0006` (interiors, gyms, clothing stores, mirrors) and omits the 64 driver-rejected shaders (`0x80070057`) via `engine\shader-replace-softrt\`. |
| **Lighting & Reflection Pipeline** | Single-pass lighting calculation (eliminates light/shadow flicker), dedicated indirect lighting pass for pause-screen characters (`studio.rs`), highlight clamping (`firefly.rs`) extended to XeSS to stop blown-out white/green indoor lighting, and full GPU pipeline state restoration after mirror reflections. |
| **Interior Ambient & Dynamic LOD** | Tuned `LARP_AMBIENT_FLOOR` and `LARP_AMBIENT_SHADE` (`crates/larp-gpu/src/ambient.rs`) to control indoor shadows and overexposure, paired with `LARP_DYN_LOD=15,19,0.5,0.75` to dynamically scale object detail distance with real frame rate. |
| **Arbitrary Resolutions & Ultrawide** | Integrates `larp-ultrawide` (`VI-Ultrawide`) so downscaled resolutions (`1152×648`, `1024×576`, `960×540`, `640×360`) and custom aspect ratios work natively without falling back to `1920×1080`. |
| **CPU Instruction Translation** | Runtime patching for console-specific AMD x86-64 instructions (`LARP_SSE4A_PATCH`, `LARP_CLZERO_PATCH`, `LARP_CLZERO_PTR_LOOP`, `LARP_MWAITX_PATCH`) via `iced-x86`. |
| **Storage & Audio Native Codecs** | Bundles `libdeflate-1.27` (`larp-deflate`) for high-speed DirectStorage zlib decompression and `opus-1.5.2` (`larp-opus`) on a dedicated audio decode thread (`LARP_AUDIO_DECODE_THREAD=1`). |
| **Frame Pacing & Sync** | Caps pipeline compilation wait per frame (`LARP_PIPELINE_WAIT_MS=12`), tunes spin waits (`LARP_WAIT_SPIN_US=50`), raises frame thread priority, and fixes `MVFG 2x` frame-buffer release synchronization (`0x887A0005` / GPU read-while-free). |
| **VRAM & NVIDIA Shader Heap** | Configures `stream_budget = 2200` for 4 GB cards and raises NVIDIA driver shader heap from `512 MiB` to `1024 MiB` (`kyze.exe nv-profile --mb 1024`) to prevent `0x887A0005` Device Removed crashes. |
| **Direct3D 12 & Upscaler Runtimes** | Uses D3D12 Agility SDK (`D3D12Core.dll` beside `kyze.exe` to avoid old Windows 10 root-signature failures), `SDL3.dll`, `Intel XeSS`, `NVIDIA Streamline / DLSS`, `AMD FidelityFX FSR`, `OptiScaler`, `ANR FG`, and `MFGUnlocker`. |

### Quick Setup & Build
1. Extract **`KYZE-v1.0.1-NVIDIA-windows.zip`** from [Releases](https://github.com/itsKyze/kyze/releases) into a clean folder.
2. Run **`fix-nvidia-crash-ADMIN.cmd`** once as Administrator to set the NVIDIA shader heap to `1024 MiB` (re-run after driver updates).
3. Configure your game path (`game_scarlett_master.exe`) via **`KyzeLauncher.exe`** or **`configure.cmd`**, then launch with **`kyze.cmd`** (or from the launcher).
4. **Build engine from source:** `cargo build --release -p larp` (automated in [.github/workflows/build-release.yml](.github/workflows/build-release.yml)).

---

## العربية

### التعديلات التقنية في المحرك وبيئة التشغيل

| النظام الفرعي | التفاصيل التقنية |
| :--- | :--- |
| **تتبع الأشعة البرمجي (DXR 1.0)** | يعمل على بطاقات GTX 16xx بدون أنوية تتبع أشعة عتادية (`LARP_SOFT_RT=1`, `LARP_SOFT_RT_MISS=1`)؛ يتخطى مراحل تظليل تصادم الأشعة التي تسبّب تعليق `0x887A0006` داخل المتاجر والجيم وبيت جايسون وقرب المرايا، ويستثني الـ 64 Shader المرفوضة من التعريف (`0x80070057`) عبر `engine\shader-replace-softrt\`. |
| **مسار الإضاءة والانعكاسات** | حساب الإضاءة في تمريرة واحدة لمنع وميض الظلال والإضاءة، تمريرة إضاءة غير مباشرة مخصصة لشخصيات قائمة التوقف (`studio.rs`)، توسيع فلتر الحد من البكسلات الفاقعة (`firefly.rs`) ليشمل XeSS، وإعادة الحالة الكاملة للكرت بعد انعكاسات المرايا. |
| **الإضاءة الداخلية وLOD الديناميكي** | ضبط قيم `LARP_AMBIENT_FLOOR` و`LARP_AMBIENT_SHADE` (`crates/larp-gpu/src/ambient.rs`) لتحسين إضاءة الظلال والداخل وتقليل السواد المفرط، مع `LARP_DYN_LOD=15,19,0.5,0.75` لضبط مسافة التفاصيل تلقائياً حسب معدل الإطارات الحقيقي. |
| **الدقّات المنخفضة والشاشات العريضة** | دمج `larp-ultrawide` (`VI-Ultrawide`) لدعم دقّات العرض الصغيرة (`1152×648`، `1024×576`، `960×540`، `640×360`) دون رجوع اللعبة تلقائياً إلى `1920×1080`. |
| **ترجمة تعليمات المعالج (CPU)** | ترجمة تعليمات معالج Xbox AMD الخاصة (`LARP_SSE4A_PATCH`, `LARP_CLZERO_PATCH`, `LARP_CLZERO_PTR_LOOP`, `LARP_MWAITX_PATCH`) في وقت التشغيل عبر `iced-x86`. |
| **فك الضغط والصوت الأصلي** | دمج مكتبة **`libdeflate-1.27`** (`larp-deflate`) لتسريع فك ضغط بيانات DirectStorage، ومكتبة **`opus-1.5.2`** (`larp-opus`) على خيط مستقل لفك ترميز الصوت (`LARP_AUDIO_DECODE_THREAD=1`). |
| **تزامن الإطارات والـ Pipelines** | تحديد زمن انتظار بناء الـ Pipeline في كل إطار (`LARP_PIPELINE_WAIT_MS=12`)، تحسين خيوط العرض (`LARP_WAIT_SPIN_US=50`)، وإصلاح مزامنة تحرير الإطارات في `MVFG 2x`. |
| **ذاكرة الفيديو وNVIDIA Shader Heap** | ضبط `stream_budget = 2200` لبطاقات 4 GB، ورفع ذاكرة مظللات تعريف NVIDIA من `512 MiB` إلى `1024 MiB` (`kyze.exe nv-profile --mb 1024`) لمنع كراش `0x887A0005`. |
| **مكتبات Direct3D 12 وUpscaling** | تضمين **D3D12 Agility SDK (`D3D12Core.dll`)** بجانب `kyze.exe` (لتجنّب فشل `D3D12SerializeVersionedRootSignature` على ويندوز 10)، مع **SDL3** و**Intel XeSS** و**NVIDIA Streamline / DLSS** و**AMD FSR** و**OptiScaler** و**ANR FG** و**MFGUnlocker**. |

### التثبيت والبناء السريع
1. فك ضغط **`KYZE-v1.0.1-NVIDIA-windows.zip`** من [Releases](https://github.com/itsKyze/kyze/releases) في مجلد مستقل ونظيف.
2. شغّل **`fix-nvidia-crash-ADMIN.cmd`** كمسؤول مرة واحدة لرفع `shader heap` إلى `1024 MiB` (أعد تشغيله بعد تحديث تعريف NVIDIA).
3. حدّد مسار **`game_scarlett_master.exe`** عبر **`KyzeLauncher.exe`** أو **`configure.cmd`**، ثم شغّل اللعبة عبر **`kyze.cmd`** أو اللانشر.
4. **بناء المحرك من المصدر:** `cargo build --release -p larp` (والبناء التلقائي مضبوط في [.github/workflows/build-release.yml](.github/workflows/build-release.yml)).

---

KYZE is not affiliated with any of the upstream or third-party projects mentioned above.
**License:** [GPL-3.0-or-later](LICENSE)
