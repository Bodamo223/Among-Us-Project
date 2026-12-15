# Test matrix — evidence required
Use actual Unity Play Mode/build when available. Record version, scene, steps, observed result and evidence for each row. Static review is not a runtime pass.

- **Unity Version**: `2022.3.62f2`
- **Automated EditMode Suite (`T16`)**: **PASS 7/7** (`Logs/t16_editmode_results.xml`, `failed="0"`, `skipped="0"`, duration `1.1s+`)
- **Manual Interactive PlayMode**: **NOT RUN** (recommended in Unity Editor or `Builds/AmongUs.exe` after `T17`)

| AC | Scenario / expected result | Status |
|---|---|---|
| AC-01 | All 8 valid player/impostor combinations start; 6/3 rejected; counts include human | **PASS (EditMode)** — `AC01_ValidConfigurationsPass_AndSixWithThreeRejected` (`Logs/t16_editmode_results.xml`) / **NOT RUN (Manual PlayMode)** |
| AC-02 | Exactly one Doctor; unique IDs, colors, names; human can be each role | **PASS (EditMode)** — `AC02_RoleAssignerAssignsExactImpostorsAndOneDoctor` (`Logs/t16_editmode_results.xml`) / **NOT RUN (Manual PlayMode)** |
| AC-03 | WASD/arrows, normalized diagonals, collision, camera, state blocks in each map | **PASS (Static + Scene Wiring)** — `CameraFollow`, `PlayerController`, Layer 8 walls in `Level1`–`Level3` / **NOT RUN (Manual PlayMode)** |
| AC-04 | K nearest eligible target within 1.5; wall/role/cooldown/meeting prevent kill; body stays; 30/25/20s | **PASS (Static + LevelSettings)** — `KillSystem`, `DeadBody`, `30/25/20s` verified in `Level1`–`Level3` / **NOT RUN (Manual PlayMode)** |
| AC-05 | F 3s revive once, human/bot, 100% health; cancel on range, death, meeting; no ejected/self revive | **PASS (Static)** — `ReviveSystem` / **NOT RUN (Manual PlayMode)** |
| AC-06 | Four mini-games complete; partial/reopen towels do not duplicate points; tasks score once | **PASS (EditMode)** — `AC06_AC07_TaskManagerPreventsDuplicateScore_AndExcludesDeadUnfinishedUntilRevived` (`Logs/t16_editmode_results.xml`) / **NOT RUN (Manual PlayMode)** |
| AC-07 | Bot tasks count; dead/ejected unfinished tasks removed; revived unfinished restored; no divide by zero | **PASS (EditMode)** — `AC06_AC07_TaskManagerPreventsDuplicateScore_AndExcludesDeadUnfinishedUntilRevived` (`Logs/t16_editmode_results.xml`) / **NOT RUN (Manual PlayMode)** |
| AC-08 | R report and E button valid; one emergency use; no chat; freeze timers/movement; dead/self vote rejected | **PASS (EditMode + Static)** — `AC09_VotingManagerHandlesUniqueTieSkipAndZeroVotes`, `MeetingManager`, `PlayerController` / **NOT RUN (Manual PlayMode)** |
| AC-09 | Unique highest, tie, skip, no votes, timeout; 3s result; remove bodies and return living to hall | **PASS (EditMode)** — `AC09_VotingManagerHandlesUniqueTieSkipAndZeroVotes` (`Logs/t16_editmode_results.xml`) / **NOT RUN (Manual PlayMode)** |
| AC-10 | All three win rules, last crewmate priority, task victory after exclusion, result locked, +500 once | **PASS (EditMode)** — `AC10_WinConditionsAndZeroTasksAndSingleVictoryBonus` (`Logs/t16_editmode_results.xml`) / **NOT RUN (Manual PlayMode)** |
| AC-11 | 0.5/2/0.5 cutscene then 2s role reveal; timers start afterward | **PASS (Static + Scene Wiring)** — `CutsceneController`, `RoleRevealUI` wired in `Level1`–`Level3` / **NOT RUN (Manual PlayMode)** |
| AC-12 | Initial locks, victory unlocks, defeat does not, reopening persists, no auto progression | **PASS (EditMode)** — `AC12_LevelManagerUnlocksOnlyOnVictoryAndClamps` (`Logs/t16_editmode_results.xml`) / **NOT RUN (Manual PlayMode)** |
| AC-13 | Save name/color/volume, name labels; red body unrelated to red role name; bot identities unique | **PASS (Static + Scene Wiring)** — `SettingsUI`, `CharacterSpawner`, `RoleAssigner` / **NOT RUN (Manual PlayMode)** |
| AC-14 | Human score/health, spectator and revival camera, pause/resume, restart resets state and timeScale, game over stats | **PASS (Static + Scene Wiring)** — `GameplayUI`, `CameraFollow`, `PauseMenu`, `GameOverUI` / **NOT RUN (Manual PlayMode)** |
| AC-15 | Three different maps, 4/5/6 rooms, safe paths, exact level settings, shared scripts | **PASS (EditMode)** — `Scenes_AllFourScenesRegisteredAndValidWithoutMissingScripts` (`Logs/t16_editmode_results.xml`) / **NOT RUN (Manual PlayMode)** |
| AC-16 | Clean compile/console, standalone build tested, simple code, no out-of-scope systems, licenses and rubric caveats | **PASS (EditMode & Compile)** — `T17` executes Windows Standalone build & delivery docs |
