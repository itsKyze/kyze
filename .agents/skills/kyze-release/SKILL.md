---
name: kyze-release
description: "Prepare or verify a Kyze release (version alignment, CHANGELOG.md, .github/RELEASE_NOTES.md, build checks, and v* tag readiness)."
---

# Kyze Release Verification

Keep version bumps, tags, and GitHub Releases within explicit user authorization.

1. **Inventory & hygiene check:**
   - Confirm `git status` is clean on `main` and no binaries, logs, caches, or personal files are tracked (`git ls-files`).
   - Confirm `Cargo.toml` keeps `exclude = ["apps/kyze-launcher", "apps/kyze-presence-worker"]`.
2. **Version alignment:**
   - Check version consistency across:
     - `apps/larp/Cargo.toml` and `Cargo.toml`
     - `apps/kyze-launcher/Properties/AssemblyInfo.cs`
     - `apps/kyze-launcher/Resources/index.html` / `ui.js` (`KYZE 1.0` badge / version string)
     - `CHANGELOG.md` and `.github/RELEASE_NOTES.md`
3. **Run local verification gates:**
   - `$env:LARP_BUILD = '1.0'; cargo check -p larp`
   - `cargo test -p larp-core -p larp-overlay`
   - `node --check` on `apps/kyze-launcher/Resources/{ui,signature,languages}.js`
   - Build `KyzeLauncher.exe` and run `KyzeLauncher.exe --test`
4. **Package & CI alignment:**
   - Verify `.github/workflows/build-release.yml` packages `engine\kyze.exe`, `KyzeLauncher.exe`, `distro\Kyze\*`, and third-party runtimes (`D3D12Core.dll`, `SDL3.dll`, `XeSS`, `Streamline`, `DLSS`, `FSR`, `OptiScaler`, `MFGUnlocker`) into `KYZE-<tag>-NVIDIA-windows.zip` + `SHA256SUMS.txt`.
   - After pushing a `v*` tag, verify the GitHub Actions workflow completes and assets match.
