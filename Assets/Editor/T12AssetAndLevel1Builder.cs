using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Editor utility that generates procedural art, TMP font, animations, audio clips,
/// and the Level1 blockout scene for task T12.
/// </summary>
public static class T12AssetAndLevel1Builder
{
    private const int WallLayer = 8;
    private const int DefaultSampleRate = 22050;

    [MenuItem("AmongUs/Build T12 Assets & Level1")]
    public static void BuildT12()
    {
        EnsureFolders();
        GenerateSprites();
        CreateTmpFontAsset();
        CreateAnimations();
        GenerateAudioClips();
        BuildLevel1Scene();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("T12AssetAndLevel1Builder: Completed building T12 assets and Level1 scene.");
    }

    private static void EnsureFolders()
    {
        string[] folders =
        {
            "Assets/Editor",
            "Assets/Art",
            "Assets/Art/Characters",
            "Assets/Art/Objects",
            "Assets/Art/Maps",
            "Assets/Art/Maps/Level1",
            "Assets/Art/UI",
            "Assets/Animations",
            "Assets/Audio",
            "Assets/Audio/Music",
            "Assets/Audio/SoundEffects",
            "Assets/Scenes"
        };

        foreach (string folder in folders)
        {
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), folder);
            if (!Directory.Exists(fullPath))
            {
                Directory.CreateDirectory(fullPath);
            }
        }

        AssetDatabase.Refresh();
    }

    #region Sprites

    private static void GenerateSprites()
    {
        SaveSpritePng("Assets/Art/Characters/CrewmateBody.png", DrawCrewmateBody());
        SaveSpritePng("Assets/Art/Characters/CrewmateVisor.png", DrawCrewmateVisor());
        SaveSpritePng("Assets/Art/Characters/DeadBody.png", DrawDeadBody());
        SaveSpritePng("Assets/Art/Objects/EmergencyButton.png", DrawEmergencyButton());
        SaveSpritePng("Assets/Art/Objects/TaskStation.png", DrawTaskStation());
        SaveSpritePng("Assets/Art/Maps/Level1/SpaceshipFloor.png", DrawSpaceshipFloor());
        SaveSpritePng("Assets/Art/Maps/Level1/SpaceshipWall.png", DrawSpaceshipWall());
        SaveSpritePng("Assets/Art/Maps/Level1/SpaceshipCutscene.png", DrawSpaceshipCutscene());
        SaveSpritePng("Assets/Art/UI/PanelSprite.png", DrawPanelSprite(), new Vector4(8f, 8f, 8f, 8f));
        SaveSpritePng("Assets/Art/UI/CircleSprite.png", DrawCircleSprite());
    }

    private static void SaveSpritePng(string assetPath, Texture2D tex, Vector4? spriteBorder = null)
    {
        byte[] pngBytes = tex.EncodeToPNG();
        UnityEngine.Object.DestroyImmediate(tex);

        string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
        File.WriteAllBytes(fullPath, pngBytes);

        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 64f;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            if (spriteBorder.HasValue)
            {
                importer.spriteBorder = spriteBorder.Value;
            }
            importer.SaveAndReimport();
        }
    }

    private static Texture2D CreateTexture(int width, int height, Color fill)
    {
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[width * height];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = fill;
        }
        tex.SetPixels(pixels);
        return tex;
    }

    private static Color Hex(string hex, float alpha = 1f)
    {
        Color c;
        if (ColorUtility.TryParseHtmlString(hex, out c))
        {
            c.a = alpha;
            return c;
        }
        return Color.white;
    }

    private static float SdRoundedBox(Vector2 p, Vector2 halfSize, float radius)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - halfSize + new Vector2(radius, radius);
        return Mathf.Min(Mathf.Max(q.x, q.y), 0f) + Vector2.Max(q, Vector2.zero).magnitude - radius;
    }

    private static Texture2D DrawCrewmateBody()
    {
        const int size = 64;
        Texture2D tex = CreateTexture(size, size, Color.clear);
        Color outline = Hex("#1A1A1A");
        Color fill = Color.white;
        Color shade = new Color(0.86f, 0.86f, 0.86f, 1f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f - 32f, y + 0.5f - 32f);

                // Backpack on left side
                float dPack = SdRoundedBox(p - new Vector2(-14f, -2f), new Vector2(6f, 11f), 4f);
                // Main bean torso
                float dTorso = SdRoundedBox(p - new Vector2(2f, 2f), new Vector2(14f, 18f), 12f);
                // Left and right legs
                float dLegL = SdRoundedBox(p - new Vector2(-5f, -15f), new Vector2(5.5f, 8f), 4f);
                float dLegR = SdRoundedBox(p - new Vector2(9f, -15f), new Vector2(5.5f, 8f), 4f);

                float dBody = Mathf.Min(dTorso, Mathf.Min(dLegL, dLegR));
                float dAll = Mathf.Min(dBody, dPack);

                if (dAll <= 0f)
                {
                    if (dAll > -2.4f)
                    {
                        tex.SetPixel(x, y, outline);
                    }
                    else if (dPack < dBody && dBody > -1.5f)
                    {
                        tex.SetPixel(x, y, shade);
                    }
                    else
                    {
                        tex.SetPixel(x, y, p.y < -6f ? shade : fill);
                    }
                }
            }
        }

        tex.Apply();
        return tex;
    }

    private static Texture2D DrawCrewmateVisor()
    {
        const int size = 64;
        Texture2D tex = CreateTexture(size, size, Color.clear);
        Color outline = Hex("#1A1A1A");
        Color visor = Hex("#8CE8FF");
        Color highlight = Color.white;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f - 32f, y + 0.5f - 32f);
                float dVisor = SdRoundedBox(p - new Vector2(7f, 9f), new Vector2(10.5f, 6f), 5f);

                if (dVisor <= 0f)
                {
                    if (dVisor > -2.0f)
                    {
                        tex.SetPixel(x, y, outline);
                    }
                    else
                    {
                        float dHighlight = SdRoundedBox(p - new Vector2(10.5f, 11.5f), new Vector2(4.5f, 2f), 1.8f);
                        tex.SetPixel(x, y, dHighlight <= 0f ? highlight : visor);
                    }
                }
            }
        }

        tex.Apply();
        return tex;
    }

    private static Texture2D DrawDeadBody()
    {
        const int size = 64;
        Texture2D tex = CreateTexture(size, size, Color.clear);
        Color outline = Hex("#1A1A1A");
        Color fill = Color.white;
        Color cutRed = Hex("#A82020");
        Color bone = Hex("#F2EFE6");

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f - 32f, y + 0.5f - 32f);

                float dPack = SdRoundedBox(p - new Vector2(-15f, -7f), new Vector2(5.5f, 9f), 3.5f);
                float dLower = SdRoundedBox(p - new Vector2(0f, -6f), new Vector2(14f, 10f), 6f);
                float dLegL = SdRoundedBox(p - new Vector2(-6f, -17f), new Vector2(5.5f, 7f), 3.5f);
                float dLegR = SdRoundedBox(p - new Vector2(7f, -17f), new Vector2(5.5f, 7f), 3.5f);
                float dBody = Mathf.Min(Mathf.Min(dLower, dPack), Mathf.Min(dLegL, dLegR));

                // Bone sticking out the top
                float dStem = SdRoundedBox(p - new Vector2(0f, 9f), new Vector2(3f, 8f), 1.5f);
                float dKnobL = (p - new Vector2(-3f, 16f)).magnitude - 3.5f;
                float dKnobR = (p - new Vector2(3f, 16f)).magnitude - 3.5f;
                float dBone = Mathf.Min(dStem, Mathf.Min(dKnobL, dKnobR));

                float dAll = Mathf.Min(dBody, dBone);
                if (dAll <= 0f)
                {
                    if (dAll > -2.2f)
                    {
                        tex.SetPixel(x, y, outline);
                    }
                    else if (dBone < dBody && p.y > 3f)
                    {
                        tex.SetPixel(x, y, bone);
                    }
                    else if (p.y > 1.5f && p.y < 5f && Mathf.Abs(p.x) < 12f)
                    {
                        tex.SetPixel(x, y, cutRed);
                    }
                    else
                    {
                        tex.SetPixel(x, y, fill);
                    }
                }
            }
        }

        tex.Apply();
        return tex;
    }

    private static Texture2D DrawEmergencyButton()
    {
        const int size = 64;
        Texture2D tex = CreateTexture(size, size, Color.clear);
        Color outline = Hex("#1A1A1A");
        Color baseGray = Hex("#7A8494");
        Color baseDark = Hex("#4B5361");
        Color redBtn = Hex("#E02424");
        Color redHighlight = Hex("#FF7A7A");

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f - 32f, y + 0.5f - 32f);
                float dBase = SdRoundedBox(p, new Vector2(24f, 20f), 6f);
                float dRim = SdRoundedBox(p, new Vector2(19f, 15f), 4f);
                float dBtn = (p - new Vector2(0f, 1f)).magnitude - 12f;

                if (dBase <= 0f)
                {
                    if (dBase > -2f)
                    {
                        tex.SetPixel(x, y, outline);
                    }
                    else if (dBtn <= 0f)
                    {
                        if (dBtn > -1.8f)
                        {
                            tex.SetPixel(x, y, outline);
                        }
                        else if ((p - new Vector2(3f, 5f)).magnitude < 4f)
                        {
                            tex.SetPixel(x, y, redHighlight);
                        }
                        else
                        {
                            tex.SetPixel(x, y, redBtn);
                        }
                    }
                    else if (dRim <= 0f)
                    {
                        tex.SetPixel(x, y, baseDark);
                    }
                    else
                    {
                        tex.SetPixel(x, y, baseGray);
                    }
                }
            }
        }

        tex.Apply();
        return tex;
    }

    private static Texture2D DrawTaskStation()
    {
        const int size = 64;
        Texture2D tex = CreateTexture(size, size, Color.clear);
        Color outline = Hex("#1A1A1A");
        Color frame = Hex("#4A5568");
        Color yellowTrim = Hex("#F6C945");
        Color screen = Hex("#134E6F");
        Color cyanGlow = Hex("#5CE1E6");

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f - 32f, y + 0.5f - 32f);
                float dConsole = SdRoundedBox(p, new Vector2(22f, 22f), 5f);
                float dScreen = SdRoundedBox(p - new Vector2(0f, 4f), new Vector2(15f, 10f), 2f);
                float dBar = SdRoundedBox(p - new Vector2(0f, -13f), new Vector2(16f, 3.5f), 1.5f);

                if (dConsole <= 0f)
                {
                    if (dConsole > -2f)
                    {
                        tex.SetPixel(x, y, outline);
                    }
                    else if (dScreen <= 0f)
                    {
                        bool isLine = (y == 36 || y == 40) && Mathf.Abs(p.x) < 10f;
                        tex.SetPixel(x, y, isLine ? cyanGlow : screen);
                    }
                    else if (dBar <= 0f)
                    {
                        tex.SetPixel(x, y, yellowTrim);
                    }
                    else
                    {
                        tex.SetPixel(x, y, frame);
                    }
                }
            }
        }

        tex.Apply();
        return tex;
    }

    private static Texture2D DrawSpaceshipFloor()
    {
        const int size = 64;
        Color baseColor = Hex("#1B2A4A");
        Color gridColor = Hex("#263B66");
        Texture2D tex = CreateTexture(size, size, baseColor);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (x == 0 || y == 0 || x == 32 || y == 32)
                {
                    tex.SetPixel(x, y, gridColor);
                }
            }
        }

        tex.Apply();
        return tex;
    }

    private static Texture2D DrawSpaceshipWall()
    {
        const int size = 64;
        Color wallDark = Hex("#0E172B");
        Color bevel = Hex("#3B63A8");
        Texture2D tex = CreateTexture(size, size, wallDark);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (x < 4 || x >= size - 4 || y < 4 || y >= size - 4)
                {
                    tex.SetPixel(x, y, bevel);
                }
            }
        }

        tex.Apply();
        return tex;
    }

    private static Texture2D DrawSpaceshipCutscene()
    {
        const int w = 512;
        const int h = 288;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color top = Hex("#0A1633");
        Color bottom = Hex("#1E4B8F");

        for (int y = 0; y < h; y++)
        {
            float t = (float)y / (h - 1);
            Color row = Color.Lerp(bottom, top, t);
            for (int x = 0; x < w; x++)
            {
                tex.SetPixel(x, y, row);
            }
        }

        // Deterministic stars
        System.Random rng = new System.Random(1201);
        for (int i = 0; i < 120; i++)
        {
            int sx = rng.Next(4, w - 4);
            int sy = rng.Next(4, h - 4);
            int r = i % 5 == 0 ? 2 : 1;
            Color starColor = new Color(0.9f, 0.95f, 1f, rng.Next(5, 11) / 10f);
            for (int dy = -r + 1; dy < r; dy++)
            {
                for (int dx = -r + 1; dx < r; dx++)
                {
                    tex.SetPixel(sx + dx, sy + dy, starColor);
                }
            }
        }

        // Stylized spaceship silhouette
        Color hull = Hex("#2F4875");
        Color hullLight = Hex("#4B72B0");
        Color window = Hex("#8CE8FF");
        Color engineGlow = Hex("#38FEDC");
        Vector2 center = new Vector2(w * 0.5f, h * 0.5f);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Vector2 p = new Vector2(x, y) - center;
                float dHull = SdRoundedBox(p, new Vector2(110f, 34f), 26f);
                float dWingTop = SdRoundedBox(p - new Vector2(-35f, 34f), new Vector2(36f, 16f), 6f);
                float dWingBot = SdRoundedBox(p - new Vector2(-35f, -34f), new Vector2(36f, 16f), 6f);
                float dBridge = SdRoundedBox(p - new Vector2(45f, 6f), new Vector2(34f, 14f), 10f);
                float dEngine = SdRoundedBox(p - new Vector2(-118f, 0f), new Vector2(12f, 18f), 4f);

                if (dEngine <= 0f)
                {
                    tex.SetPixel(x, y, engineGlow);
                }
                else if (dBridge <= 0f)
                {
                    tex.SetPixel(x, y, window);
                }
                else if (Mathf.Min(dHull, Mathf.Min(dWingTop, dWingBot)) <= 0f)
                {
                    tex.SetPixel(x, y, p.y > 8f ? hullLight : hull);
                }
            }
        }

        tex.Apply();
        return tex;
    }

    private static Texture2D DrawPanelSprite()
    {
        const int size = 32;
        Texture2D tex = CreateTexture(size, size, Color.clear);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f - 16f, y + 0.5f - 16f);
                float d = SdRoundedBox(p, new Vector2(15f, 15f), 5f);
                if (d <= 0f)
                {
                    float alpha = Mathf.Clamp01(-d * 1.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
        }

        tex.Apply();
        return tex;
    }

    private static Texture2D DrawCircleSprite()
    {
        const int size = 64;
        Texture2D tex = CreateTexture(size, size, Color.clear);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x + 0.5f - 32f, y + 0.5f - 32f);
                float d = p.magnitude - 30f;
                if (d < 1f)
                {
                    float alpha = Mathf.Clamp01(1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
        }

        tex.Apply();
        return tex;
    }

    #endregion

    #region TMP Font

    private static void CreateTmpFontAsset()
    {
        const string liberationPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(liberationPath) != null)
        {
            return;
        }

        string packageCacheDir = Path.Combine(Directory.GetCurrentDirectory(), "Library/PackageCache");
        string[] packages = Directory.Exists(packageCacheDir)
            ? Directory.GetFiles(packageCacheDir, "TMP Essential Resources.unitypackage", SearchOption.AllDirectories)
            : Array.Empty<string>();

        if (packages.Length == 0)
        {
            Debug.LogError("T12AssetAndLevel1Builder: Could not find TMP Essential Resources.unitypackage in Library/PackageCache.");
            return;
        }

        AssetDatabase.ImportPackage(packages[0], false);
        AssetDatabase.Refresh();

        if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(liberationPath) == null)
        {
            Debug.LogError($"T12AssetAndLevel1Builder: LiberationSans SDF.asset is still missing at {liberationPath} after importing TMP Essential Resources.");
        }
    }

    #endregion

    #region Animations

    private static void CreateAnimations()
    {
        const string idlePath = "Assets/Animations/CharacterIdle.anim";
        const string walkPath = "Assets/Animations/CharacterWalk.anim";
        const string controllerPath = "Assets/Animations/CharacterAnimator.controller";

        AnimationClip idleClip = CreateIdleClip(idlePath);
        AnimationClip walkClip = CreateWalkClip(walkPath);

        if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), controllerPath)))
        {
            AssetDatabase.DeleteAsset(controllerPath);
        }

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState idleState = sm.AddState("Idle");
        idleState.motion = idleClip;
        sm.defaultState = idleState;

        AnimatorState walkState = sm.AddState("Walk");
        walkState.motion = walkClip;

        AnimatorStateTransition toWalk = idleState.AddTransition(walkState);
        toWalk.AddCondition(AnimatorConditionMode.If, 0f, "IsMoving");
        toWalk.hasExitTime = false;
        toWalk.duration = 0.05f;

        AnimatorStateTransition toIdle = walkState.AddTransition(idleState);
        toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMoving");
        toIdle.hasExitTime = false;
        toIdle.duration = 0.05f;

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
    }

    private static AnimationClip CreateIdleClip(string path)
    {
        if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), path)))
        {
            AssetDatabase.DeleteAsset(path);
        }

        AnimationClip clip = new AnimationClip();
        clip.name = "CharacterIdle";

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AnimationCurve scaleX = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(0.5f, 1.02f),
            new Keyframe(1f, 1f));
        AnimationCurve scaleY = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(0.5f, 0.98f),
            new Keyframe(1f, 1f));

        // Animate visual children ("Body" and "Visor") only; never animate root Transform.
        clip.SetCurve("Body", typeof(Transform), "localScale.x", scaleX);
        clip.SetCurve("Body", typeof(Transform), "localScale.y", scaleY);
        clip.SetCurve("Visor", typeof(Transform), "localScale.x", scaleX);
        clip.SetCurve("Visor", typeof(Transform), "localScale.y", scaleY);

        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    private static AnimationClip CreateWalkClip(string path)
    {
        if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), path)))
        {
            AssetDatabase.DeleteAsset(path);
        }

        AnimationClip clip = new AnimationClip();
        clip.name = "CharacterWalk";

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = true;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AnimationCurve posY = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(0.12f, 0.08f),
            new Keyframe(0.24f, 0f),
            new Keyframe(0.36f, 0.08f),
            new Keyframe(0.48f, 0f));

        AnimationCurve scaleX = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(0.12f, 0.94f),
            new Keyframe(0.24f, 1.05f),
            new Keyframe(0.36f, 0.94f),
            new Keyframe(0.48f, 1f));

        AnimationCurve scaleY = new AnimationCurve(
            new Keyframe(0f, 1f),
            new Keyframe(0.12f, 1.06f),
            new Keyframe(0.24f, 0.95f),
            new Keyframe(0.36f, 1.06f),
            new Keyframe(0.48f, 1f));

        // Animate visual children ("Body" and "Visor") only; never animate root Transform
        // so Rigidbody2D position, Collider2D, and NameCanvas are unaffected.
        clip.SetCurve("Body", typeof(Transform), "localPosition.y", posY);
        clip.SetCurve("Body", typeof(Transform), "localScale.x", scaleX);
        clip.SetCurve("Body", typeof(Transform), "localScale.y", scaleY);
        clip.SetCurve("Visor", typeof(Transform), "localPosition.y", posY);
        clip.SetCurve("Visor", typeof(Transform), "localScale.x", scaleX);
        clip.SetCurve("Visor", typeof(Transform), "localScale.y", scaleY);

        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    #endregion

    #region Audio

    private static void GenerateAudioClips()
    {
        // Music tracks (3.5s - 4.0s loopable)
        WriteWavFile("Assets/Audio/Music/MenuMusic.wav", GenerateSynthTrack(4.0f, new[] { 220f, 277.18f, 329.63f, 440f }, 0.25f));
        WriteWavFile("Assets/Audio/Music/GameplayAmbient.wav", GenerateSynthTrack(4.0f, new[] { 146.83f, 220f, 261.63f, 329.63f }, 0.18f));
        WriteWavFile("Assets/Audio/Music/MeetingTension.wav", GenerateTensionTrack(3.2f));
        WriteWavFile("Assets/Audio/Music/VictoryMusic.wav", GenerateSynthTrack(3.5f, new[] { 261.63f, 329.63f, 392f, 523.25f }, 0.3f));
        WriteWavFile("Assets/Audio/Music/DefeatMusic.wav", GenerateSynthTrack(3.5f, new[] { 220f, 207.65f, 196f, 164.81f }, 0.28f));

        // SFX (0.15s - 0.6s)
        WriteWavFile("Assets/Audio/SoundEffects/ButtonClick.wav", GenerateToneSweep(0.15f, 700f, 950f, 0.4f));
        WriteWavFile("Assets/Audio/SoundEffects/Footstep.wav", GenerateFootstep(0.15f));
        WriteWavFile("Assets/Audio/SoundEffects/RoleReveal.wav", GenerateToneSweep(0.55f, 240f, 520f, 0.45f));
        WriteWavFile("Assets/Audio/SoundEffects/Kill.wav", GenerateNoiseBurstSweep(0.4f, 420f, 90f, 0.6f));
        WriteWavFile("Assets/Audio/SoundEffects/Report.wav", GenerateAlarmPulse(0.55f, 520f, 780f));
        WriteWavFile("Assets/Audio/SoundEffects/EmergencyAlarm.wav", GenerateAlarmPulse(0.6f, 640f, 920f));
        WriteWavFile("Assets/Audio/SoundEffects/Vote.wav", GenerateToneSweep(0.2f, 440f, 660f, 0.4f));
        WriteWavFile("Assets/Audio/SoundEffects/Eject.wav", GenerateNoiseBurstSweep(0.55f, 600f, 140f, 0.5f));
        WriteWavFile("Assets/Audio/SoundEffects/TaskComplete.wav", GenerateChime(0.45f, 523.25f, 783.99f));
        WriteWavFile("Assets/Audio/SoundEffects/Revive.wav", GenerateChime(0.5f, 440f, 880f));
        WriteWavFile("Assets/Audio/SoundEffects/LevelUnlock.wav", GenerateChime(0.6f, 523.25f, 1046.5f));
        WriteWavFile("Assets/Audio/SoundEffects/Transition.wav", GenerateToneSweep(0.35f, 300f, 480f, 0.3f));

        AssetDatabase.Refresh();
    }

    private static float[] GenerateSynthTrack(float duration, float[] notes, float volume)
    {
        int count = Mathf.RoundToInt(duration * DefaultSampleRate);
        float[] samples = new float[count];
        float stepDuration = duration / notes.Length;

        for (int i = 0; i < count; i++)
        {
            float t = (float)i / DefaultSampleRate;
            int noteIndex = Mathf.Min((int)(t / stepDuration), notes.Length - 1);
            float localT = t - noteIndex * stepDuration;
            float env = Mathf.Sin(Mathf.Clamp01(localT / stepDuration) * Mathf.PI);

            float freq = notes[noteIndex];
            float pad = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.6f
                      + Mathf.Sin(2f * Mathf.PI * (freq * 0.5f) * t) * 0.4f;

            // Smooth loop edge fade
            float edge = Mathf.Clamp01(Mathf.Min(t, duration - t) / 0.05f);
            samples[i] = pad * env * edge * volume;
        }

        return samples;
    }

    private static float[] GenerateTensionTrack(float duration)
    {
        int count = Mathf.RoundToInt(duration * DefaultSampleRate);
        float[] samples = new float[count];

        for (int i = 0; i < count; i++)
        {
            float t = (float)i / DefaultSampleRate;
            float pulse = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 2.5f * t);
            float tone = Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.6f
                       + Mathf.Sin(2f * Mathf.PI * 116.54f * t) * 0.4f;
            float edge = Mathf.Clamp01(Mathf.Min(t, duration - t) / 0.05f);
            samples[i] = tone * pulse * edge * 0.25f;
        }

        return samples;
    }

    private static float[] GenerateToneSweep(float duration, float startFreq, float endFreq, float volume)
    {
        int count = Mathf.RoundToInt(duration * DefaultSampleRate);
        float[] samples = new float[count];
        float phase = 0f;

        for (int i = 0; i < count; i++)
        {
            float progress = (float)i / count;
            float freq = Mathf.Lerp(startFreq, endFreq, progress);
            phase += 2f * Mathf.PI * freq / DefaultSampleRate;
            float env = 1f - progress;
            samples[i] = Mathf.Sin(phase) * env * volume;
        }

        return samples;
    }

    private static float[] GenerateFootstep(float duration)
    {
        int count = Mathf.RoundToInt(duration * DefaultSampleRate);
        float[] samples = new float[count];
        System.Random rng = new System.Random(42);

        for (int i = 0; i < count; i++)
        {
            float progress = (float)i / count;
            float env = Mathf.Exp(-progress * 18f);
            float thud = Mathf.Sin(2f * Mathf.PI * 110f * ((float)i / DefaultSampleRate));
            float grit = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.35f;
            samples[i] = (thud * 0.7f + grit) * env * 0.45f;
        }

        return samples;
    }

    private static float[] GenerateNoiseBurstSweep(float duration, float startFreq, float endFreq, float volume)
    {
        int count = Mathf.RoundToInt(duration * DefaultSampleRate);
        float[] samples = new float[count];
        System.Random rng = new System.Random(99);
        float phase = 0f;

        for (int i = 0; i < count; i++)
        {
            float progress = (float)i / count;
            float freq = Mathf.Lerp(startFreq, endFreq, progress);
            phase += 2f * Mathf.PI * freq / DefaultSampleRate;
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.45f;
            float env = Mathf.Exp(-progress * 4.5f);
            samples[i] = (Mathf.Sin(phase) * 0.65f + noise) * env * volume;
        }

        return samples;
    }

    private static float[] GenerateAlarmPulse(float duration, float lowFreq, float highFreq)
    {
        int count = Mathf.RoundToInt(duration * DefaultSampleRate);
        float[] samples = new float[count];

        for (int i = 0; i < count; i++)
        {
            float t = (float)i / DefaultSampleRate;
            float freq = ((int)(t * 8f) % 2 == 0) ? highFreq : lowFreq;
            float env = 1f - ((float)i / count) * 0.3f;
            samples[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.4f;
        }

        return samples;
    }

    private static float[] GenerateChime(float duration, float f1, float f2)
    {
        int count = Mathf.RoundToInt(duration * DefaultSampleRate);
        float[] samples = new float[count];
        int half = count / 2;

        for (int i = 0; i < count; i++)
        {
            float t = (float)i / DefaultSampleRate;
            float freq = i < half ? f1 : f2;
            float localProgress = i < half ? (float)i / half : (float)(i - half) / (count - half);
            float env = Mathf.Exp(-localProgress * 4f);
            samples[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * env * 0.45f;
        }

        return samples;
    }

    private static void WriteWavFile(string assetPath, float[] samples, int sampleRate = DefaultSampleRate)
    {
        string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
        using (FileStream fs = new FileStream(fullPath, FileMode.Create, FileAccess.Write))
        using (BinaryWriter writer = new BinaryWriter(fs))
        {
            int dataSize = samples.Length * 2;
            int fileSize = 36 + dataSize;

            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(fileSize);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));

            writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16); // PCM chunk size
            writer.Write((short)1); // AudioFormat = PCM
            writer.Write((short)1); // NumChannels = 1 (Mono)
            writer.Write(sampleRate);
            writer.Write(sampleRate * 2); // ByteRate
            writer.Write((short)2); // BlockAlign
            writer.Write((short)16); // BitsPerSample

            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(dataSize);

            for (int i = 0; i < samples.Length; i++)
            {
                short pcm = (short)(Mathf.Clamp(samples[i], -1f, 1f) * short.MaxValue);
                writer.Write(pcm);
            }
        }
    }

    #endregion

    #region Level1 Scene

    private static void BuildLevel1Scene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Sprite floorSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Maps/Level1/SpaceshipFloor.png");
        Sprite wallSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Maps/Level1/SpaceshipWall.png");
        Sprite buttonSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Objects/EmergencyButton.png");
        Sprite taskSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Objects/TaskStation.png");
        Sprite cutsceneSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Maps/Level1/SpaceshipCutscene.png");

        // Main Camera
        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        Camera cam = camObj.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.backgroundColor = Hex("#0A1633");
        camObj.AddComponent<AudioListener>();
        camObj.transform.position = new Vector3(0f, 0f, -10f);

        // Map Root
        GameObject mapRoot = new GameObject("Map");

        // Floors
        GameObject floorsRoot = CreateChild(mapRoot, "Floors");
        CreateFloorBlock(floorsRoot, "CentralHall", floorSprite, new Vector2(0f, 0f), new Vector2(10f, 20f));
        CreateFloorBlock(floorsRoot, "MedBay", floorSprite, new Vector2(-10f, 8f), new Vector2(6f, 6f));
        CreateFloorBlock(floorsRoot, "Electrical", floorSprite, new Vector2(-10f, -8f), new Vector2(6f, 6f));
        CreateFloorBlock(floorsRoot, "Admin", floorSprite, new Vector2(10f, 8f), new Vector2(6f, 6f));
        CreateFloorBlock(floorsRoot, "Storage", floorSprite, new Vector2(10f, -8f), new Vector2(6f, 6f));

        // Open corridors (3.0 units wide so characters never get stuck)
        CreateFloorBlock(floorsRoot, "Corridor_MedBay", floorSprite, new Vector2(-6f, 8f), new Vector2(2f, 3f));
        CreateFloorBlock(floorsRoot, "Corridor_Electrical", floorSprite, new Vector2(-6f, -8f), new Vector2(2f, 3f));
        CreateFloorBlock(floorsRoot, "Corridor_Admin", floorSprite, new Vector2(6f, 8f), new Vector2(2f, 3f));
        CreateFloorBlock(floorsRoot, "Corridor_Storage", floorSprite, new Vector2(6f, -8f), new Vector2(2f, 3f));

        // Walls (Layer 8)
        GameObject wallsRoot = CreateChild(mapRoot, "Walls");
        wallsRoot.layer = WallLayer;

        // Central Hall perimeter walls
        CreateWallBlock(wallsRoot, "Hall_Top", wallSprite, new Vector2(0f, 10.5f), new Vector2(12f, 1f));
        CreateWallBlock(wallsRoot, "Hall_Bottom", wallSprite, new Vector2(0f, -10.5f), new Vector2(12f, 1f));
        CreateWallBlock(wallsRoot, "Hall_Left_Mid", wallSprite, new Vector2(-5.5f, 0f), new Vector2(1f, 13f));
        CreateWallBlock(wallsRoot, "Hall_Right_Mid", wallSprite, new Vector2(5.5f, 0f), new Vector2(1f, 13f));

        // Corridor walls
        CreateWallBlock(wallsRoot, "Corridor_MedBay_Top", wallSprite, new Vector2(-6f, 10f), new Vector2(2f, 1f));
        CreateWallBlock(wallsRoot, "Corridor_MedBay_Bottom", wallSprite, new Vector2(-6f, 6f), new Vector2(2f, 1f));
        CreateWallBlock(wallsRoot, "Corridor_Electrical_Top", wallSprite, new Vector2(-6f, -6f), new Vector2(2f, 1f));
        CreateWallBlock(wallsRoot, "Corridor_Electrical_Bottom", wallSprite, new Vector2(-6f, -10f), new Vector2(2f, 1f));
        CreateWallBlock(wallsRoot, "Corridor_Admin_Top", wallSprite, new Vector2(6f, 10f), new Vector2(2f, 1f));
        CreateWallBlock(wallsRoot, "Corridor_Admin_Bottom", wallSprite, new Vector2(6f, 6f), new Vector2(2f, 1f));
        CreateWallBlock(wallsRoot, "Corridor_Storage_Top", wallSprite, new Vector2(6f, -6f), new Vector2(2f, 1f));
        CreateWallBlock(wallsRoot, "Corridor_Storage_Bottom", wallSprite, new Vector2(6f, -10f), new Vector2(2f, 1f));

        // MedBay walls (top-left, center -10, 8)
        CreateWallBlock(wallsRoot, "MedBay_Left", wallSprite, new Vector2(-13.5f, 8f), new Vector2(1f, 8f));
        CreateWallBlock(wallsRoot, "MedBay_Top", wallSprite, new Vector2(-10f, 11.5f), new Vector2(6f, 1f));
        CreateWallBlock(wallsRoot, "MedBay_Bottom", wallSprite, new Vector2(-10f, 4.5f), new Vector2(6f, 1f));
        CreateWallBlock(wallsRoot, "MedBay_Right_Top", wallSprite, new Vector2(-6.5f, 10.75f), new Vector2(1f, 2.5f));
        CreateWallBlock(wallsRoot, "MedBay_Right_Bottom", wallSprite, new Vector2(-6.5f, 5.25f), new Vector2(1f, 2.5f));

        // Electrical walls (bottom-left, center -10, -8)
        CreateWallBlock(wallsRoot, "Electrical_Left", wallSprite, new Vector2(-13.5f, -8f), new Vector2(1f, 8f));
        CreateWallBlock(wallsRoot, "Electrical_Top", wallSprite, new Vector2(-10f, -4.5f), new Vector2(6f, 1f));
        CreateWallBlock(wallsRoot, "Electrical_Bottom", wallSprite, new Vector2(-10f, -11.5f), new Vector2(6f, 1f));
        CreateWallBlock(wallsRoot, "Electrical_Right_Top", wallSprite, new Vector2(-6.5f, -5.25f), new Vector2(1f, 2.5f));
        CreateWallBlock(wallsRoot, "Electrical_Right_Bottom", wallSprite, new Vector2(-6.5f, -10.75f), new Vector2(1f, 2.5f));

        // Admin walls (top-right, center 10, 8)
        CreateWallBlock(wallsRoot, "Admin_Right", wallSprite, new Vector2(13.5f, 8f), new Vector2(1f, 8f));
        CreateWallBlock(wallsRoot, "Admin_Top", wallSprite, new Vector2(10f, 11.5f), new Vector2(6f, 1f));
        CreateWallBlock(wallsRoot, "Admin_Bottom", wallSprite, new Vector2(10f, 4.5f), new Vector2(6f, 1f));
        CreateWallBlock(wallsRoot, "Admin_Left_Top", wallSprite, new Vector2(6.5f, 10.75f), new Vector2(1f, 2.5f));
        CreateWallBlock(wallsRoot, "Admin_Left_Bottom", wallSprite, new Vector2(6.5f, 5.25f), new Vector2(1f, 2.5f));

        // Storage walls (bottom-right, center 10, -8)
        CreateWallBlock(wallsRoot, "Storage_Right", wallSprite, new Vector2(13.5f, -8f), new Vector2(1f, 8f));
        CreateWallBlock(wallsRoot, "Storage_Top", wallSprite, new Vector2(10f, -4.5f), new Vector2(6f, 1f));
        CreateWallBlock(wallsRoot, "Storage_Bottom", wallSprite, new Vector2(10f, -11.5f), new Vector2(6f, 1f));
        CreateWallBlock(wallsRoot, "Storage_Left_Top", wallSprite, new Vector2(6.5f, -5.25f), new Vector2(1f, 2.5f));
        CreateWallBlock(wallsRoot, "Storage_Left_Bottom", wallSprite, new Vector2(6.5f, -10.75f), new Vector2(1f, 2.5f));

        // CentralHallPoint
        GameObject centralHallPoint = CreateChild(mapRoot, "CentralHallPoint");
        centralHallPoint.transform.position = Vector3.zero;

        // SpawnPoints (10 in a circle of radius 2.2 around (0, 0))
        GameObject spawnRoot = CreateChild(mapRoot, "SpawnPoints");
        Transform[] spawnPoints = new Transform[10];
        for (int i = 0; i < 10; i++)
        {
            float angle = i * (Mathf.PI * 2f / 10f);
            Vector3 pos = new Vector3(Mathf.Cos(angle) * 2.2f, Mathf.Sin(angle) * 2.2f, 0f);
            GameObject sp = CreateChild(spawnRoot, $"SpawnPoint_{i + 1}");
            sp.transform.position = pos;
            spawnPoints[i] = sp.transform;
        }

        // EmergencyButton
        GameObject buttonObj = CreateChild(mapRoot, "EmergencyButton");
        buttonObj.transform.position = new Vector3(0f, 0.8f, 0f);
        SpriteRenderer buttonSr = buttonObj.AddComponent<SpriteRenderer>();
        buttonSr.sprite = buttonSprite;
        buttonSr.sortingOrder = 1;
        buttonObj.AddComponent<EmergencyButton>();

        // 4 TaskLocations
        GameObject tasksRoot = CreateChild(mapRoot, "TaskLocations");
        CreateTaskLocation(tasksRoot, "Task_Download_MedBay", TaskType.Download, new Vector3(-10f, 8.8f, 0f), taskSprite);
        CreateTaskLocation(tasksRoot, "Task_Wiring_Electrical", TaskType.Wiring, new Vector3(-10f, -7.2f, 0f), taskSprite);
        CreateTaskLocation(tasksRoot, "Task_SwipeCard_Admin", TaskType.SwipeCard, new Vector3(10f, 8.8f, 0f), taskSprite);
        CreateTaskLocation(tasksRoot, "Task_Towels_Storage", TaskType.Towels, new Vector3(10f, -7.2f, 0f), taskSprite);

        // Waypoints
        GameObject waypointsRoot = CreateChild(mapRoot, "Waypoints");
        CreateWaypoint(waypointsRoot, "HallCenter", "Central Hall", true, Vector3.zero, null);

        Waypoint medBayDoor = CreateWaypoint(waypointsRoot, "MedBayDoorWaypoint", "Central Hall", false, new Vector3(-4f, 8f, 0f), null);
        Waypoint electricalDoor = CreateWaypoint(waypointsRoot, "ElectricalDoorWaypoint", "Central Hall", false, new Vector3(-4f, -8f, 0f), null);
        Waypoint adminDoor = CreateWaypoint(waypointsRoot, "AdminDoorWaypoint", "Central Hall", false, new Vector3(4f, 8f, 0f), null);
        Waypoint storageDoor = CreateWaypoint(waypointsRoot, "StorageDoorWaypoint", "Central Hall", false, new Vector3(4f, -8f, 0f), null);

        CreateRoomWaypoint(waypointsRoot, "MedBayWaypoint", "MedBay", new Vector3(-10f, 8f, 0f), medBayDoor);
        CreateRoomWaypoint(waypointsRoot, "ElectricalWaypoint", "Electrical", new Vector3(-10f, -8f, 0f), electricalDoor);
        CreateRoomWaypoint(waypointsRoot, "AdminWaypoint", "Admin", new Vector3(10f, 8f, 0f), adminDoor);
        CreateRoomWaypoint(waypointsRoot, "StorageWaypoint", "Storage", new Vector3(10f, -8f, 0f), storageDoor);

        // LevelSettings
        GameObject settingsObj = new GameObject("LevelSettings");
        LevelSettings levelSettings = settingsObj.AddComponent<LevelSettings>();
        SerializedObject so = new SerializedObject(levelSettings);
        so.FindProperty("levelNumber").intValue = 1;
        so.FindProperty("levelName").stringValue = "The Spaceship";
        so.FindProperty("themeColor").colorValue = new Color(0.118f, 0.533f, 0.898f, 1f);
        so.FindProperty("cutsceneSprite").objectReferenceValue = cutsceneSprite;
        so.FindProperty("botMoveSpeed").floatValue = 3f;
        so.FindProperty("killCooldown").floatValue = 30f;
        so.FindProperty("tasksPerCrewmate").intValue = 2;
        so.FindProperty("roomCount").intValue = 4;
        so.FindProperty("centralHallPoint").objectReferenceValue = centralHallPoint.transform;

        SerializedProperty spProp = so.FindProperty("spawnPoints");
        spProp.arraySize = spawnPoints.Length;
        for (int i = 0; i < spawnPoints.Length; i++)
        {
            spProp.GetArrayElementAtIndex(i).objectReferenceValue = spawnPoints[i];
        }
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, "Assets/Scenes/Level1.unity");
    }

    private static GameObject CreateChild(GameObject parent, string name)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        return go;
    }

    private static void CreateFloorBlock(GameObject parent, string name, Sprite sprite, Vector2 center, Vector2 size)
    {
        GameObject go = CreateChild(parent, name);
        go.transform.position = new Vector3(center.x, center.y, 0f);
        go.transform.localScale = new Vector3(size.x, size.y, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = -10;
    }

    private static void CreateWallBlock(GameObject parent, string name, Sprite sprite, Vector2 center, Vector2 size)
    {
        GameObject go = CreateChild(parent, name);
        go.layer = WallLayer;
        go.transform.position = new Vector3(center.x, center.y, 0f);
        go.transform.localScale = new Vector3(size.x, size.y, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 0;

        go.AddComponent<BoxCollider2D>();
    }

    private static void CreateTaskLocation(GameObject parent, string name, TaskType taskType, Vector3 pos, Sprite sprite)
    {
        GameObject go = CreateChild(parent, name);
        go.transform.position = pos;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 1;

        TaskLocation tl = go.AddComponent<TaskLocation>();
        SerializedObject so = new SerializedObject(tl);
        so.FindProperty("taskType").enumValueIndex = (int)taskType;
        so.FindProperty("interactionPoint").objectReferenceValue = go.transform;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Waypoint CreateWaypoint(
        GameObject parent,
        string name,
        string roomName,
        bool isHallPoint,
        Vector3 pos,
        Waypoint[] orderedPath)
    {
        GameObject go = CreateChild(parent, name);
        go.transform.position = pos;

        Waypoint wp = go.AddComponent<Waypoint>();
        SerializedObject so = new SerializedObject(wp);
        so.FindProperty("roomName").stringValue = roomName;
        so.FindProperty("isHallPoint").boolValue = isHallPoint;
        if (orderedPath != null)
        {
            SerializedProperty pathProp = so.FindProperty("orderedPathFromHall");
            pathProp.arraySize = orderedPath.Length;
            for (int i = 0; i < orderedPath.Length; i++)
            {
                pathProp.GetArrayElementAtIndex(i).objectReferenceValue = orderedPath[i];
            }
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        return wp;
    }

    private static void CreateRoomWaypoint(GameObject parent, string name, string roomName, Vector3 pos, Waypoint hallDoor)
    {
        GameObject go = CreateChild(parent, name);
        go.transform.position = pos;

        Waypoint wp = go.AddComponent<Waypoint>();
        SerializedObject so = new SerializedObject(wp);
        so.FindProperty("roomName").stringValue = roomName;
        so.FindProperty("isHallPoint").boolValue = false;

        SerializedProperty pathProp = so.FindProperty("orderedPathFromHall");
        pathProp.arraySize = 2;
        pathProp.GetArrayElementAtIndex(0).objectReferenceValue = hallDoor;
        pathProp.GetArrayElementAtIndex(1).objectReferenceValue = wp;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    #endregion
}
