---
name: kyze-investigate
description: "Investigate a specific Kyze report, crash (such as 0x887A0006), or regression using logs and a falsifiable reproduction."
---

# Investigate a Kyze Report

Identify the reported build, GPU/driver (e.g. GTX 1650 vs RTX / AMD), profile, `options.ini` settings, and mods state. Never mix logs from separate installations.

1. **Collect & isolate evidence:**
   - Read `logs/play.log` (and `engine/vise.log` or `engine/gtavi_ar.log` if relevant) from a copy or read-only inspection.
   - Reconstruct the last successful step, earliest relevant error (`D3D12SerializeVersionedRootSignature`, `0x887A0005`, `0x887A0006`, missing `D3D12Core.dll`, etc.), terminal failure, and exit code.
   - Check `<install-dir>\engine\` dependencies (`D3D12\D3D12Core.dll`, `SDL3.dll`, `dlss`, `fsr`, `xess`, `optiscaler`, `streamline`).
2. **Compare against source & upstream:**
   - Check the exact producer in `crates/`, `apps/larp/`, or `apps/kyze-launcher/`.
   - Compare with `nogueiraaaabb/aura` if it is a known upstream issue. Distinguish same symptom from same cause.
3. **Reproduce & verify:**
   - Test with mods disabled first if mods are present.
   - For `apps/kyze-launcher`, run `node --check` on `Resources/*.js` and `KyzeLauncher.exe --test`.
   - For `apps/larp` / `crates/*`, run `cargo check -p larp` and targeted `cargo test` cases.
4. **Fix minimally:**
   - Change only the verified failing path on a dedicated `fix/<topic>` branch.
   - Record before/after evidence and never claim an in-game fix is verified without testing.
