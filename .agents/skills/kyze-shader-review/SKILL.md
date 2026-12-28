---
name: kyze-shader-review
description: "Review shader, DXIL, or larp-gpu changes for GTX 16xx / NVIDIA / AMD safety and shader cache impact."
---

# Kyze Shader & GPU Review

1. **Scope & platform safety:**
   - Check whether the change affects `shaders/`, `crates/larp-shader/`, or `crates/larp-gpu/`.
   - Confirm GTX 16xx (DXR 1.0 / soft-RT) paths do not trigger `0x887A0006` hangs or blown-out indoor highlights.
   - Confirm AMD-specific or Wine/Proton-specific workarounds are gated behind `is_amd()` / `on_wine()`.
2. **Pipeline & PSO cache impact:**
   - Preserve native Windows per-adapter / per-driver / per-PIX PSO blob scoping in `crates/larp-gpu/src/pipeline/blobs.rs`.
   - Document whether existing `cache-kyze\` / `engine\cache\` shader caches remain reusable or require partial/full regeneration.
3. **Verification:**
   - Run `$env:LARP_BUILD = '1.0'; cargo check -p larp` and any relevant shader/GPU unit tests.
   - Clearly state which GPU hardware was tested and which remains unverified.
