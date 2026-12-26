# Lookout and Grove

1. In Package Manager, select **Directional Impostor Unity**. Under **Samples**, import **Lookout and Grove**.
2. Save your scene and leave Play Mode. Open **Tools → Directional Impostor Unity** and choose a builder from the table.
3. Open the generated scene on its own and press **Play**. Check the Console for the output folder. The default is `Assets/ImpostorExamples`. Rebuilding creates a fresh folder to protect your edits.

| To try | Choose | Open |
| --- | --- | --- |
| A building with two mesh levels and a baked shell | Build Storefront | `Storefront.unity` |
| A rotating tower next to its directional card | Build Lookout and Grove | `Lookout.unity` |
| A forest with live geometry counters | Build Lookout and Grove | `Grove.unity` |

## Storefront

Watch the striped awnings, flower boxes and skylights as the camera swings around the corner and pulls back. Open **Main Camera → Storefront Tour** in Play Mode. Clear **Fly** to pause the camera. Drag **Distance** and **Angle**, then change **Detail** to compare the same view.

| Detail | What you see |
| --- | --- |
| Automatic | Unity selects the level by screen height. The baked prefab uses cross-fades. |
| Full | Individual bricks, window frames, planters and rooftop grilles. |
| Reduced | The second mesh keeps the shape, windows and canopy stripes. |
| Shell | Four walls and a roof, each with its own 256 × 256 baked view. Ten triangles total. |

Select **Storefront LOD → Impostor Budget** with **Detail** set to **Automatic**. Watch the estimate change from 12,408 to 2,448 to 10 triangles. Both levels draw briefly during each cross-fade. The counter assumes automatic switching, so it ignores forced levels.

`Storefront.prefab` holds the original two mesh levels. Drag `Storefront LOD.prefab` into a scene to use all three. Select its **LOD Group** to see the 34% and 8% thresholds. Field of view and quality settings affect the actual distances. The shell has no underside and works best on rectangular buildings seen from street level or above.

## Lookout

The left tower is the source mesh. The right tower is the directional card, deliberately shown larger than a normal far LOD. Both rotate at the same speed. On **Main Camera → Lookout Turntable**, clear **Turn** and scrub **Angle**. Inspect the balcony rails, windows, flag and silhouette as the selected view changes. The tower uses 24 views at 256 × 256. The generated `Tower LOD.prefab` demonstrates automatic switching when placed in another scene.

## Grove

A moving camera travels between 2,048 trees. The scene creates the trees as matrices and culls each tree against the camera frustum. The near trees draw one batch per original submesh and the distant trees share a card. Each submission contains at most 256 instances. This example disables shadow casting in both modes.

For a repeatable comparison with the pictures below, set the Game view to 16∶9. In Play Mode, select **Main Camera → Impostor Grove** and press **Match README camera**. Switch between **Before · Meshes** and **After · Imposters** to see the counters update. Change **Switch Distance** to inspect transitions. Compare player GPU time, triangles and draw calls at the same resolution after shaders warm up. The first-person view and the high part of the route have different amounts of overlap.

The component exposes NearCount, FarCount, Triangles and Submissions for profiling scripts. These counters describe the tree submissions only and exclude extra pipeline passes. The generated `Sage LOD.prefab` demonstrates the equivalent Unity LODGroup workflow for individual placements.

## Automation

Save any untitled scenes, then call either method in Edit Mode. Each returns the output folder and closes its temporary scenes.

- `AdvancedImposters.Samples.Editor.StorefrontExample.Build()` checks the three LOD levels, shell triangle count and both texture array depths.
- `AdvancedImposters.Samples.Editor.ImpostorExamples.Build()` validates the tower and tree LOD groups and both pairs of texture arrays.

## Reference captures

The camera in the Grove captures is fixed at (0, 4.5, −8), rotated (4°, 3°, 0°) at 1280 × 720. The example uses the default 40 m switch. Both images contain the same 1,851 visible trees. These figures count submitted tree geometry, excluding pipeline passes. Actual frame time depends on the project and hardware.

| Geometry | Near | Far | Triangles | Submissions |
| --- | ---: | ---: | ---: | ---: |
| [All meshes](../../Documentation~/Grove-mesh.jpg) | 1,851 | 0 | 13,682,592 | 24 |
| [Distant cards](../../Documentation~/Grove.jpg) | 77 | 1,774 | 579,828 | 10 |

![Grove with distant cards](../../Documentation~/Grove.jpg)

The Lookout test intentionally enlarges the far LOD. A single horizontal row flattens the top and bottom of the tower and fine railing details can break up. Use a smaller switch height, additional views or more elevation rows for assets viewed at this size.

![Original tower on the left, directional card on the right](../../Documentation~/Lookout.jpg)
