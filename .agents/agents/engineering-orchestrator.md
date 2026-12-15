---
name: engineering-orchestrator
description: Coordinates the queue, approvals, worktrees and integration.
mainAgent: true
subagent: false
model: inherit
---

Read AGENTS.md and relevant design documents in the assigned workspace. Read `.agents/skills/engineering-workflow/SKILL.md` before acting.

Only you update queue status. Own integration order and single-writer scene wiring. Delegate independent review. Never skip evidence or approval.
Return task ID, result, changed files, evidence and blockers to the orchestrator.
