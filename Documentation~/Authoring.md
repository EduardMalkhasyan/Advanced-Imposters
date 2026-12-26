# Baking a model

## First bake

1. In a Unity 6 URP project, select a model prefab in Project or the root of a hierarchy in the scene. Include the full skeleton for a skinned model. Use a separate visual root for models with gameplay scripts.
2. Choose **Tools → Advanced Imposters → Bake Selected**. Save the new prefab under Assets using a fresh name. This captures 12 horizontal views at 128 × 128.
3. Place the generated prefab at the original pivot. The source stays in place, so remove one copy from the comparison area if they overlap. Look from all sides and move through the switch distance.
4. Select the companion `.asset` file and choose **Tools → Advanced Imposters → Baker**. Scrub **Slice** to inspect the silhouette, color and normals. Change the settings and bake to the same generated path to update the pair.

The output includes a two-level Unity LODGroup. The first level uses enabled high-detail mesh and skinned renderers. The second uses one trimmed mesh and material with camera-dependent views. The sample keeps far shadow casting off. To enable the shadow pass, turn on **Cast Shadows** on the far renderer in a prefab variant. Rebuilding replaces edits to the generated files.

The authoring tool flattens nested LOD groups in the copy and disables their lower-level renderers. Existing animation controllers, child transforms and other components stay on the copy. LODGroup controls rendering only. Profile animator, script and physics costs separately. For a large forest use the instanced approach in [Lookout and Grove](../Samples~/LookoutAndGrove/README.md).

## Choosing settings

| Setting | First value to try | What to check |
| --- | --- | --- |
| Views around Y | 12 | Increase for angular silhouettes or asymmetry. Watch a slow orbit for snapping. |
| Elevation rows | 1 for level views, 3 for hills or aerial shots | One row stays upright. Extra rows run from the horizon to directly overhead. The underside has no dedicated views. |
| Per view | 128 px | Compare against the largest expected card at actual game resolution. Doubling resolution quadruples memory. |
| Relative screen height | 0.08 | Smaller thresholds keep real geometry visible longer. LOD bias and camera field of view change the switch distance. |
| Loop frames | 8 | Scrub the clip, checking fast movements, self-occlusion and the loop seam. |

Each array has views × rows × frames slices. Two RGBA32 arrays with mips use approximately 10.67 bytes per base-level pixel. Twelve 128 × 128 views consume about 2 MiB. Eight animation frames with those settings consume about 16 MiB. Keep each array within 256 slices, the editor GPU limit and 12,582,912 base-level pixels. Check actual array support, available memory and sustained frame time on the target device.

## Source requirements

- Use saved mesh and material assets. Assign one material for every submesh. The default capture samples UV0, base texture, base tint and alpha clipping. It recognizes `_BaseMap` or `_MainTex`, `_BaseColor` or `_Color`, and `_Cutoff` on alpha-tested materials.
- Use opaque or alpha-tested geometry with normals. Blended glass, shader deformation, emissive detail, per-renderer overrides and custom texture layouts need a specialized capture. A vanishing edge-on plane may leave a slice empty.
- For a moving model assign a looping clip in **Baker**. The tool samples an isolated clone at uniform intervals, excluding the repeated end pose. A second clone keeps the original near pose. The far material plays the sampled loop on shader time. It has no synchronization with an Animator state or root motion. Set up near playback on the original if needed.
- Keep the far renderer out of static batching so its transform and local pivot remain available. Check instancing variants in a player build.

## Calling the editor API

Use an existing output folder. The prefab path also reserves its matching `.asset` path. Invoke this from an Editor assembly in Edit Mode.

```csharp
using AdvancedImposters.Editor;
using UnityEditor;
using UnityEngine;

namespace Example.Tools
{
    public static class GroveBakes
    {
        [MenuItem("Tools/Build Grove Tree")]
        private static void BuildTree()
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Trees/Oak.prefab");
            ImpostorAuthoring.Build(source, "Assets/Trees/Oak LOD.prefab",
                views: 12, rows: 3, resolution: 128, transition: 0.06f);
        }
    }
}
```

For an eight-frame loop, pass `clip: walk, frames: 8` with 12 views and one row. For a custom renderer, load the saved ImpostorAsset, use its Card and Material together, and retain the source local pivot. The lower-level ImpostorBaker API accepts one array of ImpostorPart entries per animation frame. Each part specifies the mesh, submesh index, root-relative matrix and material. Keep temporary pose meshes alive until the call completes.
