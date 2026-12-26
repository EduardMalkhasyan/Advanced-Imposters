<h1 align="center">Directional Impostor Unity</h1>

<p align="center">Keep the mesh up close. Draw a distant tree with six triangles or a building with ten.</p>

<p align="center">
  <strong>Unity 6 · URP</strong> &nbsp; / &nbsp; v1.2.0 &nbsp; / &nbsp;
  <a href="LICENSE">MIT</a> &nbsp; / &nbsp; Odin optional
</p>

<p align="center">
  <a href="#install"><strong>Install</strong></a> &nbsp; · &nbsp;
  <a href="#try-it">Try a scene</a> &nbsp; · &nbsp;
  <a href="#classic-lods-vs-impostors">Compare LODs</a> &nbsp; · &nbsp;
  <a href="#bake-your-model">Bake a model</a> &nbsp; · &nbsp;
  <a href="#the-mesh-swap">Cross-fade</a> &nbsp; · &nbsp;
  <a href="#before-and-after">Benchmarks</a> &nbsp; · &nbsp;
  <a href="Documentation~/Authoring.md">C# API</a>
</p>

[![30-second Unity demo of a rotating storefront, a tower under moving light, a tree cross-fade, compression and forest geometry](Documentation~/Images/Preview.gif)](https://github.com/EduardMalkhasyan/Directional-Impostor-Unity/releases/download/v1.1.0/Directional-Impostor-Unity.mp4)

<p align="center"><a href="https://github.com/EduardMalkhasyan/Directional-Impostor-Unity/releases/download/v1.1.0/Directional-Impostor-Unity.mp4"><strong>▶ Full demo · 30 seconds · 1080p60 MP4</strong></a> &nbsp; · &nbsp; <a href="CHANGELOG.md">What changed in 1.2</a></p>

An **impostor** draws a distant object using images baked from its mesh. A directional card chooses the nearest view as the camera moves. Baked normals let the light move across it. A rectangular building can keep its corners with four walls and a roof instead.

| Sample | Up close | At a distance | Watch for |
| --- | ---: | ---: | --- |
| Storefront | 12,408 triangles | **10** | The roof stays in place as you turn the corner |
| Lookout | 1,712 triangles | **4** | The door disappears as you pass the back |
| Grove | 13,682,592 tree triangles | **579,828** | The same 1,851 visible trees in both views |

## Install

In Unity 6, open **Window → Package Management → Package Manager**. Choose **+ → Install package from Git URL** and paste this line.

```text
https://github.com/EduardMalkhasyan/Directional-Impostor-Unity.git#v1.2.0
```

**Prefer a download?** [Get the Unity package](https://github.com/EduardMalkhasyan/Directional-Impostor-Unity/releases/download/v1.2.0/com.advancedimposters.urp-1.2.0.tgz) and choose **+ → Install package from tarball**. Leave the file compressed. Use one install method.

**Upgrading from 1.0 or 1.1?** Update the Git URL in place. Rebake to share identical texture slices. The package ID, namespaces, script GUIDs and existing shader path are unchanged. Existing prefabs keep their settings. Rebake from the original model to add cross-fades or a building shell. Replace old sample scripts before importing the new sample.

## Try it

1. In Package Manager select **Directional Impostor Unity → Samples**. Import **Lookout and Grove**.
2. Save the current scene. Choose **Tools → Directional Impostor Unity → Build Storefront**.
3. Open `Assets/ImpostorExamples/Storefront.unity` and press **Play**. On **Main Camera → Storefront Tour**, turn off **Fly** to scrub the distance and angle.
4. Switch **Detail** between **Full**, **Reduced** and **Shell**. Return to **Automatic** and select **Storefront LOD → Impostor Budget** to see the estimated triangle count.

![Three matching camera orbits compare the original 12,408 triangles, the existing 2,448-triangle LOD and the 10-triangle shell](Documentation~/Images/Levels.gif)

**Keep your mesh LODs.** The baker captures the most detailed mesh and adds one final level to a copy of the model. Storefront keeps its 34% transition to the reduced mesh, then switches to the shell at 8% screen height.

For the other two scenes, choose **Build Lookout and Grove** in the same menu. Open **Lookout** to compare rotation or **Grove** to measure a forest. Repeated builds create new folders. The Console shows the path.

[Open the sample walkthrough](Samples~/LookoutAndGrove/README.md)

## Classic LODs vs impostors

**Watch both counters drop.** As the camera pulls back, Unity switches to simpler versions of the building. Each version is a *level of detail* (LOD). Both sides use the same first two meshes. Only the last level changes.

[![The camera moves from 28 to 268 metres. Both sides drop from 12,408 to 2,448 triangles. The last mesh has 232 triangles and the impostor has 10.](Documentation~/Images/Classic-LODs-vs-Impostor.gif)](Documentation~/Images/Classic-LODs-vs-Impostor.gif)

| Distance in this example | Classic mesh LODs | LODs + impostor |
| --- | --- | --- |
| **Close** · under ~52 m | LOD 0 · 12,408 triangles | LOD 0 · 12,408 triangles |
| **Middle** · ~52–220 m | LOD 1 · 2,448 triangles | LOD 1 · 2,448 triangles |
| **Far** · beyond ~220 m | LOD 2 · **232** triangles | LOD 2 · **10** triangles |

**Look at the windows.** On the left, the low mesh uses simple colored panels. On the right, the baker puts images of the full model onto four walls and a roof. The window frames and flower boxes reappear, but they look flat from the side.

The shell uses **95.7% fewer triangles** than this 232-triangle mesh. It also needs 3.33 MiB of textures shared across copies (0.83 MiB with ASTC 4×4). A textured mesh can be cheap too. Compare frame time on your device before choosing.

<details>
<summary><strong>Try all three levels in Unity</strong></summary>

1. [Build Storefront](#try-it) and exit Play Mode. Save [StorefrontComparison.cs](Documentation~/Examples/StorefrontComparison.cs) in `Assets/Editor` using **Download raw file** on GitHub.
2. In the Project window, select the generated `Storefront LOD.prefab`. Choose **Tools → Directional Impostor Unity → Build Three-Level Comparison**.
3. Open the generated `Storefront.unity` scene. Disable the original **Storefront LOD** object, keeping it as the camera target. Drag **Classic** and **With impostor** from the new **LOD Comparison** folder to the same position as the original. Enable one copy at a time.
4. Press **Play**. On **Main Camera → Storefront Tour**, turn off **Fly** and keep **Detail** on **Automatic**. Try **Distance** at **28**, **100** and **250** metres. Toggle between copies at each stop.

The optional script builds a 232-triangle mesh just for this comparison and turns off [cross-fades](#the-mesh-swap) on both copies. The original sample keeps its fades. The baker itself keeps your existing meshes and appends the impostor.

For these distances, use a 42° vertical field of view, LOD bias 1 and maximum LOD level 0. This 13.5 m building switches at 34% and 8% of screen height. Other models and camera settings change the distances. The GIF enlarges both views equally after rendering so the details stay visible. Each counter covers one building at its active level.

</details>

## Bake your model

1. Select a prefab or the root of a visual hierarchy. Start with opaque or alpha-clipped materials.
2. Choose **Tools → Directional Impostor Unity → Baker**. Pick a preset and match **Vertical FOV** to your camera for the distance preview.
3. Choose **Bake LOD prefab…** and save under a new name inside `Assets`. Keep the generated prefab and its matching `.asset` together.
4. Place the new prefab at the original pivot. Hide the original. Move the camera away, then back again.

| Preset | Best for | Bake | Screen height |
| --- | --- | --- | ---: |
| Vegetation | Trees and small props | 12 views × 128 px | 8% |
| Vehicle | Distinct fronts and sides | 24 views × 256 px | 6% |
| Building | Rectangular buildings with flat roofs | 5 faces × 256 px | 12% |
| Custom | Elevation views and animated loops | Adjustable | Adjustable |

**Shortcut** · **Bake Selected** uses the Vegetation defaults. The Baker estimates both texture arrays with mipmaps before saving. For Storefront, ASTC 4×4 reduces the texture data from **3.33 MiB to 0.83 MiB**. Enable it only if both the editor and target GPUs support ASTC.

### Texture memory

**Share identical slices** is on by default in the Baker. For example, two walls can share the same color image and still have different lighting. The baker compares each array separately and only shares layers that match byte for byte at every mip level. It keeps every view at the original resolution.

Check **Inspect baked views** for the stored size after baking. Unique views take the same space as before. Repeated instances of one prefab already share its assets.

In a city scene with six ASTC 4×4 batches, sharing removed 243 duplicate layers. Texture data went from **15.15 to 13.29 MiB** including the lookup maps. All **88 day and night render comparisons** matched pixel for pixel. Savings depend on the asset. [See how to check your own bake](Documentation~/Authoring.md#texture-sharing).

## The mesh swap

![An enlarged tree moves away and returns. The left side switches instantly. The right side draws both LODs across a short interval.](Documentation~/Images/Fade.gif)

**How far away?** A model 8 m tall with one mesh level, 60° vertical FOV and 1× LOD bias starts fading near **70 m** and reaches the card near **87 m** with the Vegetation defaults. Smaller models switch sooner. Lower **Screen height** to keep the mesh farther away.

**What happens to shadows?** Nearby meshes keep their shadow settings. The far card or shell can receive shadows within URP’s main light shadow distance. To cast a simplified shadow, enable **Cast Shadows** on the **Far card** Mesh Renderer. The baker leaves it off by default.

**Why does the counter briefly go up?** Both levels draw during a cross-fade. The close-up above exaggerates the transition with a 31% threshold and 21% fade width. The default is 8% and 2%. Fade width covers a fraction of the outgoing LOD range. Enable **LOD Cross Fade** in URP and use compatible source shaders. Set the width to zero for an instant switch.

<details>
<summary><strong>See the original 8% hard switch and LOD Group Inspector</strong></summary>

![The Sage tree crosses the 8% threshold with a magnified view of the change](Documentation~/Images/Switch.gif)

<img src="Documentation~/Images/Sage-LOD.png" width="520" alt="Unity LOD Group for the hard-switch example">

</details>

## Before and after

In **Grove**, use a 16∶9 Game view. Press **Play**, then select **Main Camera → Impostor Grove → Match README camera**. Toggle **Before · Meshes** and **After · Imposters**.

| Meshes only | Impostors beyond 40 m |
| :---: | :---: |
| ![1,851 mesh trees](Documentation~/Grove-mesh.jpg) | ![77 near meshes and 1,774 cards](Documentation~/Grove.jpg) |
| **13,682,592** triangles · **24** submissions | **579,828** triangles · **10** submissions |
| ![Unity Inspector with the original mesh counts](Documentation~/Images/Grove-Before.png) | ![Unity Inspector with the impostor counts](Documentation~/Images/Grove-After.png) |

**95.8% fewer tree triangles** in this view. The seed, camera and 1,851 visible trees match. Grove uses instanced draws and a fixed 40 m rule. Both modes have tree shadows off.

> **Check frame time on your target device.** Cards can trade vertex work for overlapping pixels. In a separate driving scene, map triangles fell 27.4% across 20 views, but frame time did not consistently improve. [See the test conditions and timings](Documentation~/Benchmarks.md).

### Track your own scene

Add **Impostor Budget** to a parent of baked prefabs. Press Play. Leave **Triangle Target** at **0** to measure only. The Inspector estimates full and current geometry, savings and overlap for the selected camera.

A positive target lets the component shorten switch distances for that hierarchy. **Minimum Scale** limits how close they can move. The target is approximate. Disabling the component restores the original distances. [How the estimate works](Documentation~/Authoring.md#triangle-budget)

## More examples

<details>
<summary><strong>Horse, tree and cottage · textured models through 360°</strong></summary>

These enlarged examples use 32 views at 512 px, about 85 MiB of uncompressed texture arrays per model including mipmaps. The middle column holds a single image. The right column changes view every 11.25°. Each card has six triangles.

**Horse · 731,112 → 6 triangles** · Watch the silhouette narrow as the horse turns head-on.

![Horse mesh compared with a fixed view and a directional card](Documentation~/Images/Horse.gif)

**Tree · 495,064 → 6 triangles** · Look at the gaps between the branches.

![Rotating tree with visible fork in trunk](Documentation~/Images/Tree.gif)

**Cottage · 18,660 → 6 triangles** · Follow the lantern around the corner. Pitched roofs are a good reason to try a card instead of a box.

![Cottage with a lantern and pitched roof](Documentation~/Images/House.gif)

These three CC0 models are separate downloads. The horse uses a single pose. The tree uses LOD 1 with alpha-clipped foliage.

[Bay Horse · Grab3D](https://grab3d.com/models/animals/horse/) · [Tree Small 02 · Rico Cilliers, Poly Haven](https://polyhaven.com/a/tree_small_02) · [Fantasy House · Mint](https://mint.gg/free-3d-models/fantasy-house)

</details>

<details>
<summary><strong>Lookout · view selection and changing light</strong></summary>

![The door and flag change with the direction of the camera](Documentation~/Images/Rotation.gif)

**How can the lighthouse use only four triangles?** The original has 1,712. The baker captures it from 24 angles and trims a flat card around its silhouette. For this model, that leaves four triangles. The card faces the camera and the shader chooses the closest view. Watch the door disappear as you move around the back.

![The same light sweeps across the mesh and the four-triangle impostor](Documentation~/Images/Lighting.gif)

Only the main light moves in this shot. Baked normals preserve the light response on the distant card.

</details>

<details>
<summary><strong>Inspect the baked color, normals and depth</strong></summary>

In **Baker → Inspect baked views**, select `Tower LOD.asset` and scrub **Slice**. **Albedo** shows color and coverage. **Surface** shows normals with depth stored in alpha. These preview tabs are shown in the original Baker layout.

| Albedo | Surface |
| --- | --- |
| ![Unity color preview of the tower](Documentation~/Images/Baker-Albedo.png) | ![Unity normal preview of the tower](Documentation~/Images/Baker-Surface.png) |

</details>

## Troubleshooting

| Symptom | First check |
| --- | --- |
| No sample menu | Import **Lookout and Grove**, let Unity compile and check the Console. |
| Pink or missing model | Use URP and a GPU with texture arrays. Run **Tools → Directional Impostor Unity → Run Bake Checks** in Edit Mode. |
| The roof or corners look wrong | Use Building for axis-aligned rectangular shapes. For irregular shapes, try a card with three elevation rows. |
| The silhouette jumps during rotation | Increase **Views around Y** or move the switch farther away. |
| A loop stands still | Assign a clip and try eight frames. The far animation runs on shader time. |
| Glass or custom shader motion looks different | The standard capture handles base color, tint and alpha clipping. Custom material effects need a specialized capture. |

## Community

[Report a bug](https://github.com/EduardMalkhasyan/Directional-Impostor-Unity/issues/new) with your Unity and URP versions, GPU, preset and a small reproduction. For performance reports, include matching camera views and frame times. Please use models you can share.

[Authoring guide](Documentation~/Authoring.md) · [Samples](Samples~/LookoutAndGrove/README.md) · [Release notes](CHANGELOG.md) · [MIT license](LICENSE)
