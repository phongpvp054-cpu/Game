# Unity Project Context

<!-- unity-onboarding:generated:start -->

## Project Summary

- Root: D:/UnityProject/Game. Analyzed 2026-10-14, HEAD 5473432. Working tree already has SampleScene.unity modified; analysis includes saved files, not unsaved Editor state.
- Portrait 2D fruit match-3 with monkey/rocket collection, obstacles, boosters and 50 database entries.

## Confirmed Environment

- Unity 2022.3.62f2 (7670c08855a9). Built-in pipeline (GraphicsSettings custom pipeline null; no URP/HDRP manifest dependency).
- Legacy Input Manager, activeInputHandler 0; mouse/touch code in Block.
- Portrait configuration and editor/standalone input paths; production target-device/build readiness unverified.

## Important Packages And Frameworks

| Area | Finding | Evidence |
|---|---|---|
| Runtime UI | Serialized Canvas, uGUI, TMP, UIManager; PortraitGameHUD empty compatibility class | SampleScene, UIManager.cs, PortraitGameHUD.cs |
| Animation | DragonBones monkey armature | MonkeyRocketAnimation.cs, Assets/DragonBones |
| Audio | FMOD events with Resources/Audio fallbacks and AudioSource music | GameAudio.cs, Assets/Plugins/FMOD |
| Data | ScriptableObject LevelDatabase assigned in scene, 50 entries | GameManager.cs, Assets/Data/BlockBlastLevelDatabase.asset |
| VFX | Procedural pooled sprites, 52 initial particles/160 maximum | GameFeelVFX.cs |
| Testing | Test Framework 1.1.33 installed; five reference PlayMode cases in Docs | manifest.json, Docs/Tests/Match3ResolutionTests.cs |

## Directory Structure And Assemblies

- Assets/Scripts: first-party runtime; Assets/Editor: authoring/scene builders; Assets/Data: database; Assets/Resources: runtime-loaded visuals/audio/settings.
- Assets/Scenes: SampleScene, sole enabled build scene.
- The old Assets/Script prototype folder has been removed. Assets/DragonBones and Plugins/FMOD are vendor code.
- No first-party asmdef under runtime/editor roots: Assembly-CSharp and Assembly-CSharp-Editor, FMOD assemblies separate.

## Scenes And Startup Flow

- GameManager.Awake sets singleton, adds audio/VFX if missing, adds secondary battle, StartNewGame loads preferences and applies level.
- SetupRound prefers database entry, otherwise hard-coded campaign fallback. Scene links database GUID b2d967ca1f4d4ae5a03c5b79e1ef6b0c. First database level: 4×5, 5 moves, 2 rockets, 3 colours.
- GridManager.Start calls GenerateGrid: lock input, register complete matching LevelBoard scene preview or generate from data, resolve opening matches without move cost, unlock. SpawnPreview hidden. Scene preview and database can differ.
- UIManager.Start subscribes state/result events, wires buttons, hides modals, wires authored settings or creates fallback.

## Architecture And Rules

- Confirmed MonoBehaviour single-scene architecture, singleton entry points, C# state/result events, ScriptableObject data, coroutine motion/board resolution.
- Legal swaps are kept and cost one move even without match. Scan all horizontal/vertical triples, HashSet merges duplicate coordinates. Rocket/locked cells excluded.
- Resolution: clear matches and hit adjacent obstacles, collapse segmented columns, wait, evaluate rockets, refill, wait, scan cascade. 10 score/cell and +50 for each further cascade; no extra move.
- All obstacles lock underlying fruit. Released fruit excluded from current match cascade. Vine variants spread at most one cell per completed swipe.
- Rocket exactly on line is ignited; below line launches immediately, including same evaluation after crossing. CanLaunchFromMove exists but is not called by current evaluation.
- Win authority: collected rocket objective. Loss: board moves exhausted after resolution. Battle AP/enemy results do not end level. Win pauses game and stops board coroutines.
- Boosters: Hammer one target, Bomb 3×3, ExtraMoves +5, Shuffle colour permutation; own inventory, no UseMove. Obstacle absorbs booster hit before underlying fruit. RocketBooster column-clear API not wired to current four UI buttons.
- Preferences: coins, high score, audio volumes; no current-round/board/inventory persistence found. Score resets only on StartNewGame, not SetupRound.

## Coding Conventions

- BlockBlast runtime namespace, BlockBlast.Editor tooling; prototype global names. Private serialized fields and read-only public properties; GridManager also has public config. Coroutines, Vietnamese/English comments. Comments can be stale; verify callers.

## Testing And Validation

- Historical XML dated 2026-10-12: five match-resolution tests passed, zero failed. Report describes a separate temporary Unity test project. Docs source is not automatically an Assets test assembly.
- Initial explanation request did not compile/run tests. Follow-up comment-only request: runtime and Editor source compiled before/after using Unity Roslyn and project references; 34 C# sources have identical tokens/directives and valid syntax in two preprocessor configurations. No fresh gameplay tests, Play Mode, player builds or profiling.
- Vietnamese reading comments added to 42 first-party source files (449 C# methods/constructors/local functions); see Docs/HuongDanDocComment.md.

## Available Unity Tooling

- Filesystem source/scene/settings inspection available. No callable Unity MCP provider exposed in this session; manifest has no provider. Other provider configs or running Editor/CLI connectivity not verified. No install/change performed.

## Important Constraints And Unknowns

- Gameplay authority stays in GameManager/GridManager; preserve portrait and authored scene visuals. Follow-up annotations change comments only; no executable tokens, scene/prefab/package/settings or level data changed.
- Database/scene/JSON consistency unresolved: level 1 asset moves 5 versus JSON 14 and fallback 22; layouts/queues also differ. Old GameDesignDocument is stale on data selection, HUD and rocket timing.
- All-level solvability, device performance, final rocket animation after pause, FMOD volume slider behaviour and unsaved Editor state unverified.

## Source Files Inspected

- ProjectVersion, GraphicsSettings, ProjectSettings, EditorBuildSettings, Packages/manifest.
- SampleScene, database asset/meta, runtime scripts including GameManager/GridManager/Block/UIManager/BoardObstacle/LevelDatabase/GameAudio/GameFeelVFX/MonkeyRocketAnimation and metadata/compatibility helpers.
- Editor authoring APIs, LevelPreviewBuilder, the removed prototype BoardManager, GameDesignDocument, existing context and Match3ResolutionFix, reference test source, fixed-results.xml and level_01.json.
- User-facing documents: Docs/KichBanTrinhBayGame.md and Docs/GiaiThichCodeGame.md.

<!-- unity-onboarding:generated:end -->
