# Bake your first model

1. In a Unity 6 URP project, leave Play Mode. Select the original model prefab or its visual root in the scene. Include the whole skeleton for a skinned model.
2. Open **Tools → Directional Impostor Unity → Baker**. Check **Model or hierarchy**, pick a preset and match **Vertical FOV** to your camera.
3. Click **Bake LOD prefab…**. Choose a fresh name in an existing folder under `Assets`. Unity saves a prefab and a companion `.asset` with the mesh, material and two texture arrays.
4. Place the new prefab at the original pivot. Hide the original and move the camera through the estimated switch range in both directions. Orbit the model to check the silhouette.
5. In **Inspect baked views**, scrub **Slice** and switch between **Albedo** and **Surface** to inspect color, coverage, normals and depth. To rebake, select the original source and save over the generated pair. Keep custom edits in a prefab variant.

**Shortcut** · **Tools → Directional Impostor Unity → Bake Selected** uses the Vegetation defaults, a single static pose and uncompressed textures.

## Pick a preset

| Preset | Baked views | Resolution | Screen height | Best fit |
| --- | --- | --- | --- | --- |
| Vegetation | 12 around Y | 128 × 128 | 8% | Trees and small props |
| Vehicle | 24 around Y | 256 × 256 | 6% | Shapes with distinct fronts and sides |
| Building | Four walls and a roof | 256 × 256 | 12% | Static rectangular buildings with flat roofs |
| Custom | Keep the current card settings | Adjustable | Adjustable | Fine-tune a directional card |

**Directional cards** use the nearest baked view and shift texture coordinates using captured depth. Increase **Views around Y** if the silhouette steps during a slow orbit. One elevation row stays upright. Extra rows cover the horizon through directly overhead. There are no underside views.

