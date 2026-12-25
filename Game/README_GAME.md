# Game package

This folder contains the source game project:

- **PWA / web version:** `index.html`, `src/`, `package.json`; run `npm install` then `npm run dev`.
- **Unity version:** open this folder in **Unity 2022.3.62f2**. `Assets/`, `Packages/` and `ProjectSettings/` are at the folder root. Run **Ataginsk → Setup models and animator** if needed, then enter Play mode.

This is a source package, not a verified Unity build. All 30 runtime C# scripts
passed a GitHub Actions reference compile against Unity 2022.3.62. Unity Editor
import, editor-script compilation, Play mode, gameplay acceptance and FPS remain
unverified in the sandbox. See `UNITY_REPORT.md` and `README_RU.md`.
