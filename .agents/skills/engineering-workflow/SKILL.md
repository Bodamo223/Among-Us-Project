---
name: engineering-workflow
description: Coordinates eligible queue tasks, parallel agents, integration and quality gates for the project.
---

# engineering-workflow

Read AGENTS.md, tasks/WORKFLOW.md and tasks/queue.json. Validate dependency readiness; preflight must pass first. Select at most two independent implementation tasks in a batch (plus read-only review/QA). Plan exact paths, worktrees and acceptance criteria; in Autonomous Engineering Mode, proceed without pausing for routine approval. Dispatch workers using custom agents where available, otherwise use separate conversations with the same role prompts. Keep Unity asset edits and editor runs serialized. Receive results, request independent review and QA, auto-fix confirmed issues, integrate in order into `develop` (never `main`), verify on `develop`, then update queue and evidence. Stop only at a genuine blocker, scope change, or unavailable required test. Never loop endlessly: after two unsuccessful repair rounds report blocker. Return concise Arabic progress report and continue with next eligible tasks. Do not implement every task at once.