**Buildings** keep fixed corners as you turn. Align the walls with the model’s local X and Z axes. The ten-triangle shell has no underside. Large overhangs, irregular footprints and pitched roofs can leave visible gaps. Try a directional card for these shapes. See the [Storefront walkthrough](../Samples~/LookoutAndGrove/README.md#storefront).

## When does the mesh switch?

**Screen height** controls the threshold. Lower it to keep mesh detail farther away. **Vertical FOV** changes the perspective estimate only. The Baker uses the current quality level’s LOD bias and assumes one unit per metre.

For an 8 m model with one mesh level, 60° vertical FOV, 1× LOD bias, 8% screen height and 2% fade width, the mesh starts fading around **70.4 m** as you move away. The card takes over completely around **86.6 m**. Moving closer reverses the transition.

<details>
<summary>Calculate the range for your camera</summary>

Use fractions for percentages. Let `s` be the LOD Group size times the largest absolute local scale component. Without a group, the Baker estimates size from mesh bounds. Let `h` be screen height and `u` the preceding threshold, or 1 for a single mesh level.

```text
factor = s × LOD bias / (2 × tan(vertical FOV / 2))
start  = factor / (h + (u − h) × fade width)
end    = factor / h
```

Instance scale, pose and quality overrides can change the result. The Grove stress test uses its own distance rule.

</details>

**Fade width** is a fraction of the outgoing LOD range. Presets start at 2%. Enable **LOD Cross Fade** in URP and use mesh shaders that support cross-fading. Both levels can draw during the transition. Set the width to **0%** for a hard switch.

## Keep existing LODs

- With no LOD Group, the prefab gets one mesh level and one far level.
- With one enabled LOD Group on the root, the baker captures **LOD 0**, keeps the original mesh levels and replaces the last mesh threshold with your chosen screen height. The new far level extends to 0%. For example, two mesh levels at 34% and 0% become **34% → 8% → 0%** when you choose 8%.
- Use one to seven mesh levels with descending thresholds. Assign every active mesh and skinned renderer to the group. Bake nested groups separately.
- Positive fade widths use spatial cross-fading. Existing spatial fades keep their earlier widths. Other groups use your width for all mesh transitions. Zero disables fading across the group.

The source remains unchanged. The generated copy retains scripts, colliders and Animators. LOD switching only controls rendering.

## Materials and motion

Use saved meshes with normals and a saved material for every submesh. The capture reads UV0, texture scale and offset, `_BaseMap` or `_MainTex`, `_BaseColor` or `_Color`, and `_Cutoff` for alpha-tested materials. Blended glass, emission, per-renderer overrides and custom shader deformation need a custom capture.

Both far shaders support GPU instancing, main-light diffuse shading and shadows, ambient spherical harmonics, fog, depth and shadow-caster passes. The far renderer starts with **Cast Shadows** off. Keep directional cards out of static batching. Check shader variants and lighting in a player build.

For animated cards, assign **Loop (optional)** and choose **Loop frames**. The baker samples evenly and skips the repeated end pose. The shader plays the loop on its own clock. Configure near animation separately and check the seam, since the two clocks can drift. Buildings require a static pose.

## Texture budget and limits

Before sharing, the Baker estimates the texture data for both arrays including mipmaps. A card uses `views × rows × frames` slices per array. Buildings use five. Twelve static views at 128 px use about **2 MiB** in RGBA32. Eight poses at the same settings use about **16 MiB**.

| Control | Baker range |
| --- | --- |
| Views around Y / elevation rows / loop frames | 4–32 / 1–5 / 1–32 |
| Per view or face | 64, 128, 256 or 512 px |
| Screen height / fade width | 0.5–50% / 0–100% |
| Each array | Up to 256 slices or the GPU limit, whichever is lower, and 12,582,912 base-level pixels |

**ASTC 4×4** compresses both arrays. Use it only when the editor GPU and target devices support ASTC. The editor rejects unsupported compression. Leave it off for RGBA32. Verify texture array support and frame time on your target device.

### Texture sharing

1. Leave **Share identical slices** enabled in the Baker or use **Bake Selected**. Both work with RGBA32 and ASTC 4×4.
2. Bake the model. In **Inspect baked views**, compare the stored slice count and MiB with the estimate under **Texture budget**. Scrub the original view numbers to check both arrays.
3. To compare on your device, bake a second copy with sharing off. Keep the same resolution, view count and compression. Compare memory and frame time at the same camera positions.

The baker checks each array independently inside one bake, after any ASTC compression. Even one different byte in the smallest mip keeps two layers separate. When savings exceed the lookup size, the vertex shader reads two layer indices from a small texture. Otherwise the shader uses the view index directly. The size shown includes mipmaps and lookup data. Device allocation, CPU copies and driver overhead can differ.

## Editor API and checks

Call from an Editor assembly in Edit Mode. The API takes fractions and defaults to a hard switch for compatibility.

```csharp
using AdvancedImposters.Editor;
using UnityEditor;
using UnityEngine;

public static class GroveBakes
{
    [MenuItem("Tools/Build Grove Tree")]
    private static void BuildTree()
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Trees/Oak.prefab");
        ImpostorAuthoring.Build(source, "Assets/Trees/Oak LOD.prefab",
            views: 12, rows: 3, resolution: 128, transition: 0.06f, fadeWidth: 0.02f, shareSlices: true);
    }
}
```

- For an eight-frame loop, change the example to `rows: 1` and add `clip: walk, frames: 8` with a saved clip. Three rows would require 288 slices and exceed the limit.
- For a static shell, pass `building: true` with no clip. The baker uses five faces. Add `compress: true` to enable ASTC for either mode.
- The API accepts power-of-two resolutions from 16 to 1024 px. The same array limits apply.

Pass `shareSlices: true` to `ImpostorAuthoring.Build` or `ImpostorBaker.Bake` to opt in from code. Both default to `false` so scripts that index the arrays directly keep their existing layout. For shared bakes, count views with `Views * Rows * Frames`. Each array’s `depth` counts its stored layers. When `_Mapped` is enabled, the red and green bytes of `_SliceMap` select the color and surface layers for each logical view.

For custom bakers, `ImpostorBaker.CompactSlices` takes a readable RGBA32 or ASTC 4×4 array with up to 256 layers. It returns the original if all layers are unique. Otherwise it returns a new readable array and leaves the source intact. Call `Apply(false, true)` on the result before rendering and dispose of any temporary arrays you own. Pass both index lists to `ImpostorBaker.SliceMap` to create the lookup texture.

For custom drawing, use `ImpostorAsset.Card` with its `Material` at the source pivot. The lower-level `ImpostorBaker.Bake` takes one array of `ImpostorPart` entries per pose. Each entry supplies a mesh, submesh index, root-relative matrix and material. Keep pose meshes alive until the call returns.

**Verify the install** · Run **Tools → Directional Impostor Unity → Run Bake Checks** or call `ImpostorChecks.Validate()` with a graphics device available. The checks create temporary assets, test capture, slice sharing, rebaking, LOD settings and shell geometry, then report ASTC support or rejection. Inspect the Console for the result.

**Upgrading from 1.0** · The package ID `com.advancedimposters.urp`, assemblies and namespaces `AdvancedImposters` and `AdvancedImposters.Editor`, and shader path `Advanced Imposters/Directional` stay stable. Existing scripts and materials can keep these identifiers.

## Triangle budget

Add **Impostor Budget** to a parent of generated prefabs. Assign a camera or use the main camera. Press Play with **Triangle Target** at zero. The component caches baked groups and mesh triangle counts, then estimates visible geometry five times per second from the camera frustum, layer mask, LOD bias and screen height. It counts both levels during a spatial cross-fade. Savings can briefly be negative.

For a soft target, enter a positive triangle count. The component tests nine distance scales between 1 and **Minimum Scale**, keeps the highest that fits and eases toward it. When none fits, it aims for the lowest estimated count. Only tracked LOD Group sizes change. All cameras see those distance changes. Global quality settings stay untouched. Use a single owner per hierarchy and avoid other scripts that edit group size. Disable the component to restore the original sizes.

Use **Refresh groups** or call `ImpostorBudget.Refresh()` after spawning, reparenting or replacing LODs. When transferring groups, refresh the previous owner before the new owner. Inactive children can remain pooled. Refresh resets the distance scale while rebuilding the cache.

Treat these as estimates for ordinary automatic LOD Groups. Forced LODs, timed fades, occlusion, multiple cameras, individual renderer overrides, extra passes and shadows can change actual draw cost. Grove submits instances directly and has its own separate counters. Verify GPU timing and draw calls with Unity's profiling tools.
