# Release notes

## Unreleased

- Rebaking a building detects inset corners and projects a single silhouette around visible walls below the roof. Rectangular facades keep their separate wall views. Existing assets keep their original mapping until rebaked.

## 1.2.0

- Share identical color and surface layers independently in RGBA32 and ASTC 4×4 bakes. Preserve every view, frame, resolution and mip level.
- Show the stored texture size and layer count in **Inspect baked views**. Preview views in their original order.
- Enable sharing by default in the Baker and **Bake Selected**. Existing bakes still work. Scripts can opt in with `shareSlices: true`.
- Check for single-byte mip differences, repeated poses, stable subassets and switching sharing off on rebake.

## 1.1.0

- Add a building preset that captures four walls and a roof in ten triangles. The new Storefront scene compares all three levels of detail.
- Keep up to seven mesh levels from an existing root LOD Group. Use spatial cross-fades or a hard switch.
- Preview switch distance and texture size in the Baker. Choose Vegetation, Vehicle, Building or Custom settings.
- Compress both texture arrays with optional ASTC 4×4 on supported GPUs.
- Monitor visible triangles and fade overlap with Impostor Budget. Earlier transitions are opt-in.
- Render cards and shells in URP Forward and Deferred with depth and normal passes.
- Verify the bake, reimport and rebake paths from the Tools menu. Protect unpaired assets when saving a prefab.
- Rename the repository and Unity menus to Directional Impostor Unity. Existing package IDs, namespaces, shaders and script GUIDs remain compatible.

## 1.0.0

- Initial Unity 6 URP release with directional cards, baked normals and depth, loop capture, Lookout and Grove.
