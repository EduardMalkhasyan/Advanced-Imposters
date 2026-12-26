<h1 align="center">Advanced Imposters</h1>

<p align="center">Keep real meshes up close. Draw distant models with a few triangles each.</p>

<p align="center">
  <strong>Unity 6 · URP</strong> &nbsp;·&nbsp; Odin optional &nbsp;·&nbsp; <a href="LICENSE">MIT</a> &nbsp;·&nbsp; v1.0.0
</p>

<p align="center">
  <a href="#install"><strong>Install</strong></a> &nbsp; · &nbsp; <a href="#tree-and-house">Tree &amp; house</a> &nbsp; · &nbsp; <a href="#the-mesh-swap">Mesh swap</a> &nbsp; · &nbsp; <a href="#live-lighting">Lighting</a> &nbsp; · &nbsp; <a href="#before-and-after">Benchmarks</a> &nbsp; · &nbsp; <a href="#try-it">Inspector</a> &nbsp; · &nbsp; <a href="#bake-your-model">Baker</a> &nbsp; · &nbsp; <a href="https://github.com/EduardMalkhasyan/Advanced-Imposters/releases/download/v1.0.0/com.advancedimposters.urp-1.0.0.tgz">Download .tgz</a>
</p>

[![A bay horse rotates through 360 degrees beside a fixed side image and a six-triangle directional imposter](Documentation~/Images/Horse.gif)](Documentation~/Images/Horse.gif)

**Watch the horse turn head-on.** The original mesh narrows to the width of the chest. The single image in the middle stays broadside. The imposter on the right selects a new view every 11.25°, revealing the opposite flank as it turns.

| Textured model | Original mesh | Distant imposter | What to watch |
| --- | ---: | ---: | --- |
| Horse | 731,112 triangles | 6 triangles | The gaps between the legs and the tail |
| Tree | 495,064 triangles | 6 triangles | The shifting silhouette of the canopy |
| House | 18,660 triangles | 6 triangles | The hanging lantern and the side of the roof |

## Tree and house

[![A textured tree turns, exposing the fork of the trunk and the gaps between the branches](Documentation~/Images/Tree.gif)](Documentation~/Images/Tree.gif)

**Tree.** Follow the fork in the trunk. A branch moves in front of it, then reveals it again. Small gaps between leaves can fill in when the selected view changes. Check foliage at the distance where you intend to switch.

[![A timber cottage rotates from its front door to its side wall and back, compared with a fixed view](Documentation~/Images/House.gif)](Documentation~/Images/House.gif)

**House.** Follow the lantern next to the door. On the far side, the wall hides it. The nearest baked view changes in steps, which are easiest to see along the roofline.

