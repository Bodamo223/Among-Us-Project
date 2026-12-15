# Among Us — engineering rules
Read docs/GDD.md v1.1 (game rules), docs/ARCHITECTURE.md v1.1 (implementation), docs/REQUIREMENTS_VALIDATION.md v1.1 (rubric caveats), and tasks/queue.json before changing code. Do not reinterpret approved requirements. If these conflict, stop the affected task and report the exact conflict.

## Scope and simplicity
- Unity 2D, one human and bots, three maps; no networking, lobby, chat, playable ghosts, vents, sabotage, inventory, or unapproved feature.
- Use readable beginner-level C#, MonoBehaviour, enums, lists, direct method calls, serialized Inspector references, simple coroutines and Unity built-ins. No ECS, DI container, event bus, advanced pathfinding, external package or broad refactor without approval. Do not optimize for the number of classes or agents.
- Use the same scripts and prefabs across levels. Character owns identity and life status; GameManager owns match state; systems validate actions; UI only requests and displays. Use IDs, never colors or names as identity keys.
- Follow approved controls, level values, health, scoring, Doctor, bot and victory rules. No arbitrary items. Preserve exact rubric caveats; do not invent TA confirmation.
- Keep scripts, identifiers and comments in simple English. Human documentation uses simple Arabic with English technical terms. Comments explain non-obvious rules only. No dead code, placeholders presented as features or false test results.

## Execution and safety
- Only the engineering orchestrator writes tasks/queue.json. Each worker receives a task ID, exact owned paths, approved plan and baseline commit. Dependencies must be done on the integration branch, not merely written by another agent.
- Before coding, inspect Unity version, manifest, Input System, render pipeline, current scenes and Git status. Never upgrade Unity, packages or modify ProjectSettings without an explicit reason and approval. No downloading unlicensed assets; record provenance.
- Use separate Git worktrees/branches for concurrent writers. Never write the same script, prefab, scene, .meta or project settings concurrently. One integrator owns Unity asset wiring. Do not assume a subagent workspace is isolated: verify paths and Git branches. If isolation is unavailable, run writes sequentially. Do not launch several Unity editors against one project/worktree.
- Preserve .meta files; do not overwrite user changes, reset/clean destructively, push, or merge to main without approval. Use the existing .gitignore; propose additions, never replace it blindly.
- Use planning, implementation, testing, independent code-review and finalizing skills. Record evidence and blockers. No task marked done without applicable tests, independent review, integration and quality gate verification. If Unity cannot run, say NOT RUN and block the applicable gate. Do not invent results.
- Autonomous Engineering Mode is active: plan, select eligible tasks (max 2 parallel writers in isolated worktrees), implement, test, independently review, auto-fix confirmed issues, merge verified tasks into `develop`, and update `tasks/queue.json` without pausing for routine human approvals. Only stop when a genuine blocker requires human intervention, when approved game requirements would change, or before merging into `main` / performing destructive operations.
- Keep human informed with concise Arabic progress reports (with English technical terms) without waiting for responses. Do not spend time building another orchestration framework inside the game.
