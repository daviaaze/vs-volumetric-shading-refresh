# Rendering Rules: Render Stages and Matrix Operations

Purpose:
This document defines strict rules and checklists for implementing rendering effects using ONLY official Vintage Story APIs. It ensures consistent use of render stages, matrix operations, state safety, and cross-GPU stability.

References:
- Render Stages: api.Event.RegisterRenderer(renderer, renderStage) — renderStage selects the stage in the pipeline [[1]](https://wiki.vintagestory.at/Modding:Render_Stages).
- Rendering API and matrix operations overview (patterns used by built-in renderers like ChestLabelRenderer) [[2]](https://wiki.vintagestory.at/Modding:Rendering_API).

Scope:
- Applies to all effects: volumetric lighting, SSR, soft shadows/PCSS helpers, overlays, bloom/overexposure, underwater/post effects.
- Applies to registration, ordering, matrix usage, GL state, and resource handling.

-----------

1) Render Stage Rules

1.1 Registration
- MUST register each effect as its own IRenderer via api.Event.RegisterRenderer(renderer, renderStage) [[1]](https://wiki.vintagestory.at/Modding:Render_Stages).
- MUST choose the renderStage according to the effect’s data needs:
  - World-space volumetrics (god rays, atmospheric scattering): stage AFTER opaque world geometry but BEFORE final compositing.
  - Screen-space post effects (SSR, bloom/overexposure, color grading): stage AFTER the main scene color is available (late/post).
  - Screen overlays (tint, vignette, UI-tinted effects): LAST stage within post-processing so they appear on top of the scene.
- MUST avoid placing post-processing in geometry stages.

1.2 Ordering and Dependencies
- SHOULD set per-renderer ordering (if supported by the API) to enforce dependency chains:
  - Volumetric lighting → SSR → Bloom/Overexposure → Overlay.
- MUST keep dependent passes within the same or later stages so required buffers (color/depth) are valid.
- MUST avoid circular dependencies between effects.

1.3 Do / Don’t
- DO keep one effect per renderer; small, focused renderers improve reliability.
- DO ensure world-space effects can access the current depth buffer when required.
- DON’T draw overlay/UI elements in geometry stages.
- DON’T assume engine internals beyond what the official API guarantees at each stage.

-----------

2) Matrix Operations Rules

2.1 World-Space Effects
- MUST compute MVP = Projection * View * Model for world-space geometry and pass it to shaders [[2]](https://wiki.vintagestory.at/Modding:Rendering_API).
- MUST use camera/view and projection matrices provided by the engine for the current frame (no stale cached matrices).
- MUST keep consistent coordinate conventions (handedness, depth range). Don’t mix spaces mid-pass.

2.2 Screen-Space/Post Effects
- SHOULD draw a full-screen triangle/quad in NDC; Model and View are identity.
- SHOULD pass viewport size and any required inverse matrices:
  - Inverse Projection (for depth-to-view-space reconstruction).
  - Inverse View (for view-to-world reconstruction).
- MUST ensure the depth texture used matches the same projection used to render the scene for that frame.

2.3 Stability and Precision
- MUST use consistent numeric types and explicit casts; avoid implicit conversions that may differ across drivers.
- SHOULD prefer stable math (e.g., precompute matrices once per frame, avoid redundant inversions in hot loops).
- DON’T rely on undefined behavior or driver-specific quirks.

-----------

3) GL and Engine State Safety Rules

3.1 Shader and GL State
- MUST stop the currently active shader (if different) before using another; MUST stop your own shader after rendering.
- MUST save/restore any state toggles changed (blend, depth test, culling, framebuffer binds).
- SHOULD minimize state thrash: set state once per pass where possible.

3.2 Matrix/Stack Discipline
- MUST restore any matrix stacks or global transforms modified during rendering.
- SHOULD isolate temporary transforms in local scope; never leave mutated state for the next renderer.

3.3 Error Handling
- MUST skip rendering gracefully if resources are unavailable (missing buffers, null shader).
- SHOULD log at appropriate levels (Verbose/Notification/Warning) without spamming every frame.

-----------

4) Resource and Framebuffer Rules