These enlarged comparisons use **32 views at 512 px** and one elevation row. Each model uses about **85 MiB** of uncompressed color and surface textures including mipmaps, shared across instances. For small distant props, start with **12 views at 128 px** (about **2 MiB**). These triangle counts describe one model. [See the measured effect on a full scene](#before-and-after).

<details>
<summary><strong>See the rotating tower included in the sample</strong></summary>

[![One full turn showing the mesh, a fixed front image and a directional imposter with a live view counter](Documentation~/Images/Rotation.gif)](Documentation~/Images/Rotation.gif)

**Watch the door and the flag.** The middle card always shows the front. On the right, the door disappears around the back and the flag turns edge-on, just as they do on the original mesh.

The tower goes from **1,712 triangles to 4**. Its material selects the nearest of **24 baked views** at 15° intervals. Stored depth shifts the texture slightly between views. At this enlarged size you can still see small steps in the railing.

</details>

## The mesh swap

[![Camera moves away from the Sage tree and back. A four-times enlargement shows the exact frame where Unity switches LOD.](Documentation~/Images/Switch.gif)](Documentation~/Images/Switch.gif)

Watch the center tree. When its screen height drops below **8%**, Unity switches from **7,392 triangles to 6**. Move closer and the mesh returns. The right panel magnifies the same frame. Look at the small branches under the canopy to spot the change.

<p align="center">
  <a href="Documentation~/Images/Sage-LOD.png"><img src="Documentation~/Images/Sage-LOD.png" width="520" alt="Unity LOD Group Inspector for Sage with the second level at 8 percent and Fade Mode set to None"></a>
</p>

The generated prefab uses a **hard switch**. Set **Relative screen height** to `0.05` in the Baker to keep the mesh visible longer. The **Grove** stress test uses a separate 40 m distance rule for instanced trees.

## Live lighting

[![Directional light sweeps across the stationary tower and imposter while the camera stays fixed](Documentation~/Images/Lighting.gif)](Documentation~/Images/Lighting.gif)

**Only the sun moves.** Follow the bright stripe across the red wall. Each view stores surface directions, called normals, so the shader can respond to the current main light and ambient lighting. The far object is still a thin mesh. Look for the difference in the roof and rails.

<details>
<summary><strong>How the GIFs were recorded and where to get the models</strong></summary>

All six GIFs use Unity 6.3 URP renders. The labels were added after capture. The same orthographic camera sees the rotating mesh, one fixed slice and a rotating directional card. The center column holds one view with depth correction off. The right column uses the package shader with the default depth correction.

The three textured models are [CC0](https://creativecommons.org/publicdomain/zero/1.0/) examples for this guide. Their source meshes and textures are separate downloads. Each turn takes 96 frames in 3.75° increments, with 32 baked views. The horse holds a single pose throughout the rotation.

- [Bay Horse · Grab3D](https://grab3d.com/models/animals/horse/) — static pose, side view as the starting slice. The triangle count is the imported mesh count in Unity.
- [Tree Small 02 · Rico Cilliers, Poly Haven](https://polyhaven.com/a/tree_small_02) — LOD 1 with textured branches and trunk, two-sided leaf cutouts and a 0.4 alpha threshold.
- [Fantasy House · Mint](https://mint.gg/free-3d-models/fantasy-house) — a textured facade with an asymmetrical roof and lantern.

The included **Lookout and Grove** sample builds the tower and Sage tree used below. Those three captures play at 20 frames per second.

- **Tower rotation** uses an orthographic camera so all three columns share a viewing direction. The mesh and directional imposter rotate 3° per frame. The middle card holds the front slice with depth correction off.
- **Switch** uses the generated `Sage LOD.prefab`, a 42° perspective camera and LOD bias 1. Each of the 120 automatic frames was checked against separate renders forced to LOD 0 and LOD 1. The switch happens between 8.1% and 7.8% on the way out. Only the center tree is measured.
- **Lighting** holds the tower and camera still. The main light sweeps left to right and back with shadow casting off.

</details>

## Before and after

| Before · meshes only | After · distant imposters |
| :---: | :---: |
| [![All 1,851 visible trees drawn as meshes](Documentation~/Grove-mesh.jpg)](Documentation~/Grove-mesh.jpg) | [![The same view with 77 meshes and 1,774 imposters](Documentation~/Grove.jpg)](Documentation~/Grove.jpg) |
| **13,682,592** triangles · **24** submissions | **579,828** triangles · **10** submissions |

**95.8% fewer tree triangles** and **58.3% fewer tree submissions** in the included Grove scene. Click either image for the full 1280 × 720 capture. The camera, seed, frustum and visible trees match. This example starts with dense 7,392-triangle meshes and switches to six-triangle cards beyond 40 m. Both modes have tree shadows off.

### How much could it help my game?

For a first estimate, multiply the number of visible distant instances by the difference between your current far mesh and a card. For 1,000 trees switching from 500 triangles to 6, that saves **494,000 submitted triangles per frame**. A game with efficient LODs has less room to improve.

| Real driving scene · Low, before | Same camera · Low, after |
| :---: | :---: |
| [![Ridge on Low with the existing tree LODs](Documentation~/Ridge-before.jpg)](Documentation~/Ridge-before.jpg) | [![Ridge on Low with more of the distant canopy visible](Documentation~/Ridge-after.jpg)](Documentation~/Ridge-after.jpg) |
| **243,324** map triangles · **233** omissions | **153,664** map triangles · **0** omissions |

The driving scene already used 48–58 triangle tree LODs. A custom renderer used this package’s baker with its own lighting, culling and compressed textures. The ridge view used **36.8% fewer map triangles** and restored all 233 budget omissions. Submissions rose from 137 to 149. Across 20 matched views with imposters enabled for comparison, map triangles fell **27.4%** and submissions fell **1.3%** on average.

> [!IMPORTANT]
> **Triangle savings and FPS gains are different measurements.** Both modes held about 60 FPS at the cap. On the moving Low test the uncapped median frame took 4.92 ms with meshes and 5.15 ms with cards. Overlapping leaves can cost more pixels to shade. Profile your target device before choosing a switch distance.

[See test conditions and timings](Documentation~/Benchmarks.md) · [Inspect the generated tower](Documentation~/Lookout.jpg)

## Install

Open **Window → Package Management → Package Manager** in Unity 6. Choose **+ → Install package from Git URL**, paste the line below and confirm.

```text
https://github.com/EduardMalkhasyan/Advanced-Imposters.git#v1.0.0
```

**Prefer a file?** [Download the package](https://github.com/EduardMalkhasyan/Advanced-Imposters/releases/download/v1.0.0/com.advancedimposters.urp-1.0.0.tgz), keep it compressed and choose **+ → Install package from tarball**. Pick one install method.

<details>
<summary><strong>Already using an embedded copy or a different package ID?</strong></summary>

Back up the project. Replace the existing package in one change and keep your generated assets. Keep a single copy of any imported sample scripts.

- Package ID — `com.advancedimposters.urp`
- Assemblies and namespaces — `AdvancedImposters` and `AdvancedImposters.Editor`
- Shader — `Advanced Imposters/Directional`
- Include directory — `Packages/com.advancedimposters.urp/`

Open a baked prefab, check both LODs and run **Tools → Advanced Imposters → Run Bake Checks**.

</details>

## Try it

1. Select **Advanced Imposters** in Package Manager. Open **Samples** and import **Lookout and Grove**.
2. Save your current scene. Choose **Tools → Advanced Imposters → Build Lookout and Grove**.
3. In the Project window open `Assets/ImpostorExamples/Grove.unity`. Press **Play**, then select **Main Camera**.
4. In **Impostor Grove**, click **Match README camera**. Use a 16∶9 Game view. Switch between **Before · Meshes** and **After · Imposters**. Watch the triangle and submission counters.

| Before · all meshes | After · distant imposters |
| :---: | :---: |
| [![Grove Inspector in Play Mode showing 1,851 mesh trees, 24 submissions and 13,682,592 triangles](Documentation~/Images/Grove-Before.png)](Documentation~/Images/Grove-Before.png) | [![Grove Inspector in Play Mode showing 77 meshes and 1,774 cards, 10 submissions and 579,828 triangles](Documentation~/Images/Grove-After.png)](Documentation~/Images/Grove-After.png) |

**Try the turntable.** Open **Lookout** and press Play. Select **Main Camera → Lookout Turntable**, clear **Turn** and scrub **Angle**. This scene shows the two moving columns from the first GIF. Compare the railings, flag and base at the same angle.

![Original tower on the left and intentionally enlarged far card on the right](Documentation~/Lookout.jpg)

## Bake your model

1. Select the model prefab or the root of its visual hierarchy. Start with an opaque or alpha-clipped model with saved meshes and materials.
2. Choose **Tools → Advanced Imposters → Bake Selected** and save to a **new** prefab name under `Assets`.
3. Place the generated prefab by itself. Move the camera away. Unity’s LOD Group switches from the original mesh to the card automatically. Keep the matching `.asset` beside the prefab.

### Inspect a bake

Open **Tools → Advanced Imposters → Baker**. For the tower example, assign `Tower.prefab` as the source. Set **Views around Y** to 24, **Elevation rows** to 1 and **Per view** to 256 px. Under **Inspect baked views**, assign `Tower LOD.asset`. Set **Slice** to 3 and switch tabs. You can inspect an existing asset without baking it again.

| Albedo · color and cutout | Surface · normals and depth |
| :---: | :---: |
| [![Unity Baker showing Tower, 24 horizontal views, one elevation row, 256 px per view and the albedo preview for slice 3](Documentation~/Images/Baker-Albedo.png)](Documentation~/Images/Baker-Albedo.png) | [![The same slice in the Surface tab with color-coded normals. Depth is stored in alpha.](Documentation~/Images/Baker-Surface.png)](Documentation~/Images/Baker-Surface.png) |

**Albedo** shows what stays visible against the checkerboard. **Surface** shows the normals as colors. Its alpha channel stores depth. Scrub **Slice** to check every direction. This tower uses 24 views at 256 px, about **16 MiB** including mipmaps. For a small prop, try the default 12 views at 128 px first, about **2 MiB**.

| What you see | What to try in **Baker** |
| --- | --- |
| A distinct jump as you walk around | Increase **Views around Y** from 12 to 24. |
| The roof disappears on hills | Try **3 elevation rows**. |
| The switch happens too close | Reduce **Relative screen height** from 0.08 to 0.05. |
| Texture memory is too high | Use 64 px instead of 128 px for small objects. |
| A looping character stands still | Assign a clip and start with 8 frames. Far playback uses shader time. |

## Troubleshooting

- **No sample menu** — Import the sample, wait for compilation and check the Console.
- **Pink or missing models** — Use URP with texture array support. Check instancing variants on the player. Run **Tools → Advanced Imposters → Run Bake Checks** in Edit Mode.
- **Transparent surfaces or animated shaders look different** — The standard capture uses the base texture, tint and alpha clipping. Glass, shader-driven motion and custom materials need a specialized capture.
- **Git download fails** — Check that Git is installed and restart Unity, or use the tarball linked above.

[Authoring and C# API](Documentation~/Authoring.md) · [Sample guide](Samples~/LookoutAndGrove/README.md) · [Unity Git install guide](https://docs.unity3d.com/6000.3/Documentation/Manual/upm-ui-giturl.html) · [MIT license](LICENSE)
