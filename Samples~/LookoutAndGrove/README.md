# Lookout and Grove

1. In Package Manager, select **Advanced Imposters**. Import **Lookout and Grove** from Samples.
2. Save your scene. In Edit Mode, choose **Tools → Advanced Imposters → Build Lookout and Grove**. The builder creates original models, URP materials, two LOD prefabs and two scenes under `Assets/ImpostorExamples`. A repeated build uses a new folder. The Console reports its path.
3. Open either generated scene by itself and press Play. Both scenes use their own camera and directional light. No scene needs to be added to Build Profiles to run in the editor.

## Lookout

The left tower is the source mesh. The right tower is the directional card, deliberately shown larger than a normal far LOD. Both rotate at the same speed. On **Main Camera → Lookout Turntable**, clear **Turn** and scrub **Angle**. Inspect the balcony rails, windows, flag and silhouette as the selected view changes. The tower uses 24 views at 256 × 256. The generated `Tower LOD.prefab` demonstrates automatic switching when placed in another scene.

## Grove

A moving camera travels between 2,048 trees. The scene creates the trees as matrices and culls each tree against the camera frustum. The near trees draw one batch per original submesh and the distant trees share a card. Each submission contains at most 256 instances. This example disables shadow casting in both modes.

For a repeatable comparison with the pictures below, set the Game view to 16∶9. In Play Mode, select **Main Camera → Impostor Grove** and press **Match README camera**. Switch between **Before · Meshes** and **After · Imposters** to see the counters update. Change **Switch Distance** to inspect transitions. Compare player GPU time, triangles and draw calls at the same resolution after shaders warm up. The first-person view and the high part of the route have different amounts of overlap.

The component exposes NearCount, FarCount, Triangles and Submissions for profiling scripts. These counters describe the tree submissions only and exclude extra pipeline passes. The generated `Sage LOD.prefab` demonstrates the equivalent Unity LODGroup workflow for individual placements.

## Automation

Call `AdvancedImposters.Samples.Editor.ImpostorExamples.Build()` in Edit Mode. It returns the output folder. The builder validates each LOD group and both texture array depths. Temporary additive scenes close after saving.

## Reference captures

The camera in the Grove captures is fixed at (0, 4.5, −8), rotated (4°, 3°, 0°) at 1280 × 720. The example uses the default 40 m switch. Both images contain the same 1,851 visible trees. These figures count submitted tree geometry, excluding pipeline passes. Actual frame time depends on the project and hardware.

| Geometry | Near | Far | Triangles | Submissions |
| --- | ---: | ---: | ---: | ---: |
| [All meshes](../../Documentation~/Grove-mesh.jpg) | 1,851 | 0 | 13,682,592 | 24 |
| [Distant cards](../../Documentation~/Grove.jpg) | 77 | 1,774 | 579,828 | 10 |

![Grove with distant cards](../../Documentation~/Grove.jpg)

The Lookout test intentionally enlarges the far LOD. A single horizontal row flattens the top and bottom of the tower and fine railing details can break up. Use a smaller switch height, additional views or more elevation rows for assets viewed at this size.

![Original tower on the left, directional card on the right](../../Documentation~/Lookout.jpg)
