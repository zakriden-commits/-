# Diagnostic model previews

These five PNG pairs compare the pristine source mesh with the prepared FBX:

- `sedan_before_after.png`
- `character_before_after.png`
- `building1_before_after.png`
- `building2_before_after.png`
- `building3_before_after.png`

They were produced without EGL by exporting Blender mesh data and rasterizing
it with a CPU depth buffer. **They are software previews, not Unity screenshots.**
They do not validate Unity import, materials/textures, Humanoid avatar mapping,
animation playback, foot contact, gameplay flow or FPS. The humanoid preview
uses material colors but does not sample the source palette texture.

Building3's source has three facade levels; the prepared asset has five by
copying two real facade bands and moving the original roof. See
`../../UNITY_REPORT.md` for measured bounds and the checks that remain for
Unity 2022.3.
