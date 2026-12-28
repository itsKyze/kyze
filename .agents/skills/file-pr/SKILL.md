---
name: file-pr
description: "Open a clean, scoped pull request into main following .github/PULL_REQUEST_TEMPLATE.md."
---

# File a Kyze Pull Request

1. **Check branch & scope:**
   - Ensure changes live on a focused branch (`feat/...`, `fix/...`, or `sync/...`) off `main` — one topic per PR.
   - Run `git status` and `git diff --stat main` to confirm no binaries, logs, caches, or unrelated edits are included.
2. **Run required checks:**
   - Run all applicable checks from `AGENTS.md` (`cargo check`, `cargo test`, `node --check`, `KyzeLauncher.exe --test`).
3. **Write the PR description:**
   - Follow `.github/PULL_REQUEST_TEMPLATE.md`: problem summary, exact changes, verification results (only boxes actually tested), and credit upstream contributors (`nogueiraaaabb/aura`, `larpcity/larp`) when porting fixes.
