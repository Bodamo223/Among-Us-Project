---
name: project-preflight
description: Inspects an existing Unity project before any implementation or environment change.
---

# project-preflight

Read the three design documents. Inspect root, Git status and branch, ProjectVersion.txt, manifest.json, input configuration, render pipeline, scene/build settings, available assets and Unity executable. If no Unity project exists, report that and provide a Unity Hub setup recommendation; do not fabricate files. Identify available Unity test facilities and whether Unity is already open. Check known rubric caveats and licenses. Record findings in docs/PREFLIGHT.md in simple Arabic; distinguish verified facts from decisions. Propose a foundation plan; in Autonomous Engineering Mode, proceed unless a genuine blocker is found. No gameplay code.
