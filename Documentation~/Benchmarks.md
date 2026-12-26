# What the numbers measure

[Back to the comparison](../README.md#before-and-after) · [Open the samples](../Samples~/LookoutAndGrove/README.md)

## Reproduce the Grove result

Use Unity 6 with URP, set Game view to 16∶9, press Play in Grove, then select Main Camera. Click **Match README camera**. This stops movement, returns the camera to (0, 4.5, −8) with rotation (4°, 3°, 0°) and resets the switch distance to 40 m. The generated Grove camera has a 58° vertical field of view. The [Sage prefab GIF](../README.md#the-mesh-swap) uses a separate 42° camera and a screen-height threshold.

| Tree geometry | All meshes | Distant cards |
| --- | ---: | ---: |
| Planted | 2,048 | 2,048 |
| Visible | 1,851 | 1,851 |
| Meshes × 7,392 triangles | 1,851 | 77 |
| Cards × 6 triangles | 0 | 1,774 |
| Submitted tree triangles | 13,682,592 | 579,828 |
| Tree submissions | 24 | 10 |

The sample uses a fixed seed, CPU frustum culling, batches of up to 256 and three mesh submeshes. Both modes disable tree shadows. Other pipeline passes and the ground are outside these counters. Hardware without instancing can submit more draws. Hardware without the required texture support uses meshes in Grove.

## A game with existing LODs

The driving game uses the capture and filtering tools in a custom tree renderer. It bakes 12 horizontal views at 64 × 64 for each of 19 tree models. Two families share compressed color and normal arrays. These assets add about 2.5 MiB. The custom renderer handles its own lighting, fog, weather and geometry budget. The standalone package uses RGBA32 arrays by default.

| Test | Meshes | Cards | Difference |
| --- | ---: | ---: | ---: |
| Low ridge, map triangles | 243,324 | 153,664 | −36.8% |
| Low ridge, objects skipped for budget | 233 | 0 | 233 restored |
| Low ridge, map submissions | 137 | 149 | +12 |
| High ridge, map triangles | 352,079 | 233,399 | −33.7% |
| Mean across 20 views, map triangles | 296,266.5 | 215,050.3 | −27.4% |
| Mean across 20 views, map submissions | 236.5 | 233.3 | −1.3% |

The 1600 × 900 captures use fixed cameras across five quality settings, including sky, ground, driving, rain and night views. Each view contributes equally. Traffic can move between runs. Map triangles include grass and distant terrain. Shadow work and vehicles are outside these counts.

### Frame time on Apple M5

Unity 6000.3.12f1 Editor on macOS, 1512 × 726 Game view. The camera travels 46.5 m and rotates 32°. The test alternates the order of mesh and card runs, drops 30 warm-up frames from each 90-frame pass and measures elapsed frame intervals. Lower is faster.

| Moving camera · median | Meshes | Cards |
| --- | ---: | ---: |
| Low · 60 FPS limit | 16.69 ms | 16.66 ms |
| High · 60 FPS limit | 16.67 ms | 16.67 ms |
| Low · uncapped | 4.92 ms | 5.15 ms |
| High · uncapped | 6.79 ms | 6.97 ms |
| High · uncapped repeat | 10.13 ms | 8.98 ms |

There is **no consistent frame-time improvement** in this editor test. Restoring omitted objects costs work, alpha clipping shades overlapping pixels, and background load varied. This earlier test used cards on Low for coverage and kept meshes on higher tiers by default. These figures cannot predict phone FPS.

## Decide whether to ship

1. Start with many copies of one detailed tree or prop. Count the triangles in the mesh that currently renders far away.
2. Compare the same camera route twice in a player build. Warm shaders first. Match resolution, shadows and quality.
3. Track median and 95th percentile frame time, GPU time, draws, memory and visible pop. Compare moving and stationary views.
4. If pixels are the bottleneck, move the transition farther out and reduce canopy overlap. If the frame gets slower or silhouettes are distracting, keep the original far LOD.
