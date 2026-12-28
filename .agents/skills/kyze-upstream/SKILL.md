---
name: kyze-upstream
description: "Sync fixes or releases from nogueiraaaabb/aura into Kyze on a dedicated sync branch without overwriting Kyze launcher, theme, or distro customizations."
---

# Sync Upstream Fixes from `nogueiraaaabb/aura`

Always perform upstream syncs on a dedicated branch (e.g. `sync/aura-v1.1.7`), never blindly overwrite `main`.

1. **Fetch upstream into a temporary ref or branch:**
   - Fetch only the target tag or commit from `https://github.com/nogueiraaaabb/aura` without altering `origin`.
   - Review the diff between the previous synced Aura base and the new target tag (`apps/larp`, `crates/*`, `shaders/`, `third-party/`, `Cargo.toml`, `Cargo.lock`).
2. **Protect Kyze-owned files (NEVER overwrite blindly):**
   - `apps/kyze-launcher/**` (C# WinForms + WebView2 `en`/`ar` launcher)
   - `apps/kyze-presence-worker/**`
   - `crates/larp-overlay/src/theme.rs` (`Theme::EMBER` Kyze dark + violet palette)
   - `crates/larp-hle/src/modules/lifecycle.rs` & `crates/larp-gpu/src/host.rs` (`"Kyze"` window title)
   - `distro/Kyze/**`, `README.md`, `AGENTS.md`, `CLAUDE.md`, `CHANGELOG.md`, `.github/**`, `.agents/**`
3. **Integrate & verify:**
   - Re-apply or verify `"Kyze"` branding and `Theme::EMBER` if `crates/larp-overlay`, `larp-hle`, or `larp-gpu` changed.
   - Keep `exclude = ["apps/kyze-launcher", "apps/kyze-presence-worker"]` in `Cargo.toml`.
   - Run `cargo check -p larp`, `cargo test -p larp-core -p larp-overlay`, and `KyzeLauncher.exe --test`.
   - Clean up any temporary git refs (`git update-ref -d ...`) when done.
