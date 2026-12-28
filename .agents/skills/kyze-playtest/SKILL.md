---
name: kyze-playtest
description: "Stage or verify a local Kyze test build safely while preserving player saves, mods, options.ini, and other local installations."
---

# Stage & Verify Local Kyze Playtest

**Hard rule:** Never modify, delete, or interrupt any separate local AURA installation. Always ensure both `KyzeLauncher.exe` and `kyze.exe` are closed before replacing binaries in the target `Kyze` folder.

1. **Pre-flight checks:**
   - Confirm `KyzeLauncher.exe` and `kyze.exe` are not running.
   - Preserve `<install-dir>\data\`, `<install-dir>\mods\`, `<install-dir>\options.ini`, and `<install-dir>\game-dir.txt`.
2. **Verify launcher & scripts:**
   - Build `apps/kyze-launcher` and run `KyzeLauncher.exe --test` (must exit `0`).
   - Verify `distro/Kyze/bin/tools/*.cmd` and `bin/*.ps1` match `Kyze.cs` script references.
3. **Verify engine & third-party layout in `<install-dir>\engine\`:**
   - Confirm `kyze.exe`, `D3D12\D3D12Core.dll`, `SDL3.dll`, and optional upscalers (`xess/`, `fsr/`, `dlss/`, `optiscaler/`, `streamline/`, `mfg/`) are in `<install-dir>\engine\`.
   - Do not delete existing `cache-kyze\` or `engine\cache\` unless specifically testing a cold shader cache pass.
4. **Report readiness:**
   - Report exact build status, what was updated in the test folder, and any untested in-game scenarios.
