# AGENTS.md — Contributor & AI Agent Rules for `itsKyze/kyze`

Keep work focused, verified, and lightweight. All AI agents (Antigravity, Claude Code, Codex, Cursor, Copilot) and contributors must follow these rules before editing code, opening PRs, or cutting releases.

Claude Code reads this same guide through [CLAUDE.md](CLAUDE.md).

---

## 1. Repository Architecture

- **Engine (`apps/larp`, `crates/*`, `shaders/`, `third-party/`):** Rust D3D12 compatibility runtime built to `engine/kyze.exe`.
  - Window title & branding: `"Kyze"` (`crates/larp-hle/src/modules/lifecycle.rs`, `crates/larp-gpu/src/host.rs`).
  - In-game F9/F10 overlay theme: `Theme::EMBER` in `crates/larp-overlay/src/theme.rs` (Kyze dark `#101014` / `#1C1C21` + violet `#A855F7`).
- **Launcher (`apps/kyze-launcher`):** C# WinForms + WebView2 desktop launcher (`KyzeLauncher.exe`) with bilingual `en` / `ar` (RTL) UI, custom dark `.kselect` controls, Discord Rich Presence, and `bin\tools\` integration.
- **Presence Worker (`apps/kyze-presence-worker`):** Cloudflare Durable Objects online presence service.
- **Distribution (`distro/Kyze/`):** Runtime scripts (`bin/*.ps1`, `bin/configure.cmd`, `bin/tools/*.cmd`), `verify-requirements.cmd`, `fix-nvidia-crash-ADMIN.cmd`, `options.ini`, and `launcher/settings-recommended.ini`.
- **CI/CD (`.github/workflows/`):**
  - `ci-check.yml`: Lightweight PR checks (`cargo check -p larp`, `cargo test -p larp-core -p larp-overlay`, `node --check`, `KyzeLauncher.exe` build + `--test`).
  - `build-release.yml`: Full Windows x64 release packaging (`KYZE-<tag>-NVIDIA-windows.zip` + `SHA256SUMS.txt`) on `v*` tags or manual dispatch.

---

## 2. Hard Invariants (Never Violate)

1. **Preserve Kyze identity & scope:**
   - Keep **only English (`en`) and Arabic (`ar`)** in `apps/kyze-launcher/Resources/languages.js` and `ui.js`.
   - Do not reintroduce `COMMUNITY`, Fluxer links, or donation banners into the launcher sidebar.
   - Keep `Cargo.toml` workspace `exclude = ["apps/kyze-launcher", "apps/kyze-presence-worker"]` intact.