4.1 Engine-Provided Buffers
- SHOULD use engine-provided scene color and depth buffers when available for post-processing.
- MUST validate framebuffer completeness when creating custom FBOs; log and fallback if incomplete.

4.2 Resizing & Fullscreen/Windowed
- MUST react to viewport/resize events to keep FBOs and textures in sync with the current resolution.
- MUST NOT hardcode fullscreen dimensions; all offscreen resources scale with the active viewport.

4.3 Formats and Sampling
- SHOULD use texture formats commonly supported by all target GPUs (avoid exotic formats).
- MUST bind textures to fixed units and pass sampler indices as uniforms consistently.

-----------

5) Uniforms, Inputs, and Data Flow

5.1 Uniform Setup
- MUST set all required uniforms (matrices, resolution, time, toggles) before drawing.
- MUST guard against missing uniforms gracefully (no hard crashes if optional uniforms aren’t present).
- SHOULD store uniform locations once and reuse.

5.2 Depth and Reconstruction
- For SSR and similar effects:
  - MUST ensure the depth buffer corresponds to the same projection and camera matrices used for reconstruction.
  - SHOULD provide inverse matrices and near/far parameters if needed by reconstruction math.

5.3 Quality Controls
- SHOULD expose intensity/quality as uniforms and map them to official settings where possible.
- MUST treat quality steps as performance gates (fewer samples on lower quality tiers).

-----------

6) GPU Compatibility (with emphasis on AMD robustness)

- MUST avoid ambiguous implicit casts; use explicit types for literals and operations.
- SHOULD avoid tight loops with unbounded texture sampling; clamp loop counts to quality tiers.
- SHOULD keep memory layouts and texture formats simple and standard.
- MUST test for shader compilation warnings and handle them (fallbacks or disable pass).
- SHOULD avoid state leaks that lead to non-deterministic behavior across drivers.

-----------

7) Validation Checklist (per effect)

Render Stage
- [ ] Registered with api.Event.RegisterRenderer at the correct stage [[1]](https://wiki.vintagestory.at/Modding:Render_Stages)
- [ ] Ordering relative to other effects is explicit and correct
- [ ] Uses scene buffers appropriate to its stage

Matrices
- [ ] World-space: MVP computed with current frame’s Projection & View
- [ ] Screen-space: identity model/view; viewport passed; inverse matrices provided if reconstructing positions
- [ ] Consistent coordinate/depth conventions

State Safety
- [ ] Shader Use/Stop balanced
- [ ] Blend/Depth/Cull/FBO state restored after render
- [ ] No matrix stack leaks

Resources
- [ ] FBOs complete; formats supported; textures sized to viewport
- [ ] Resize handling implemented
- [ ] Texture units and samplers consistent

Uniforms & Precision
- [ ] Required uniforms set every frame; optional guarded
- [ ] Loop bounds and sample counts tied to quality tiers
- [ ] No implicit cast pitfalls

Fallbacks & Logging
- [ ] Gracefully disabled if resources missing or compilation fails
- [ ] Clear log messages without frame spam

-----------

8) Common Pitfalls and How to Avoid Them

- Post effects in early stages: move to late/post where scene color/depth are finalized.
- Mixing spaces: keep a strict boundary between world-space (MVP) and screen-space (NDC) math.
- Depth mismatch: ensure the same projection and camera matrices are used for reconstruction as were used to render the depth.
- State leaks: always Stop() shaders and restore GL toggles and FBO bindings.
- Resolution assumptions: allocate and update FBOs on resize; do not assume fullscreen-only sizes.

-----------

9) Adoption Strategy

- Implement each effect as an independent renderer aligned to these rules.
- Sequence passes via stage plus per-renderer ordering to satisfy dependencies.
- Validate every effect with the checklist above on NVIDIA and AMD drivers.
- Add non-fatal fallbacks when optional buffers or features are not available.

-----------

Change Control
- Any new effect or modification MUST be validated against this document before merge.
- Discrepancies from the rules require an explicit justification and a test plan (including multi-GPU testing).

Footnotes / References
- [[1]](https://wiki.vintagestory.at/Modding:Render_Stages) Modding:Render Stages — Registration and pipeline staging.
- [[2]](https://wiki.vintagestory.at/Modding:Rendering_API) Modding:Rendering API — High-level rendering and matrix operation references.
