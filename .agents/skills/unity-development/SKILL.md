---
name: unity-development
description: Implements Unity components, scenes, prefabs and game mechanics using project conventions.
---

# unity-development

Follow the installed Unity version and existing input/renderer. Use serialized references, Rigidbody2D movement in FixedUpdate, normalized diagonal input, appropriate collision layers, and explicit state guards. Use one shared prefab or script where possible. Use the Unity Editor or supported editor automation for serialized assets; preserve GUIDs and references. Do not blindly generate YAML or add packages. Record each Inspector link and asset dependency. Validate compile and actual Play Mode when available; otherwise report exact missing verification.