2. **PSO blob scoping (`crates/larp-gpu/src/pipeline/blobs.rs`):** Never weaken native Windows per-adapter / per-driver / per-PIX scoping.
3. **Platform gating:** AMD-only or Wine/Linux-only workarounds must be runtime-gated behind `is_amd()` / `on_wine()` so Windows NVIDIA `main` is never regressed.
4. **No binaries, secrets, or copyrighted assets in Git:** Never commit `.exe`, `.dll`, `.pdb`, `.zip`, game dumps, saves, logs, caches, or private tokens.
5. **Protect local installations:**
   - Never modify any separate local AURA installation when testing or deploying `Kyze`.
   - Test local `Kyze` builds in a dedicated test folder while preserving player `data\`, `saves\`, `mods\`, and `options.ini`.
6. **Shader cache discipline:** Any change touching `crates/larp-shader/`, `shaders/`, or shader replacement hashing must document cache impact in PRs and `CHANGELOG.md`.

---

## 3. Branching & Workflow Model

Always respect these branch roles — do not push untested or experimental edits directly to `main`:

- `main` — Official stable branch. Only verified, build-passing code lands here (via Pull Request so `ci-check.yml` runs first). Release tags (`v1.0.0`, `v1.0.1`, ...) are created from `main` and trigger `build-release.yml`.
- `dev` — Day-to-day development and testing branch (new features, launcher edits, engine tweaks). Once tested, open a Pull Request from `dev` into `main` so `ci-check.yml` validates before merging.
- `kyze-<version>` — Frozen release line branch (e.g. `kyze-1.0.0`) pinned to a specific release baseline. Only critical bug fixes are cherry-picked here.
- `kyze-engine` *(optional, not created until needed)* — Dedicated branch for developing the engine (`kyze.exe` / `crates/*`) independently from the launcher and distro packaging.
- `feat/<topic>` — New launcher, overlay, or runtime features (branched from `dev`).
- `fix/<topic>` — Targeted crash, visual, or input fixes (e.g. `fix/gtx16xx-0x887a0006`, `fix/ar-rtl-layout`).
- `sync/aura-<version>` — Upstream syncs from `nogueiraaaabb/aura` (must preserve `apps/kyze-launcher`, `Theme::EMBER`, `distro/Kyze`, and `README.md`).

> **Agent rule:** When starting new features or routine edits, work on `dev` (or a `feat/*` / `fix/*` branch off `dev`). Only merge into `main` after explicit verification and user confirmation.

### Standard Commands (Windows PowerShell)

```powershell
# Engine compile check
$env:LARP_BUILD = '1.0'
cargo check -p larp

# Core & overlay unit tests
cargo test -p larp-core -p larp-overlay

# Launcher JS syntax check
node --check apps/kyze-launcher/Resources/ui.js
node --check apps/kyze-launcher/Resources/signature.js
node --check apps/kyze-launcher/Resources/languages.js

# Launcher build & self-test
& "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\Roslyn\csc.exe" /nologo /target:winexe /out:apps\kyze-launcher\bin\Release\KyzeLauncher.exe /reference:apps\kyze-launcher\bin\Release\Microsoft.Web.WebView2.Core.dll /reference:apps\kyze-launcher\bin\Release\Microsoft.Web.WebView2.WinForms.dll apps\kyze-launcher\Kyze.cs apps\kyze-launcher\Properties\AssemblyInfo.cs
.\apps\kyze-launcher\bin\Release\KyzeLauncher.exe --test
```

---

## 4. Project Skills (`.agents/skills/`)

Use the repository skills for recurring workflows:
- [`kyze-investigate`](.agents/skills/kyze-investigate/SKILL.md) — Diagnose crashes, `0x887A0006` hangs, and `logs/play.log` failures.
- [`kyze-playtest`](.agents/skills/kyze-playtest/SKILL.md) — Stage and verify local `Kyze` test builds safely.
- [`kyze-release`](.agents/skills/kyze-release/SKILL.md) — Release checklist, version alignment, and artifact verification.
- [`kyze-upstream`](.agents/skills/kyze-upstream/SKILL.md) — Sync fixes from `nogueiraaaabb/aura` without overwriting `Kyze` customizations.
- [`kyze-shader-review`](.agents/skills/kyze-shader-review/SKILL.md) — Review shader/GPU changes, wave32/wave64 impact, and cache invalidation.
- [`verify-fix`](.agents/skills/verify-fix/SKILL.md) — Independently verify fixes against baseline behavior.
- [`file-pr`](.agents/skills/file-pr/SKILL.md) — Open clean, scoped pull requests using `.github/PULL_REQUEST_TEMPLATE.md`.
- [`catch-up`](.agents/skills/catch-up/SKILL.md) — Resume work cleanly on an existing branch.

---

## 5. Verification & Honesty Policy

- Never claim a build, test, or in-game check passed unless you ran it after your final edit and observed zero failures.
- Separate **confirmed observations** from **assumptions** and **untested hardware** (e.g. GTX 1650 vs RTX / AMD).
- Follow [`.github/PULL_REQUEST_TEMPLATE.md`](.github/PULL_REQUEST_TEMPLATE.md) for all PRs and revert regressions cleanly before stacking band-aid fixes.
