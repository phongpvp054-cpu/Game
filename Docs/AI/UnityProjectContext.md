# Unity Project Context

<!-- unity-onboarding:generated:start -->

## Project Summary

- Project root: `D:/UnityProject/Game`
- Last analyzed: 2026-09-23
- Last analyzed commit: unavailable (the project is not inside a Git repository)
- Portrait mobile match-3 game with a jungle/fruit presentation, a rocket collection objective, boosters, procedural levels, and an optional authored level database.

## Confirmed Environment

- Unity version: 2022.3.62f2
- Render pipeline: Built-in Render Pipeline
- Input system: legacy Input Manager (`activeInputHandler: 0`), with mouse/touch abstraction in `Block`
- Target platforms: portrait-first mobile configuration; standalone/editor paths are also present

## Important Packages And Frameworks

| Area | Finding | Confidence | Evidence |
| --- | --- | --- | --- |
| Runtime UI | Runtime IMGUI HUD; uGUI/TextMeshPro packages are installed but the build scene has no Canvas | Confirmed | `Assets/Scripts/PortraitGameHUD.cs`, `Assets/Scenes/SampleScene.unity` |
| Animation | DragonBones runtime drives the monkey/rocket visual | Confirmed | `Assets/DragonBones`, `Assets/Scripts/MonkeyRocketAnimation.cs` |
| Levels | ScriptableObject level database with an IMGUI editor window | Confirmed | `Assets/Scripts/LevelDatabase.cs`, `Assets/Editor/BlockBlastLevelEditorWindow.cs` |
| VFX | Runtime pooled procedural SpriteRenderer effects | Confirmed | `Assets/Scripts/GameFeelVFX.cs` |
| Tests | Unity Test Framework package installed; no first-party tests found | Confirmed | `Packages/manifest.json` |

## Directory Structure

| Path | Purpose | Confidence | Evidence |
| --- | --- | --- | --- |
| `Assets/Scripts` | Authoritative runtime gameplay, HUD, VFX, level data | Confirmed | Source inspection |
| `Assets/Editor` | Level authoring tools | Confirmed | Source inspection |
| `Assets/Resources` | Runtime-loaded fruit, booster, UI, and monkey textures | Confirmed | `Resources.Load` usage and asset inventory |
| `Assets/Scenes` | Build scene | Confirmed | `ProjectSettings/EditorBuildSettings.asset` |
| `Assets/DragonBones` | Third-party animation runtime | Confirmed | Folder contents |
| `Assets/Script` | Legacy prototype scripts; not referenced by the build scene | Likely | Scene GUID inspection and duplicate type structure |

## Assembly Boundaries

| Assembly | Responsibility | Key references | Notes |
| --- | --- | --- | --- |
| `Assembly-CSharp` | Game runtime and imported DragonBones runtime | UnityEngine, uGUI, TextMeshPro | No first-party asmdef; runtime is monolithic |
| `Assembly-CSharp-Editor` | Level authoring tools | Assembly-CSharp, UnityEditor | Editor scripts are correctly kept under `Assets/Editor` |

## Scenes And Startup Flow

- Build scenes: `Assets/Scenes/SampleScene.unity`
- Likely startup scene: `SampleScene`
- Scene loading flow: one scene; `GameManager.Awake` creates the runtime HUD, VFX director, and battle layer, while `GridManager.Start` generates the board.

## Architecture

| Pattern | Finding | Confidence | Evidence |
| --- | --- | --- | --- |
| Runtime ownership | MonoBehaviour-centric single-scene architecture with `GameManager` and `GridManager` singleton entry points | Confirmed | Runtime scripts |
| State updates | C# events from `GameManager` update presentation | Confirmed | `OnGameStateChanged`, `OnWin`, `OnLose` |
| Content authoring | Optional ScriptableObject level definitions; procedural fallback for later/missing levels | Confirmed | `LevelDatabase.cs`, `GameManager.cs` |
| Presentation | Scene-free runtime HUD and pooled procedural VFX | Confirmed | `PortraitGameHUD.cs`, `GameFeelVFX.cs` |

## Coding Conventions

- Namespace style: first-party runtime/editor code uses `BlockBlast`; the legacy prototype under `Assets/Script` is global namespace.
- Serialized fields: predominantly private fields with `[SerializeField]`, though `GridManager` retains some public configuration.
- Async: coroutines for board resolution and motion; no Task/UniTask usage.
- Comments/docs: XML summaries and Vietnamese/English implementation comments are common.

## Testing And Validation

- EditMode tests: none found.
- PlayMode tests: none found.
- CI/build validation: no CI configuration found.
- Current validation route: Unity/Roslyn compile plus visual Play Mode inspection in portrait aspect.

## Available Unity Tooling

| Capability | Status | Evidence |
| --- | --- | --- |
| Unity Editor | available | Unity 2022.3.62f2 process and Editor log |
| Unity CLI | unavailable | `unity` command is not installed/on PATH |
| Unity MCP | unavailable | no provider package/config or callable Unity MCP tools found |
| Console/log read | available through filesystem | `%LOCALAPPDATA%/Unity/Editor/Editor.log` |
| Live scene mutation API | unavailable | no Unity CLI/MCP connection |

## Important Constraints

- Keep the game portrait-safe and preserve the single-scene, runtime-generated presentation model.
- Avoid hand-editing scene/prefab YAML while the Editor has the project open.
- Effects should remain visual-only; gameplay authority stays in `GameManager`/`GridManager`.
- Frequent effects use a bounded object pool (`MaxParticles = 160`) to control allocation and overdraw.

## Unknowns And Confidence

- Final Android/iOS device performance has not been profiled.
- No documented minimum device, frame-rate target, or production build pipeline was found.
- The legacy scripts under `Assets/Script` appear unused, but should not be deleted without explicit cleanup scope.

## Source Files Inspected

- `ProjectSettings/ProjectVersion.txt`
- `ProjectSettings/GraphicsSettings.asset`
- `ProjectSettings/ProjectSettings.asset`
- `ProjectSettings/EditorBuildSettings.asset`
- `Packages/manifest.json`
- `Assets/Scenes/SampleScene.unity`
- `Assets/Scripts/*.cs`
- `Assets/Editor/*.cs`

<!-- unity-onboarding:generated:end -->
