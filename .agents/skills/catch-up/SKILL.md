---
name: catch-up
description: "Resume work cleanly on an existing Kyze branch or task by checking git state, recent commits, and local changes."
---

# Catch Up on Kyze Work

1. **Inspect repository state:**
   - Run `git branch -a`, `git status --short`, and `git log -n 5 --oneline` in the repository root.
   - Read `AGENTS.md` and `CHANGELOG.md` if needed to confirm project invariants and current version.
2. **Identify active scope:**
   - Review uncommitted diffs (`git diff --stat`) before touching any file.
   - Preserve existing user edits and confirm any separate local installation is left untouched.
3. **Continue cleanly:**
   - Summarize what is already done, what remains, and the next verification step before making new edits.
