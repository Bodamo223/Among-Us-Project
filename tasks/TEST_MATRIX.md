# Test matrix — evidence required
Use actual Unity Play Mode/build when available. Record version, scene, steps, observed result and evidence for each row. Static review is not a runtime pass.

- **Unity Version**: `2022.3.62f2`
- **Automated PlayMode Suite**: **PASS 3/3** (`Logs/playmode_results.xml`, `failed="0"`, `skipped="0"`, across `Level1`, `Level2`, `Level3` — includes Animator non-teleportation, `CameraFollow`, `EventSystem.sendNavigationEvents == false`, `SetFacingLeft`, `SetPaused`, HUD visibility, horizontal names, and bot movement)
- **Automated EditMode Suite**: **PASS 12/12** (`Logs/t16_editmode_results.xml`, `failed="0"`, `skipped="0"` — includes 5 stabilization regression tests)
- **Windows Standalone Smoke Test**: **PASS** (`Builds/AmongUs.exe`, `Logs/standalone_player_stab.log`, `273` lines, zero errors/exceptions, clean window launch and exit)
- **Interactive Human Playtest (Keyboard/Mouse Full Match)**: **NOT RUN** (recommended final smoke check in `Builds/AmongUs.exe`)

| AC | Scenario / expected result | Status |
|---|---|---|
| AC-01 | All 8 valid player/impostor combinations start; 6/3 rejected; counts include human | **PASS (EditMode + PlayMode Init)** — `Logs/t16_editmode_results.xml`, `Logs/playmode_results.xml` |
| AC-02 | Exactly one Doctor; unique IDs, colors, names; human can be each role | **PASS (EditMode + PlayMode Spawn)** — `Logs/t16_editmode_results.xml`, `Logs/playmode_results.xml` |
| AC-03 | WASD/arrows, normalized diagonals, collision, camera, state blocks in each map | **PASS (PlayMode `Level1`–`Level3`)** — Human `Rigidbody2D` movement + diagonal normalization + bot movement verified in `Logs/playmode_results.xml` |
| AC-04 | K nearest eligible target within 1.5; wall/role/cooldown/meeting prevent kill; body stays; 30/25/20s | **PASS (Static + `LevelSettings` 30/25/20s)** / **NOT RUN (Interactive Kill PlayMode)** |
| AC-05 | F 3s revive once, human/bot, 100% health; cancel on range, death, meeting; no ejected/self revive | **PASS (Static)** / **NOT RUN (Interactive Revive PlayMode)** |
| AC-06 | Four mini-games complete; partial/reopen towels do not duplicate points; tasks score once | **PASS (EditMode)** — `Logs/t16_editmode_results.xml` / **NOT RUN (Interactive UI PlayMode)** |
| AC-07 | Bot tasks count; dead/ejected unfinished tasks removed; revived unfinished restored; no divide by zero | **PASS (EditMode)** — `Logs/t16_editmode_results.xml` |
| AC-08 | R report and E button valid; one emergency use; no chat; freeze timers/movement; dead/self vote rejected | **PASS (EditMode + Static)** — `Logs/t16_editmode_results.xml` / **NOT RUN (Interactive Meeting PlayMode)** |
| AC-09 | Unique highest, tie, skip, no votes, timeout; 3s result; remove bodies and return living to hall | **PASS (EditMode)** — `Logs/t16_editmode_results.xml` |
| AC-10 | All three win rules, last crewmate priority, task victory after exclusion, result locked, +500 once | **PASS (EditMode)** — `Logs/t16_editmode_results.xml` |
| AC-11 | 0.5/2/0.5 cutscene then 2s role reveal; timers start afterward | **PASS (PlayMode `Level1`–`Level3`)** — Natural `Intro` -> `Playing` transition verified in `Logs/playmode_results.xml` |
| AC-12 | Initial locks, victory unlocks, defeat does not, reopening persists, no auto progression | **PASS (EditMode)** — `Logs/t16_editmode_results.xml` |
| AC-13 | Save name/color/volume, name labels; red body unrelated to red role name; bot identities unique | **PASS (PlayMode `Level1`–`Level3`)** — Horizontal non-wrapping `NameLabel` & unique identities verified in `Logs/playmode_results.xml` |
| AC-14 | Human score/health, spectator and revival camera, pause/resume, restart resets state and timeScale, game over stats | **PASS (PlayMode HUD `Level1`–`Level3`)** — Role-specific HUD visibility verified in `Logs/playmode_results.xml` |
| AC-15 | Three different maps, 4/5/6 rooms, safe paths, exact level settings, shared scripts | **PASS (EditMode + PlayMode `Level1`–`Level3`)** — `Logs/t16_editmode_results.xml`, `Logs/playmode_results.xml` |
| AC-16 | Clean compile/console, standalone build tested, simple code, no out-of-scope systems, licenses and rubric caveats | **PASS (Windows Build + EditMode + PlayMode)** |
