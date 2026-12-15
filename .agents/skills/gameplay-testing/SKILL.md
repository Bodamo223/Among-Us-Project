---
name: gameplay-testing
description: Tests gameplay and Unity integration against GDD acceptance criteria.
---

# gameplay-testing

Use tasks/TEST_MATRIX.md and the applicable AC IDs. Test normal and boundary paths. Use existing Unity test tools if present; prefer simple tests for deterministic calculations and manual Play Mode for scene wiring. Capture actual commands/logs, Unity version, scene, input and expected/observed result. Do not confuse source inspection with a runtime test. Mark PASS, FAIL or NOT RUN; attach evidence path or reason. Do not edit production code during independent verification.
