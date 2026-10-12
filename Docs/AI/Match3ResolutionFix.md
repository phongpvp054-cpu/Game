# Match-3 resolution investigation — 2026-10-12

Unity 2022.3.62f2, D:/UnityProject/Game. No Git repository or Unity MCP/CLI connection is available. Existing Editor log recorded missing-script warnings before the change.

## Confirmed gameplay cause

GenerateGrid returned immediately after successful RegisterExistingBoard, bypassing ResolveInitialMatchesRoutine. Authored opening triples were therefore left idle. The original implementation also enabled input before the deferred opening check, allowing that check to skip when another routine acquired isProcessing.

GenerateGrid now owns the common initialization lifecycle: cancel obsolete resolution routines, lock input, register or generate the board, and resolve opening matches/cascades before unlocking. Opening resolution spends no player move. Restart replaces pending work.

## Serialized metadata correction

LevelPreviewRoot, LevelPreviewNode, and LevelCell previously shared LevelPreviewMetadata.cs, whose name matched none of those MonoBehaviours. They now each have a matching source file. The old GUID 28b1314b6af7dcb4784d08055eb14b7e moved with LevelPreviewRoot.cs so the scene root reference remains valid. The enum remains in LevelPreviewMetadata.cs. Existing class names and serialized fields remain identical. Scene/prefab YAML was not edited.

The metadata defect is supported by source and scene inspection plus pre-existing missing-script warnings; saved-scene reload in the user's active Editor was not verified.

## Regression evidence

Docs/Tests/Match3ResolutionTests.cs exercises the actual compiled gameplay source in a separate temporary Unity project, with real Unity coroutines, blocks, grid, gravity and refill. The user's active scene was not used for the tests.

Before fix: 5 tests executed; 1 passed and 4 failed. Horizontal/vertical opening matches remained alive, input was not locked, and restart left the triple alive. Swap-created match passed.

After fix: 5 tests executed; 5 passed and 0 failed. Cases: horizontal opening match (without move cost), vertical opening match, immediate opening input lock, swap-created match (one move), restart during pending opening resolution. Each completed resolution also asserts no remaining match.

Results: Logs/Match3Validation/baseline-results.xml and fixed-results.xml. Full runtime source compiled using Unity's Roslyn compiler and the project's response-file references. Only existing obsolete DragonBones API warnings and the unused RocketBooster.launchSpeed field warning were reported.

## Practical limits

Tests validate board logic in Play Mode with synthetic authored layouts; they do not verify the actual game screen, audio/VFX appearance, target-device behavior, or saved-scene metadata reload. Obstacle locks and the rule that newly uncovered blocks wait until the next player move were preserved.

Manual follow-up in the game Editor: allow script compilation, exit and re-enter Play Mode; load an authored horizontal/vertical triple and verify automatic clear without a move; make a swap triple; retry during resolution. Inspect Console for remaining missing-script messages after scene reload.
