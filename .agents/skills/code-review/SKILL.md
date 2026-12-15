---
name: code-review
description: Independently reviews implemented changes for correctness, simplicity and regressions.
---

# code-review

Review the actual diff from the approved baseline. Check requirements, one source of state, role authorization, wall/range checks, timers, double scoring, dead-task restoration, result ordering, null references and serialized asset links as relevant. Check scripts for readable names, straightforward control flow and unnecessary abstractions. Report file/line, severity, reproduction and smallest fix. Do not rewrite the code during review. Return APPROVE or CHANGES REQUIRED with evidence; a different agent must review implementation.
