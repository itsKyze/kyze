---
name: verify-fix
description: "Independently verify a Kyze bug fix against baseline behavior, including unaffected paths."
---

# Verify a Kyze Fix

1. **Define the baseline & target:**
   - Identify the exact pre-fix failure (crash, UI glitch, RTL bug, missing tool, build error) and one nearby unaffected path that must remain intact.
2. **Run exact checks after the final edit:**
   - Engine: `$env:LARP_BUILD = '1.0'; cargo check -p larp` and `cargo test -p larp-core -p larp-overlay`.
   - Launcher JS: `node --check` on `ui.js`, `signature.js`, `languages.js`.
   - Launcher binary: build with Roslyn `csc.exe` and run `KyzeLauncher.exe --test`.
3. **Report honestly:**
   - State exact commands run, exit codes, and any remaining untested hardware or in-game scenarios.
