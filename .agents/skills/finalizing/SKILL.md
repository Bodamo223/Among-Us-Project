---
name: finalizing
description: Finalizes a reviewed task or prepares a verified project release.
---

# finalizing

Check acceptance criteria, diff, tests, review verdict, integration evidence and outstanding blockers. Ensure only approved files changed, no missing references or .meta files, and no temporary debug shortcuts remain. Return changed files, verification results, remaining limitations and simple Arabic handoff notes. For release verify all three maps in the actual build, rubric items, licenses and submission checklist. Never mark done yourself; orchestrator records it after verified integration into `develop` (never merge to `main` without explicit human release approval).
