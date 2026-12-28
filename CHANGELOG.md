# Changelog

All notable changes to **Kyze** (`itsKyze/kyze`) are documented in this file.

## [1.0.0] - 2026-12-28

Initial public release of **Kyze 1.0**, combining the `v1.1.6` D3D12 compatibility runtime core with the custom `KyzeLauncher` desktop app and full Windows packaging pipeline.

### Engine & Runtime (`kyze.exe`)
- Synced core D3D12 translation, DirectStorage, pipeline preparation, and GTX 16xx / NVIDIA / AMD stability fixes up to `v1.1.6`:
  - Fix `0x887A0006` GPU hangs on GTX 16xx cards in interiors, clothing stores, gyms, and near mirrors by skipping invalid ray-hit color evaluation.
  - Fix blown-out white/green indoor lighting and extend bright-pixel filtering to XeSS.
  - Fix black interiors on RTX cards and indirect lighting for characters on the pause screen.
  - Fix single-pass lighting/shadow flickering, mirror state restoration, MVFG 2x frame release synchronization, and raw mouse fallback.
  - Support smaller resolutions (`1152x648`, `1024x576`, `960x540`, `640x360`).
  - Include `larp-deflate` (`libdeflate-1.27`), `larp-opus` (`opus-1.5.2`), `larp-overlay`, and `larp-ultrawide` crates.
- Rebranded runtime window titles to `"Kyze"` and styled the in-game **F9/F10** overlay (`Theme::EMBER`) with the Kyze dark + violet palette (`#101014`, `#1C1C21`, `#A855F7`).

### Launcher (`KyzeLauncher.exe`)
- Custom C# WinForms + WebView2 desktop launcher with unified dark surfaces (`#101014` / `#1C1C21`) and restrained violet (`#a855f7`) accents.
- Bilingual **English (`en`)** and **Arabic (`ar` RTL)** interface with localized onboarding, controls, diagnostics, and custom dark `.kselect` dropdowns.
- Integrated Discord Rich Presence (`1586858649962160191`) and live online counter via `apps/kyze-presence-worker`.
- Built-in PC requirements check, `1024 MiB` NVIDIA crash fix (`fix-nvidia-crash-ADMIN.cmd`), and `bin\tools\` quick actions (MVFG, OptiScaler, XeSS, shader cache cleaner).

### Distribution & CI/CD
- Added `distro/Kyze/` layout (`bin/`, `bin/tools/`, `engine/mods.ini`, `launcher/settings-recommended.ini`, `verify-requirements.cmd`).
- Added `.github/workflows/ci-check.yml` for pull request validation (`cargo check`, `cargo test`, `node --check`, `KyzeLauncher.exe --test`).
- Added `.github/workflows/build-release.yml` to build and package `KYZE-v1.0.0-NVIDIA-windows.zip` (with `D3D12Core.dll`, `SDL3.dll`, `XeSS`, `Streamline`, `DLSS`, `FidelityFX FSR`, `OptiScaler`, `MFGUnlocker`, and `SHA256SUMS.txt`).
