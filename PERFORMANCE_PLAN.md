# Performance plan

Unity 6000.7.1f1, URP 17.7 (Forward+), DirectX 12. First-person 3D game: a ten-floor mall, a campus, the Backrooms.

## Baseline (before any change)

Development Build, 2560 x 1600, VSync off, enemies on, fixed camera way. Mall 60 s, campus 20 s, average of 3 runs.
Test PC: RTX 5060 Laptop, Core Ultra 9 275HX, 32 GB, "Balanced" power plan.

| | Mall | Campus |
|---|---|---|
| Average frame | 5.91 ms | 4.20 ms |
| 95th / 99th percentile | 7.48 / 8.12 ms | 5.44 / 5.98 ms |
| GPU | 5.82 ms | 4.11 ms |
| CPU main / render thread | 2.70 / 0.81 ms | 2.20 / 0.77 ms |
| Draw calls / SetPass | 3998 / 150 | 1126 / 439 |
| Triangles drawn | 7.1 million | 1.9 million |
| Garbage per frame | 427 B | 841 B |
| RAM / graphics memory | 1.90 / 1.39 GB | 2.12 / 1.58 GB |

The three averages differ by about 5%, so a smaller gain than that does not count as proven by this benchmark alone.

**The limit is the GPU**, in both places.

## What each part costs (mall, 6 places, enemies off, GPU ms saved when it is switched off)

| Part | Mean | Lowest to highest |
|---|---|---|
| Ambient occlusion (SSAO) with its extra drawing pass | 2.16 | 1.96 to 2.68 |
| Things on other floors | 1.53 (and 0.75 CPU) | 1.14 to 2.34 |
| Lamps | 1.16 | 0.18 to 2.39 |
| Glass and other clear things | 0.49 | 0.01 to 1.12 |
| Effects (post-processing) | 0.42 | 0.14 to 0.70 |
| Smooth edges (SMAA) | 0.18 | 0.08 to 0.34 |
| UI | 0.08 | noise |
| Opaque texture copy | 0.02 | noise |

The noise of this test is about 0.2 ms. The savings overlap, so they can't simply be added up.
Rendering half the pixels each way saves 3.15 ms: most of the cost depends on the number of pixels. That is only a test, not a fix.

## Problems, most expensive first

| # | Problem | Fix to test | Can gain at most | Quality risk | Effort |
|---|---|---|---|---|---|
| 1 (done) | SSAO is set to "Depth Normals", so all solid things are drawn an extra time, and it works at full resolution | Compare the cheaper sources and half resolution, with pictures side by side | 2.2 ms GPU | Medium: keep only if it looks the same | Small |
| 2 (done) | Floors don't hide each other: no occlusion culling | Baked occlusion culling against GPU occlusion culling; keep the faster | 1.5 ms GPU, 0.75 ms CPU, more with walls | None if nothing pops | Medium |
| 3 | 30 realtime lamps, none baked | Smaller ranges where nobody sees a difference; switch off lamps that reach nothing visible | 1.2 ms GPU | Medium | Medium |
| 4 | Single slow frames: 8 above 14 ms in all runs, 7 of them in the second mall run | Find the cause first; it may be other programs | Smoother game | None | Unknown |
| 5 (tested, not used) | About 4000 draw calls | GPU Resident Drawer | CPU only, so little on this PC, more on weak processors | None expected | Small |
| 6 | Memory grows by 40 to 70 MB each time the mall loads again | Find out whether it is a leak | Stability | None | Medium |
| 7 | Clear things are drawn over each other | Look for glass that nobody can see | 0.5 ms GPU | Low | Medium |
| 8 | Only one quality level for PC, no resolution, VSync or FPS choice | Low / Medium / High / Ultra | Weak PCs | None on High | Medium |

Not worth it: the opaque texture copy, UI and SMAA cost almost nothing.

## Done

| Change | Mall average / 99th percentile | Campus average / 99th percentile | Look |
|---|---|---|---|
| Baseline | 5.91 / 8.12 ms | 4.20 / 5.98 ms | |
| 1. Depth Priming = Auto (`Assets/Settings/PC_Renderer`) | 5.16 / 6.79 ms | 2.91 / 4.09 ms | The same: checked in the mall, campus, start menu, six Backrooms levels and with enemies |
| 2. Baked occlusion culling in the mall | 3.80 / 5.31 ms | 2.91 / 4.26 ms (not used there) | 1200 random views with and without: 1 differs, in 0.04% of the picture |

**Measured again on 2026-12-28** (woman, body sliders, soft body, samurai katana and more added): mall 3.85 / 5.09 ms, campus 2.86 / 4.12 ms,
average of 3 runs. So the speed stayed the same. Graphics memory grew from 1.34 to 1.56 GB, RAM from 1.83 to 2.07 GB (mall).

**3. Less memory garbage:** the moving body made about 1 KB per frame, because Unity makes a new object each time an `Animation` is asked
for a clip by its name. Now each clip is asked for once. In the editor: 1260 B per frame before, 89 B after (first person, empty hands).

**Why Depth Priming:** SSAO already needs a pass that finds the front surface of every pixel. With priming, Unity doesn't calculate
light and color for surfaces behind it. The other ways change the look:

- SSAO at half resolution: faint differences at edges, may flicker in motion. An idea for the Medium quality level.
- SSAO from depth only, or after the opaque objects: the corners look clearly different. Not used.

**Why baked occlusion culling:** draw calls in the mall fell from 3993 to 903. The other way was tested too:

- GPU Resident Drawer with GPU occlusion culling: mall 5.04 / 7.52 ms, campus 3.31 / 4.69 ms. The GPU had 12% less to do in the mall,
  but the CPU main thread 46% more, and slow frames got slower. Reverted.
- Turning it on needs a clean build. A normal build reused old files, crashed and showed an empty screen.
- Unity marks `Camera.useOcclusionCulling` as outdated since 6000.7. Measure again before moving to a newer version.
- After changing the mall by hand: **Overclock Mall > Calculate What Is Visible** (48 s). Rebuilding the mall does it by itself.

## Not measured yet

- The Backrooms, the start menu, loading times, DirectX 11, IL2CPP and a 15-minute run.
- Weaker PCs: there is only this one to measure on.
- The slow frames come from a Development Build with other programs open.

## How to measure again

Build with **Development Build** on (**File > Build Profiles**), then start the program with:

`-bench C:\some\folder -benchruns 3 -benchshots -screen-width 2560 -screen-height 1600 -screen-fullscreen 1`

`-benchcosts` measures the costs of the parts instead. `-benchquick` is a short trial. The results are in `results.csv`.
The benchmark is only in Development Builds, never in the normal game.

## Frame pacing (stutter)

With VSync, up to 30% of the frames came late on the 240 Hz test screen, although the graphics card needs only about 2.8 ms.
A frame limit equal to the screen's speed is steadier. "Late" means longer than 1.5x the usual frame.

| Run (2 rounds each) | VSync late | Limit = screen late | Limit 60 late |
|---|---|---|---|
| pacing2 | 16.8 / 9.6 % | 5.5 / 3.8 % | 1.8 / 1.7 % |
| pacing3 | 0.7 / 29.9 % | 0.0 / 0.2 % | 0.0 / 0.0 % |

Other programs were using 3 to 11 processor cores during pacing3, so these numbers are not from a quiet PC.
Kept: the limit follows the screen (VSync below 100 Hz), and the pause menu has a FRAMES button.
Not measured: tearing (a program can't see it).
Tried and removed: copying the item photo on the graphics card. The slow frame stayed at 14 ms.
