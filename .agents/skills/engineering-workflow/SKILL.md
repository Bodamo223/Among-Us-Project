---
name: engineering-workflow
description: Coordinates eligible queue tasks, parallel agents, integration and quality gates for the project.
---

# engineering-workflow

Read AGENTS.md, tasks/WORKFLOW.md and tasks/queue.json. Validate dependency readiness; preflight must pass first. Select at most two independent implementation tasks in a batch (plus read-only review if useful). Plan, show exact paths, worktrees and acceptance criteria and obtain approval. Dispatch workers using custom agents where available, otherwise use separate conversations with the same role prompts. Keep Unity asset edits and editor runs serialized. Receive results, request independent review, fix issues, integrate in order after approval, verify on integration branch, then update queue and evidence. Stop at a blocked dependency, approval gate or unavailable test. Never loop endlessly: after two unsuccessful repair rounds report blocker. Return concise Arabic summary with next eligible tasks. Do not implement every task at once.
