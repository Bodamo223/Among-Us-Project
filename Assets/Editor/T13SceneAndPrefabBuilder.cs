using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Editor utility that creates shared T13 prefabs, builds MainMenu.unity,
/// integrates GameSystems/GameplayCanvas/AudioManager/CameraFollow into Level1.unity,
/// and updates EditorBuildSettings.
/// </summary>
public static class T13SceneAndPrefabBuilder
{
    private const int WallLayer = 8;
    private const int CharacterLayer = 9;
    private const int WallsLayerMask = 1 << WallLayer;

    private const string PrefabsCharactersDir = "Assets/Prefabs/Characters";
    private const string PrefabsGameplayDir = "Assets/Prefabs/Gameplay";
    private const string PrefabsUiDir = "Assets/Prefabs/UI";
    private const string ScenesDir = "Assets/Scenes";

    private const string HumanPrefabPath = "Assets/Prefabs/Characters/HumanPlayer.prefab";
    private const string BotPrefabPath = "Assets/Prefabs/Characters/BotPlayer.prefab";
    private const string DeadBodyPrefabPath = "Assets/Prefabs/Gameplay/DeadBody.prefab";
    private const string VotingCardPrefabPath = "Assets/Prefabs/UI/VotingCard.prefab";
    private const string GameSystemsPrefabPath = "Assets/Prefabs/Gameplay/GameSystems.prefab";
    private const string GameplayCanvasPrefabPath = "Assets/Prefabs/UI/GameplayCanvas.prefab";

    private const string MainMenuScenePath = "Assets/Scenes/MainMenu.unity";
    private const string Level1ScenePath = "Assets/Scenes/Level1.unity";

    private sealed class LoadedAssets
    {
        public Sprite crewmateBody;
        public Sprite crewmateVisor;
        public Sprite deadBody;
        public Sprite emergencyButton;
        public Sprite taskStation;
        public Sprite panelSprite;
        public Sprite circleSprite;
        public AnimatorController characterAnimator;
        public TMP_FontAsset tmpFont;

        public AudioClip menuMusic;
        public AudioClip gameplayMusic;
        public AudioClip meetingMusic;
        public AudioClip victoryMusic;
        public AudioClip defeatMusic;

        public AudioClip buttonClickSFX;
        public AudioClip footstepSFX;
        public AudioClip roleRevealSFX;
        public AudioClip killSFX;
        public AudioClip reviveSFX;
        public AudioClip reportSFX;
        public AudioClip meetingAlarmSFX;
        public AudioClip voteSFX;
        public AudioClip ejectionSFX;
        public AudioClip taskCompleteSFX;
        public AudioClip levelUnlockSFX;
        public AudioClip cutsceneTransitionSFX;
    }

    private sealed class SettingsUiRefs
    {
        public GameObject panel;
        public SettingsUI settingsUI;
        public Button backButton;
    }

    private static readonly (string name, string hex)[] ApprovedColorSpecs =
    {
        ("Red", "#C51111"),
        ("Blue", "#132ED1"),
        ("Green", "#117F2D"),
        ("Pink", "#ED54BA"),
        ("Orange", "#EF7D0D"),
        ("Yellow", "#F5F557"),
        ("Black", "#3F474E"),
        ("White", "#D6E0F0"),
        ("Purple", "#6B2FBC"),
        ("Brown", "#71491E"),
        ("Cyan", "#38FEDC"),
        ("Lime", "#50EF39")
    };

    [MenuItem("AmongUs/Build T13 Prefabs & Scenes")]
    public static void BuildT13()
    {
        EnsureFolders();
        LoadedAssets assets = LoadAllAssets();

        GameObject humanPrefab = CreateCharacterPrefab(HumanPrefabPath, "HumanPlayer", true, assets);
        GameObject botPrefab = CreateCharacterPrefab(BotPrefabPath, "BotPlayer", false, assets);
        GameObject deadBodyPrefab = CreateDeadBodyPrefab(assets);
        GameObject votingCardPrefab = CreateVotingCardPrefab(assets);
        CreateGameSystemsPrefab(humanPrefab, botPrefab, deadBodyPrefab);
        CreateGameplayCanvasPrefab(assets, votingCardPrefab);

        BuildMainMenuScene(assets);
        IntegrateLevel1Scene(assets);
        UpdateBuildSettings();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("T13SceneAndPrefabBuilder: Completed building T13 prefabs, MainMenu, Level1 integration, and BuildSettings.");
    }

    private static void EnsureFolders()
    {
        string[] folders =
        {
            PrefabsCharactersDir,
            PrefabsGameplayDir,
            PrefabsUiDir,
            ScenesDir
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

    private static LoadedAssets LoadAllAssets()
    {
        LoadedAssets assets = new LoadedAssets
        {
            crewmateBody = LoadRequired<Sprite>("Assets/Art/Characters/CrewmateBody.png"),
            crewmateVisor = LoadRequired<Sprite>("Assets/Art/Characters/CrewmateVisor.png"),
            deadBody = LoadRequired<Sprite>("Assets/Art/Characters/DeadBody.png"),
            emergencyButton = LoadRequired<Sprite>("Assets/Art/Objects/EmergencyButton.png"),
            taskStation = LoadRequired<Sprite>("Assets/Art/Objects/TaskStation.png"),
            panelSprite = LoadRequired<Sprite>("Assets/Art/UI/PanelSprite.png"),
            circleSprite = LoadRequired<Sprite>("Assets/Art/UI/CircleSprite.png"),
            characterAnimator = LoadRequired<AnimatorController>("Assets/Animations/CharacterAnimator.controller"),
            tmpFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset"),

            menuMusic = LoadRequired<AudioClip>("Assets/Audio/Music/MenuMusic.wav"),
            gameplayMusic = LoadRequired<AudioClip>("Assets/Audio/Music/GameplayAmbient.wav"),
            meetingMusic = LoadRequired<AudioClip>("Assets/Audio/Music/MeetingTension.wav"),
            victoryMusic = LoadRequired<AudioClip>("Assets/Audio/Music/VictoryMusic.wav"),
            defeatMusic = LoadRequired<AudioClip>("Assets/Audio/Music/DefeatMusic.wav"),

            buttonClickSFX = LoadRequired<AudioClip>("Assets/Audio/SoundEffects/ButtonClick.wav"),
            footstepSFX = LoadRequired<AudioClip>("Assets/Audio/SoundEffects/Footstep.wav"),
            roleRevealSFX = LoadRequired<AudioClip>("Assets/Audio/SoundEffects/RoleReveal.wav"),
            killSFX = LoadRequired<AudioClip>("Assets/Audio/SoundEffects/Kill.wav"),
            reviveSFX = LoadRequired<AudioClip>("Assets/Audio/SoundEffects/Revive.wav"),
            reportSFX = LoadRequired<AudioClip>("Assets/Audio/SoundEffects/Report.wav"),
            meetingAlarmSFX = LoadRequired<AudioClip>("Assets/Audio/SoundEffects/EmergencyAlarm.wav"),
            voteSFX = LoadRequired<AudioClip>("Assets/Audio/SoundEffects/Vote.wav"),
            ejectionSFX = LoadRequired<AudioClip>("Assets/Audio/SoundEffects/Eject.wav"),
            taskCompleteSFX = LoadRequired<AudioClip>("Assets/Audio/SoundEffects/TaskComplete.wav"),
            levelUnlockSFX = LoadRequired<AudioClip>("Assets/Audio/SoundEffects/LevelUnlock.wav"),
            cutsceneTransitionSFX = LoadRequired<AudioClip>("Assets/Audio/SoundEffects/Transition.wav")
        };

        return assets;
    }

    private static T LoadRequired<T>(string path) where T : Object
    {
        T asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null)
        {
            Debug.LogWarning($"T13SceneAndPrefabBuilder: Missing asset at '{path}'.");
        }
        return asset;
    }

    #region Prefabs

    private static GameObject CreateCharacterPrefab(string prefabPath, string rootName, bool isHuman, LoadedAssets assets)
    {
        GameObject root = new GameObject(rootName);
        root.layer = CharacterLayer;

        Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        CircleCollider2D collider = root.AddComponent<CircleCollider2D>();
        collider.radius = 0.35f;

        Animator animator = root.AddComponent<Animator>();
        animator.runtimeAnimatorController = assets.characterAnimator;

        // Body
        GameObject bodyObj = new GameObject("Body");
        bodyObj.layer = CharacterLayer;
        bodyObj.transform.SetParent(root.transform, false);
        SpriteRenderer bodySr = bodyObj.AddComponent<SpriteRenderer>();
        bodySr.sprite = assets.crewmateBody;
        bodySr.sortingOrder = 3;

        // Visor
        GameObject visorObj = new GameObject("Visor");
        visorObj.layer = CharacterLayer;
        visorObj.transform.SetParent(root.transform, false);
        SpriteRenderer visorSr = visorObj.AddComponent<SpriteRenderer>();
        visorSr.sprite = assets.crewmateVisor;
        visorSr.sortingOrder = 4;

        // World-Space NameLabel Canvas
        GameObject nameCanvasObj = new GameObject("NameCanvas");
        nameCanvasObj.layer = CharacterLayer;
        nameCanvasObj.transform.SetParent(root.transform, false);
        nameCanvasObj.transform.localPosition = new Vector3(0f, 0.72f, 0f);
        Canvas worldCanvas = nameCanvasObj.AddComponent<Canvas>();
        worldCanvas.renderMode = RenderMode.WorldSpace;
        worldCanvas.sortingOrder = 10;
        RectTransform canvasRect = nameCanvasObj.GetComponent<RectTransform>();
        canvasRect.sizeDelta = new Vector2(320f, 60f);
        canvasRect.localScale = new Vector3(0.01f, 0.01f, 1f);

        GameObject labelObj = new GameObject("NameLabel");
        labelObj.layer = CharacterLayer;
        labelObj.transform.SetParent(nameCanvasObj.transform, false);
        TextMeshProUGUI nameLabel = labelObj.AddComponent<TextMeshProUGUI>();
        if (assets.tmpFont != null)
        {
            nameLabel.font = assets.tmpFont;
        }
        nameLabel.text = "Player";
        nameLabel.fontSize = 28f;
        nameLabel.enableWordWrapping = false;
        nameLabel.overflowMode = TextOverflowModes.Overflow;
        nameLabel.alignment = TextAlignmentOptions.Center;
        nameLabel.color = Color.white;
        RectTransform labelRect = nameLabel.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        Character character = root.AddComponent<Character>();
        SerializedObject charSo = new SerializedObject(character);
        charSo.FindProperty("bodyRenderer").objectReferenceValue = bodySr;
        charSo.FindProperty("visorRenderer").objectReferenceValue = visorSr;
        charSo.FindProperty("bodyCollider").objectReferenceValue = collider;
        charSo.FindProperty("characterAnimator").objectReferenceValue = animator;
        charSo.FindProperty("nameLabel").objectReferenceValue = nameLabel;
        charSo.ApplyModifiedPropertiesWithoutUndo();

        if (isHuman)
        {
            PlayerController pc = root.AddComponent<PlayerController>();
            SerializedObject pcSo = new SerializedObject(pc);
            pcSo.FindProperty("character").objectReferenceValue = character;
            pcSo.FindProperty("rb").objectReferenceValue = rb;
            pcSo.FindProperty("animator").objectReferenceValue = animator;
            pcSo.FindProperty("bodyRenderer").objectReferenceValue = bodySr;
            pcSo.ApplyModifiedPropertiesWithoutUndo();
        }
        else
        {
            BotMovement botMove = root.AddComponent<BotMovement>();
            SerializedObject bmSo = new SerializedObject(botMove);
            bmSo.FindProperty("character").objectReferenceValue = character;
            bmSo.FindProperty("rb").objectReferenceValue = rb;
            bmSo.FindProperty("animator").objectReferenceValue = animator;
            bmSo.FindProperty("bodyRenderer").objectReferenceValue = bodySr;
            bmSo.ApplyModifiedPropertiesWithoutUndo();

            BotController botCtrl = root.AddComponent<BotController>();
            SerializedObject bcSo = new SerializedObject(botCtrl);
            bcSo.FindProperty("character").objectReferenceValue = character;
            bcSo.FindProperty("botMovement").objectReferenceValue = botMove;
            bcSo.ApplyModifiedPropertiesWithoutUndo();
        }

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateDeadBodyPrefab(LoadedAssets assets)
    {
        GameObject root = new GameObject("DeadBody");
        SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
        sr.sprite = assets.deadBody;
        sr.sortingOrder = 2;

        DeadBody deadBody = root.AddComponent<DeadBody>();
        SerializedObject so = new SerializedObject(deadBody);
        so.FindProperty("bodyRenderer").objectReferenceValue = sr;
        so.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, DeadBodyPrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateVotingCardPrefab(LoadedAssets assets)
    {
        GameObject root = new GameObject("VotingCard", typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.sizeDelta = new Vector2(360f, 84f);

        Image bgImg = root.GetComponent<Image>();
        bgImg.sprite = assets.panelSprite;
        bgImg.type = Image.Type.Sliced;
        bgImg.color = Hex("#1E293B");

        Button selectBtn = root.GetComponent<Button>();
        selectBtn.targetGraphic = bgImg;

        // ColorSwatch (first Image not on selectButton.gameObject for VotingUI.ExtractSlotFromPrefab)
        GameObject swatchObj = CreateUiChild(root, "ColorSwatch", typeof(Image));
        RectTransform swatchRect = swatchObj.GetComponent<RectTransform>();
        swatchRect.anchorMin = new Vector2(0f, 0.5f);
        swatchRect.anchorMax = new Vector2(0f, 0.5f);
        swatchRect.pivot = new Vector2(0f, 0.5f);
        swatchRect.anchoredPosition = new Vector2(14f, 0f);
        swatchRect.sizeDelta = new Vector2(44f, 44f);
        Image swatchImg = swatchObj.GetComponent<Image>();
        swatchImg.sprite = assets.circleSprite;
        swatchImg.color = Color.red;

        // NameLabel (texts[0])
        TMP_Text nameLabel = CreateTmpText(root, "NameLabel", "Player", 24f, TextAlignmentOptions.Left, assets.tmpFont);
        RectTransform nameRect = nameLabel.rectTransform;
        nameRect.anchorMin = new Vector2(0f, 0.5f);
        nameRect.anchorMax = new Vector2(1f, 1f);
        nameRect.offsetMin = new Vector2(72f, 2f);
        nameRect.offsetMax = new Vector2(-14f, -8f);

        // StatusLabel (texts[1])
        TMP_Text statusLabel = CreateTmpText(root, "StatusLabel", "Alive", 18f, TextAlignmentOptions.Left, assets.tmpFont);
        statusLabel.color = Hex("#94A3B8");
        RectTransform statusRect = statusLabel.rectTransform;
        statusRect.anchorMin = new Vector2(0f, 0f);
        statusRect.anchorMax = new Vector2(1f, 0.5f);
        statusRect.offsetMin = new Vector2(72f, 8f);
        statusRect.offsetMax = new Vector2(-14f, -2f);

        // SelectedHighlight (found by transform.Find("SelectedHighlight"))
        GameObject highlightObj = CreateUiChild(root, "SelectedHighlight", typeof(Image));
        StretchFull(highlightObj.GetComponent<RectTransform>());
        Image highlightImg = highlightObj.GetComponent<Image>();
        highlightImg.sprite = assets.panelSprite;
        highlightImg.type = Image.Type.Sliced;
        highlightImg.color = new Color(0.22f, 0.74f, 0.97f, 0.3f);
        highlightImg.raycastTarget = false;
        highlightObj.SetActive(false);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, VotingCardPrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateGameSystemsPrefab(GameObject humanPrefab, GameObject botPrefab, GameObject deadBodyPrefab)
    {
        GameObject root = new GameObject("GameSystems");

        GameObject charactersParent = new GameObject("Characters");
        charactersParent.transform.SetParent(root.transform, false);

        GameObject deadBodiesParent = new GameObject("DeadBodies");
        deadBodiesParent.transform.SetParent(root.transform, false);

        GameManager gameManager = root.AddComponent<GameManager>();
        ScoreManager scoreManager = root.AddComponent<ScoreManager>();
        WinConditionManager winConditionManager = root.AddComponent<WinConditionManager>();
        CharacterSpawner characterSpawner = root.AddComponent<CharacterSpawner>();
        RoleAssigner roleAssigner = root.AddComponent<RoleAssigner>();
        TaskManager taskManager = root.AddComponent<TaskManager>();
        KillSystem killSystem = root.AddComponent<KillSystem>();
        ReviveSystem reviveSystem = root.AddComponent<ReviveSystem>();
        MeetingManager meetingManager = root.AddComponent<MeetingManager>();
        VotingManager votingManager = root.AddComponent<VotingManager>();
        MatchBootstrap matchBootstrap = root.AddComponent<MatchBootstrap>();

        // GameManager
        SerializedObject gmSo = new SerializedObject(gameManager);
        gmSo.FindProperty("scoreManager").objectReferenceValue = scoreManager;
        gmSo.FindProperty("winConditionManager").objectReferenceValue = winConditionManager;
        gmSo.ApplyModifiedPropertiesWithoutUndo();

        // CharacterSpawner
        SerializedObject csSo = new SerializedObject(characterSpawner);
        csSo.FindProperty("humanPrefab").objectReferenceValue = humanPrefab;
        csSo.FindProperty("botPrefab").objectReferenceValue = botPrefab;
        csSo.FindProperty("charactersParent").objectReferenceValue = charactersParent.transform;
        csSo.ApplyModifiedPropertiesWithoutUndo();

        // TaskManager
        SerializedObject tmSo = new SerializedObject(taskManager);
        tmSo.FindProperty("gameManager").objectReferenceValue = gameManager;
        tmSo.ApplyModifiedPropertiesWithoutUndo();

        // KillSystem
        SerializedObject ksSo = new SerializedObject(killSystem);
        ksSo.FindProperty("gameManager").objectReferenceValue = gameManager;
        ksSo.FindProperty("taskManager").objectReferenceValue = taskManager;
        ksSo.FindProperty("meetingManager").objectReferenceValue = meetingManager;
        ksSo.FindProperty("deadBodyPrefab").objectReferenceValue = deadBodyPrefab;
        ksSo.FindProperty("deadBodiesParent").objectReferenceValue = deadBodiesParent.transform;
        ksSo.FindProperty("wallsLayer").intValue = WallsLayerMask;
        ksSo.ApplyModifiedPropertiesWithoutUndo();

        // ReviveSystem
        SerializedObject rsSo = new SerializedObject(reviveSystem);
        rsSo.FindProperty("gameManager").objectReferenceValue = gameManager;
        rsSo.FindProperty("taskManager").objectReferenceValue = taskManager;
        rsSo.FindProperty("killSystem").objectReferenceValue = killSystem;
        rsSo.FindProperty("wallsLayer").intValue = WallsLayerMask;
        rsSo.ApplyModifiedPropertiesWithoutUndo();

        // MeetingManager
        SerializedObject mmSo = new SerializedObject(meetingManager);
        mmSo.FindProperty("gameManager").objectReferenceValue = gameManager;
        mmSo.FindProperty("taskManager").objectReferenceValue = taskManager;
        mmSo.FindProperty("votingManager").objectReferenceValue = votingManager;
        mmSo.FindProperty("killSystem").objectReferenceValue = killSystem;
        mmSo.FindProperty("wallsLayer").intValue = WallsLayerMask;
        mmSo.ApplyModifiedPropertiesWithoutUndo();

        // MatchBootstrap
        SerializedObject mbSo = new SerializedObject(matchBootstrap);
        mbSo.FindProperty("gameManager").objectReferenceValue = gameManager;
        mbSo.FindProperty("characterSpawner").objectReferenceValue = characterSpawner;
        mbSo.FindProperty("roleAssigner").objectReferenceValue = roleAssigner;
        mbSo.FindProperty("taskManager").objectReferenceValue = taskManager;
        mbSo.FindProperty("killSystem").objectReferenceValue = killSystem;
        mbSo.FindProperty("reviveSystem").objectReferenceValue = reviveSystem;
        mbSo.FindProperty("meetingManager").objectReferenceValue = meetingManager;
        mbSo.FindProperty("votingManager").objectReferenceValue = votingManager;
        mbSo.ApplyModifiedPropertiesWithoutUndo();

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, GameSystemsPrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static GameObject CreateGameplayCanvasPrefab(LoadedAssets assets, GameObject votingCardPrefab)
    {
        GameObject root = CreateCanvasRoot("GameplayCanvas");

        // 1. HUDController (always active) + HUDPanel (toggled on GameState.Playing) + GameplayUI
        GameObject hudController = CreateUiChild(root, "HUDController");
        StretchFull(hudController.GetComponent<RectTransform>());
        GameplayUI gameplayUI = hudController.AddComponent<GameplayUI>();

        GameObject hudPanel = CreateUiChild(hudController, "HUDPanel");
        StretchFull(hudPanel.GetComponent<RectTransform>());

        // Top-left status box
        GameObject statusBox = CreatePanelBox(hudPanel, "StatusBox", assets.panelSprite, Hex("#0F172A", 0.85f),
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -20f), new Vector2(360f, 220f), new Vector2(0f, 1f));
        TMP_Text healthText = CreateAnchoredText(statusBox, "HealthText", "Health: 100%", 24f, TextAlignmentOptions.Left, assets.tmpFont, new Vector2(0f, -14f), new Vector2(328f, 34f));
        TMP_Text scoreText = CreateAnchoredText(statusBox, "ScoreText", "Score: 0", 24f, TextAlignmentOptions.Left, assets.tmpFont, new Vector2(0f, -52f), new Vector2(328f, 34f));
        TMP_Text roleText = CreateAnchoredText(statusBox, "RoleText", "Role: Crewmate", 24f, TextAlignmentOptions.Left, assets.tmpFont, new Vector2(0f, -90f), new Vector2(328f, 34f));
        TMP_Text taskProgressText = CreateAnchoredText(statusBox, "TaskProgressText", "Team Tasks: 0%", 20f, TextAlignmentOptions.Left, assets.tmpFont, new Vector2(0f, -132f), new Vector2(328f, 30f));
        Slider taskProgressSlider = CreateSlider(statusBox, "TaskProgressSlider", assets, new Vector2(16f, -172f), new Vector2(328f, 26f), false);
        RectTransform progressSliderRect = taskProgressSlider.GetComponent<RectTransform>();
        progressSliderRect.anchorMin = new Vector2(0f, 1f);
        progressSliderRect.anchorMax = new Vector2(0f, 1f);
        progressSliderRect.pivot = new Vector2(0f, 1f);
        progressSliderRect.anchoredPosition = new Vector2(16f, -172f);
        taskProgressSlider.interactable = false;

        // Top-left below status: TaskList
        GameObject taskListBox = CreatePanelBox(hudPanel, "TaskListBox", assets.panelSprite, Hex("#0F172A", 0.8f),
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -254f), new Vector2(360f, 210f), new Vector2(0f, 1f));
        TMP_Text taskListHeaderText = CreateAnchoredText(taskListBox, "TaskListHeaderText", "Tasks", 22f, TextAlignmentOptions.Left, assets.tmpFont, new Vector2(0f, -14f), new Vector2(328f, 32f));
        TMP_Text taskListText = CreateAnchoredText(taskListBox, "TaskListText", "- Fix Wiring", 19f, TextAlignmentOptions.TopLeft, assets.tmpFont, new Vector2(0f, -52f), new Vector2(328f, 144f));

        // Top-right: Pause button
        Button pauseButton = CreateButton(hudPanel, "PauseButton", "Pause", assets, Hex("#334155"),
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -20f), new Vector2(140f, 52f), new Vector2(1f, 1f), out _);

        // Bottom-right: Ability buttons
        Button killButton = CreateButton(hudPanel, "KillButton", "Kill [K]", assets, Hex("#B91C1C"),
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-20f, 20f), new Vector2(180f, 64f), new Vector2(1f, 0f), out TMP_Text killButtonText);
        Button reviveButton = CreateButton(hudPanel, "ReviveButton", "Revive [F]", assets, Hex("#15803D"),
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-214f, 20f), new Vector2(180f, 64f), new Vector2(1f, 0f), out TMP_Text reviveButtonText);
        Button reportButton = CreateButton(hudPanel, "ReportButton", "Report [R]", assets, Hex("#D97706"),
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-20f, 96f), new Vector2(180f, 64f), new Vector2(1f, 0f), out TMP_Text reportButtonText);
        Button useButton = CreateButton(hudPanel, "UseButton", "Use [E]", assets, Hex("#2563EB"),
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-214f, 96f), new Vector2(180f, 64f), new Vector2(1f, 0f), out TMP_Text useButtonText);

        // SpectatorPanel
        GameObject spectatorPanel = CreatePanelBox(root, "SpectatorPanel", assets.panelSprite, Hex("#000000", 0.55f),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(560f, 110f), new Vector2(0.5f, 1f));
        TMP_Text spectatorTitleText = CreateAnchoredText(spectatorPanel, "SpectatorTitleText", "YOU ARE DEAD", 32f, TextAlignmentOptions.Center, assets.tmpFont, new Vector2(0f, -14f), new Vector2(520f, 42f));
        spectatorTitleText.color = Hex("#EF4444");
        TMP_Text spectatorReviveInfoText = CreateAnchoredText(spectatorPanel, "SpectatorReviveInfoText", "You can still be revived by the Doctor.", 20f, TextAlignmentOptions.Center, assets.tmpFont, new Vector2(0f, -60f), new Vector2(520f, 32f));
        spectatorPanel.SetActive(false);

        SerializedObject guiSo = new SerializedObject(gameplayUI);
        guiSo.FindProperty("wallsLayer").intValue = WallsLayerMask;
        guiSo.FindProperty("hudRoot").objectReferenceValue = hudPanel;
        guiSo.FindProperty("healthText").objectReferenceValue = healthText;
        guiSo.FindProperty("scoreText").objectReferenceValue = scoreText;
        guiSo.FindProperty("roleText").objectReferenceValue = roleText;
        guiSo.FindProperty("taskProgressText").objectReferenceValue = taskProgressText;
        guiSo.FindProperty("taskProgressSlider").objectReferenceValue = taskProgressSlider;
        guiSo.FindProperty("taskListHeaderText").objectReferenceValue = taskListHeaderText;
        guiSo.FindProperty("taskListText").objectReferenceValue = taskListText;
        guiSo.FindProperty("killButton").objectReferenceValue = killButton;
        guiSo.FindProperty("killButtonText").objectReferenceValue = killButtonText;
        guiSo.FindProperty("reviveButton").objectReferenceValue = reviveButton;
        guiSo.FindProperty("reviveButtonText").objectReferenceValue = reviveButtonText;
        guiSo.FindProperty("reportButton").objectReferenceValue = reportButton;
        guiSo.FindProperty("reportButtonText").objectReferenceValue = reportButtonText;
        guiSo.FindProperty("useButton").objectReferenceValue = useButton;
        guiSo.FindProperty("useButtonText").objectReferenceValue = useButtonText;
        guiSo.FindProperty("pauseButton").objectReferenceValue = pauseButton;
        guiSo.FindProperty("spectatorPanel").objectReferenceValue = spectatorPanel;
        guiSo.FindProperty("spectatorTitleText").objectReferenceValue = spectatorTitleText;
        guiSo.FindProperty("spectatorReviveInfoText").objectReferenceValue = spectatorReviveInfoText;
        guiSo.ApplyModifiedPropertiesWithoutUndo();

        // 2. Four Task Panels
        CreateWiringPanel(root, assets);
        CreateSwipeCardPanel(root, assets);
        CreateDownloadPanel(root, assets);
        CreateTowelsPanel(root, assets);

        // 3. VotingPanel + VotingUI
        CreateVotingUiHierarchy(root, assets, votingCardPrefab);

        // 4. PauseMenuPanel + SettingsPanel
        SettingsUiRefs pauseSettings = CreateSettingsPanel(root, assets, true);
        CreatePauseMenuHierarchy(root, assets, pauseSettings);

        // 5. GameOverPanel + GameOverUI
        CreateGameOverHierarchy(root, assets);

        // 6. RoleRevealPanel + RoleRevealUI (must be created before CutsceneController wires it)
        RoleRevealUI roleRevealUI = CreateRoleRevealHierarchy(root, assets);

        // 7. CutscenePanel + CutsceneController
        CreateCutsceneHierarchy(root, assets, roleRevealUI);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, GameplayCanvasPrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    private static void CreateWiringPanel(GameObject parent, LoadedAssets assets)
    {
        GameObject panel = CreateCenteredModal(parent, "WiringPanel", "Fix Wiring", new Vector2(680f, 480f), assets, out Button closeBtn);
        WiringTask wiringTask = panel.AddComponent<WiringTask>();
        UnityEventTools.AddVoidPersistentListener(closeBtn.onClick, wiringTask.CloseTask);

        Color[] wireColors = { Hex("#EF4444"), Hex("#3B82F6"), Hex("#EAB308"), Hex("#22C55E") };
        string[] wireNames = { "Red", "Blue", "Yellow", "Green" };

        Button[] leftBtns = new Button[4];
        Button[] rightBtns = new Button[4];
        Image[] indicators = new Image[4];

        for (int i = 0; i < 4; i++)
        {
            float y = 110f - i * 74f;
            leftBtns[i] = CreateCenteredButton(panel, $"LeftWire_{wireNames[i]}", wireNames[i], assets, wireColors[i], new Vector2(-200f, y), new Vector2(140f, 50f), out _);
            UnityEventTools.AddIntPersistentListener(leftBtns[i].onClick, wiringTask.SelectLeftWire, i);

            rightBtns[i] = CreateCenteredButton(panel, $"RightWire_{wireNames[i]}", wireNames[i], assets, wireColors[i], new Vector2(200f, y), new Vector2(140f, 50f), out _);
            UnityEventTools.AddIntPersistentListener(rightBtns[i].onClick, wiringTask.ConnectRightWire, i);

            GameObject indObj = CreateUiChild(panel, $"ConnectionIndicator_{wireNames[i]}", typeof(Image));
            RectTransform indRect = indObj.GetComponent<RectTransform>();
            indRect.anchoredPosition = new Vector2(0f, y);
            indRect.sizeDelta = new Vector2(230f, 12f);
            Image indImg = indObj.GetComponent<Image>();
            indImg.color = wireColors[i];
            indObj.SetActive(false);
            indicators[i] = indImg;
        }

        TMP_Text statusText = CreateCenteredText(panel, "StatusText", "Connected: 0/4", 24f, assets.tmpFont, new Vector2(0f, -185f), new Vector2(520f, 40f));

        SerializedObject so = new SerializedObject(wiringTask);
        SetObjectArray(so.FindProperty("leftWireButtons"), leftBtns);
        SetObjectArray(so.FindProperty("rightWireButtons"), rightBtns);
        SetObjectArray(so.FindProperty("connectionIndicators"), indicators);
        so.FindProperty("statusText").objectReferenceValue = statusText;
        so.ApplyModifiedPropertiesWithoutUndo();

        panel.SetActive(false);
    }

    private static void CreateSwipeCardPanel(GameObject parent, LoadedAssets assets)
    {
        GameObject panel = CreateCenteredModal(parent, "SwipeCardPanel", "Swipe Card", new Vector2(680f, 420f), assets, out Button closeBtn);
        SwipeCardTask swipeTask = panel.AddComponent<SwipeCardTask>();
        UnityEventTools.AddVoidPersistentListener(closeBtn.onClick, swipeTask.CloseTask);

        // Card Reader Track
        GameObject trackObj = CreateUiChild(panel, "CardTrack", typeof(Image));
        RectTransform trackRect = trackObj.GetComponent<RectTransform>();
        trackRect.anchoredPosition = new Vector2(0f, 20f);
        trackRect.sizeDelta = new Vector2(520f, 26f);
        trackObj.GetComponent<Image>().color = Hex("#334155");

        // Draggable Card
        GameObject cardObj = CreateUiChild(panel, "Card", typeof(Image));
        RectTransform cardRect = cardObj.GetComponent<RectTransform>();
        cardRect.anchoredPosition = new Vector2(-180f, -30f);
        cardRect.sizeDelta = new Vector2(160f, 100f);
        Image cardImg = cardObj.GetComponent<Image>();
        cardImg.sprite = assets.panelSprite;
        cardImg.type = Image.Type.Sliced;
        cardImg.color = Hex("#38BDF8");
        CreateCenteredText(cardObj, "CardLabel", "ID CARD", 20f, assets.tmpFont, Vector2.zero, new Vector2(140f, 40f));

        TMP_Text statusText = CreateCenteredText(panel, "StatusText", "Swipe Card", 24f, assets.tmpFont, new Vector2(0f, -145f), new Vector2(520f, 40f));

        SerializedObject so = new SerializedObject(swipeTask);
        so.FindProperty("cardTransform").objectReferenceValue = cardRect;
        so.FindProperty("statusText").objectReferenceValue = statusText;
        so.ApplyModifiedPropertiesWithoutUndo();

        panel.SetActive(false);
    }

    private static void CreateDownloadPanel(GameObject parent, LoadedAssets assets)
    {
        GameObject panel = CreateCenteredModal(parent, "DownloadPanel", "Download Data", new Vector2(600f, 380f), assets, out Button closeBtn);
        DownloadTask downloadTask = panel.AddComponent<DownloadTask>();
        UnityEventTools.AddVoidPersistentListener(closeBtn.onClick, downloadTask.CloseTask);

        Slider progressBar = CreateSlider(panel, "ProgressBar", assets, new Vector2(0f, 20f), new Vector2(460f, 34f), true);
        progressBar.interactable = false;
        progressBar.value = 0f;
        Image fillImage = progressBar.fillRect != null ? progressBar.fillRect.GetComponent<Image>() : null;

        TMP_Text progressText = CreateCenteredText(panel, "ProgressText", "0%", 26f, assets.tmpFont, new Vector2(0f, -30f), new Vector2(200f, 36f));
        Button downloadBtn = CreateCenteredButton(panel, "DownloadButton", "Download", assets, Hex("#2563EB"), new Vector2(0f, -105f), new Vector2(220f, 56f), out _);
        UnityEventTools.AddVoidPersistentListener(downloadBtn.onClick, downloadTask.StartDownload);

        SerializedObject so = new SerializedObject(downloadTask);
        so.FindProperty("downloadButton").objectReferenceValue = downloadBtn;
        so.FindProperty("progressBar").objectReferenceValue = progressBar;
        so.FindProperty("fillImage").objectReferenceValue = fillImage;
        so.FindProperty("progressText").objectReferenceValue = progressText;
        so.ApplyModifiedPropertiesWithoutUndo();

        panel.SetActive(false);
    }

    private static void CreateTowelsPanel(GameObject parent, LoadedAssets assets)
    {
        GameObject panel = CreateCenteredModal(parent, "TowelsPanel", "Collect Towels", new Vector2(640f, 420f), assets, out Button closeBtn);
        CollectTowelsTask towelsTask = panel.AddComponent<CollectTowelsTask>();
        UnityEventTools.AddVoidPersistentListener(closeBtn.onClick, towelsTask.CloseTask);

        GameObject[] towelObjects = new GameObject[4];
        Vector2[] positions =
        {
            new Vector2(-150f, 45f),
            new Vector2(150f, 45f),
            new Vector2(-150f, -55f),
            new Vector2(150f, -55f)
        };

        for (int i = 0; i < 4; i++)
        {
            Button towelBtn = CreateCenteredButton(panel, $"Towel_{i + 1}", $"Towel {i + 1}", assets, Hex("#E2E8F0"), positions[i], new Vector2(160f, 68f), out TMP_Text lbl);
            lbl.color = Hex("#0F172A");
            UnityEventTools.AddIntPersistentListener(towelBtn.onClick, towelsTask.CollectTowel, i);
            towelObjects[i] = towelBtn.gameObject;
        }

        TMP_Text countText = CreateCenteredText(panel, "CountText", "0/4", 26f, assets.tmpFont, new Vector2(0f, -111f), new Vector2(240f, 30f));

        SerializedObject so = new SerializedObject(towelsTask);
        SetObjectArray(so.FindProperty("towelObjects"), towelObjects);
        so.FindProperty("countText").objectReferenceValue = countText;
        so.ApplyModifiedPropertiesWithoutUndo();

        AddTowelBasket(towelsTask, assets);
        panel.SetActive(false);
    }

    private static void AddTowelBasket(CollectTowelsTask task, LoadedAssets assets)
    {
        Button basket = CreateCenteredButton(task.gameObject, "BasketButton", "Put towels in basket", assets,
            Hex("#2563EB"), new Vector2(0f, -155f), new Vector2(260f, 48f), out _);
        basket.interactable = false;
        UnityEventTools.AddVoidPersistentListener(basket.onClick, task.PutTowelsInBasket);

        SerializedObject so = new SerializedObject(task);
        so.FindProperty("basketButton").objectReferenceValue = basket;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateVotingUiHierarchy(GameObject parent, LoadedAssets assets, GameObject votingCardPrefab)
    {
        GameObject votingRoot = CreateUiChild(parent, "VotingUIController");
        StretchFull(votingRoot.GetComponent<RectTransform>());
        VotingUI votingUI = votingRoot.AddComponent<VotingUI>();

        // VotingPanel
        GameObject votingPanel = CreatePanelBox(votingRoot, "VotingPanel", assets.panelSprite, Hex("#0F172A", 0.95f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 760f), new Vector2(0.5f, 0.5f));
        CreateAnchoredText(votingPanel, "VotingTitle", "WHO IS THE IMPOSTOR?", 36f, TextAlignmentOptions.Center, assets.tmpFont, new Vector2(0f, -24f), new Vector2(600f, 48f));
        TMP_Text timerText = CreateAnchoredText(votingPanel, "TimerText", "Voting Time: 30s", 26f, TextAlignmentOptions.Right, assets.tmpFont, new Vector2(-30f, -28f), new Vector2(280f, 40f), new Vector2(1f, 1f), new Vector2(1f, 1f));

        GameObject cardsContainer = CreateUiChild(votingPanel, "CardsContainer", typeof(GridLayoutGroup));
        RectTransform containerRect = cardsContainer.GetComponent<RectTransform>();
        containerRect.anchorMin = new Vector2(0.5f, 0.5f);
        containerRect.anchorMax = new Vector2(0.5f, 0.5f);
        containerRect.anchoredPosition = new Vector2(0f, 10f);
        containerRect.sizeDelta = new Vector2(960f, 480f);
        GridLayoutGroup grid = cardsContainer.GetComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(360f, 84f);
        grid.spacing = new Vector2(24f, 16f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 2;
        grid.childAlignment = TextAnchor.UpperCenter;

        TMP_Text voteHintText = CreateCenteredText(votingPanel, "VoteHintText", "Select a living player or Skip Vote.", 22f, assets.tmpFont, new Vector2(0f, -265f), new Vector2(760f, 36f));
        Button confirmBtn = CreateCenteredButton(votingPanel, "ConfirmVoteButton", "Confirm Vote", assets, Hex("#16A34A"), new Vector2(-140f, -325f), new Vector2(220f, 56f), out _);
        Button skipBtn = CreateCenteredButton(votingPanel, "SkipVoteButton", "Skip Vote", assets, Hex("#475569"), new Vector2(140f, -325f), new Vector2(220f, 56f), out _);
        votingPanel.SetActive(false);

        // ResultPanel
        GameObject resultPanel = CreatePanelBox(votingRoot, "MeetingResultPanel", assets.panelSprite, Hex("#0F172A", 0.95f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 360f), new Vector2(0.5f, 0.5f));
        TMP_Text resultSummaryText = CreateCenteredText(resultPanel, "ResultSummaryText", "No one was ejected.", 34f, assets.tmpFont, new Vector2(0f, 40f), new Vector2(680f, 120f));
        TMP_Text remainingImpostorsText = CreateCenteredText(resultPanel, "RemainingImpostorsText", "1 Impostor remaining.", 26f, assets.tmpFont, new Vector2(0f, -65f), new Vector2(560f, 44f));
        resultPanel.SetActive(false);

        SerializedObject so = new SerializedObject(votingUI);
        so.FindProperty("votingPanel").objectReferenceValue = votingPanel;
        so.FindProperty("resultPanel").objectReferenceValue = resultPanel;
        so.FindProperty("votingCardPrefab").objectReferenceValue = votingCardPrefab;
        so.FindProperty("cardsContainer").objectReferenceValue = cardsContainer.transform;
        so.FindProperty("confirmVoteButton").objectReferenceValue = confirmBtn;
        so.FindProperty("skipVoteButton").objectReferenceValue = skipBtn;
        so.FindProperty("timerText").objectReferenceValue = timerText;
        so.FindProperty("voteHintText").objectReferenceValue = voteHintText;
        so.FindProperty("resultSummaryText").objectReferenceValue = resultSummaryText;
        so.FindProperty("remainingImpostorsText").objectReferenceValue = remainingImpostorsText;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreatePauseMenuHierarchy(GameObject parent, LoadedAssets assets, SettingsUiRefs settingsRefs)
    {
        GameObject pauseRoot = CreateUiChild(parent, "PauseMenuController");
        StretchFull(pauseRoot.GetComponent<RectTransform>());
        PauseMenu pauseMenu = pauseRoot.AddComponent<PauseMenu>();

        GameObject pausePanel = CreateUiChild(pauseRoot, "PauseMenuPanel", typeof(Image));
        StretchFull(pausePanel.GetComponent<RectTransform>());
        Image pauseBackdrop = pausePanel.GetComponent<Image>();
        pauseBackdrop.color = Hex("#000000", 0.65f);
        pauseBackdrop.raycastTarget = true;

        GameObject pauseBox = CreatePanelBox(pausePanel, "PauseMenuBox", assets.panelSprite, Hex("#0F172A", 0.95f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(480f, 480f), new Vector2(0.5f, 0.5f));
        CreateCenteredText(pauseBox, "PauseTitle", "PAUSED", 38f, assets.tmpFont, new Vector2(0f, 175f), new Vector2(360f, 52f));

        Button resumeBtn = CreateCenteredButton(pauseBox, "ResumeButton", "Resume", assets, Hex("#16A34A"), new Vector2(0f, 85f), new Vector2(280f, 56f), out _);
        Button restartBtn = CreateCenteredButton(pauseBox, "RestartMatchButton", "Restart Match", assets, Hex("#2563EB"), new Vector2(0f, 10f), new Vector2(280f, 56f), out _);
        Button settingsBtn = CreateCenteredButton(pauseBox, "SettingsButton", "Settings", assets, Hex("#475569"), new Vector2(0f, -65f), new Vector2(280f, 56f), out _);
        Button mainMenuBtn = CreateCenteredButton(pauseBox, "MainMenuButton", "Main Menu", assets, Hex("#B91C1C"), new Vector2(0f, -140f), new Vector2(280f, 56f), out _);
        pausePanel.SetActive(false);

        SerializedObject so = new SerializedObject(pauseMenu);
        so.FindProperty("settingsUI").objectReferenceValue = settingsRefs.settingsUI;
        so.FindProperty("pausePanel").objectReferenceValue = pausePanel;
        so.FindProperty("settingsPanel").objectReferenceValue = settingsRefs.panel;
        so.FindProperty("resumeButton").objectReferenceValue = resumeBtn;
        so.FindProperty("restartMatchButton").objectReferenceValue = restartBtn;
        so.FindProperty("settingsButton").objectReferenceValue = settingsBtn;
        so.FindProperty("settingsBackButton").objectReferenceValue = settingsRefs.backButton;
        so.FindProperty("mainMenuButton").objectReferenceValue = mainMenuBtn;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void CreateGameOverHierarchy(GameObject parent, LoadedAssets assets)
    {
        GameObject goRoot = CreateUiChild(parent, "GameOverUIController");
        StretchFull(goRoot.GetComponent<RectTransform>());
        GameOverUI gameOverUI = goRoot.AddComponent<GameOverUI>();

        GameObject panel = CreatePanelBox(goRoot, "GameOverPanel", assets.panelSprite, Hex("#0B1020", 0.96f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(740f, 520f), new Vector2(0.5f, 0.5f));

        TMP_Text outcomeTitleText = CreateCenteredText(panel, "OutcomeTitleText", "VICTORY", 52f, assets.tmpFont, new Vector2(0f, 185f), new Vector2(640f, 64f));
        TMP_Text winningTeamText = CreateCenteredText(panel, "WinningTeamText", "Crewmates Win", 30f, assets.tmpFont, new Vector2(0f, 120f), new Vector2(640f, 44f));
        TMP_Text humanRoleText = CreateCenteredText(panel, "HumanRoleText", "Your Role: Crewmate", 26f, assets.tmpFont, new Vector2(0f, 65f), new Vector2(640f, 40f));
        TMP_Text finalScoreText = CreateCenteredText(panel, "FinalScoreText", "Final Score: 0", 28f, assets.tmpFont, new Vector2(0f, 10f), new Vector2(640f, 40f));
        TMP_Text statsSummaryText = CreateCenteredText(panel, "StatsSummaryText", "Tasks Completed: 0", 24f, assets.tmpFont, new Vector2(0f, -45f), new Vector2(640f, 40f));
        TMP_Text unlockedNoticeText = CreateCenteredText(panel, "UnlockedLevelNoticeText", "Level 2 Unlocked!", 26f, assets.tmpFont, new Vector2(0f, -95f), new Vector2(640f, 40f));
        unlockedNoticeText.color = Hex("#FACC15");

        Button playAgainBtn = CreateCenteredButton(panel, "PlayAgainButton", "Play Again", assets, Hex("#16A34A"), new Vector2(-145f, -180f), new Vector2(230f, 58f), out _);
        Button mainMenuBtn = CreateCenteredButton(panel, "MainMenuButton", "Main Menu", assets, Hex("#334155"), new Vector2(145f, -180f), new Vector2(230f, 58f), out _);
        panel.SetActive(false);

        SerializedObject so = new SerializedObject(gameOverUI);
        so.FindProperty("gameOverPanel").objectReferenceValue = panel;
        so.FindProperty("outcomeTitleText").objectReferenceValue = outcomeTitleText;
        so.FindProperty("winningTeamText").objectReferenceValue = winningTeamText;
        so.FindProperty("humanRoleText").objectReferenceValue = humanRoleText;
        so.FindProperty("finalScoreText").objectReferenceValue = finalScoreText;
        so.FindProperty("statsSummaryText").objectReferenceValue = statsSummaryText;
        so.FindProperty("unlockedLevelNoticeText").objectReferenceValue = unlockedNoticeText;
        so.FindProperty("playAgainButton").objectReferenceValue = playAgainBtn;
        so.FindProperty("mainMenuButton").objectReferenceValue = mainMenuBtn;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static RoleRevealUI CreateRoleRevealHierarchy(GameObject parent, LoadedAssets assets)
    {
        GameObject controllerObj = CreateUiChild(parent, "RoleRevealController");
        StretchFull(controllerObj.GetComponent<RectTransform>());
        RoleRevealUI roleRevealUI = controllerObj.AddComponent<RoleRevealUI>();

        GameObject panel = CreatePanelBox(controllerObj, "RoleRevealPanel", assets.panelSprite, Hex("#050814", 0.96f),
            new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
        StretchFull(panel.GetComponent<RectTransform>());

        GameObject accentObj = CreateUiChild(panel, "RoleAccentImage", typeof(Image));
        RectTransform accentRect = accentObj.GetComponent<RectTransform>();
        accentRect.anchoredPosition = new Vector2(0f, 130f);
        accentRect.sizeDelta = new Vector2(360f, 10f);
        Image roleAccentImage = accentObj.GetComponent<Image>();

        TMP_Text roleTitleText = CreateCenteredText(panel, "RoleTitleText", "CREWMATE", 68f, assets.tmpFont, new Vector2(0f, 50f), new Vector2(900f, 90f));
        TMP_Text roleInstructionsText = CreateCenteredText(panel, "RoleInstructionsText", "Complete all tasks and vote out the Impostors.", 30f, assets.tmpFont, new Vector2(0f, -60f), new Vector2(900f, 80f));
        panel.SetActive(false);

        SerializedObject so = new SerializedObject(roleRevealUI);
        so.FindProperty("roleRevealPanel").objectReferenceValue = panel;
        so.FindProperty("roleTitleText").objectReferenceValue = roleTitleText;
        so.FindProperty("roleInstructionsText").objectReferenceValue = roleInstructionsText;
        so.FindProperty("roleAccentImage").objectReferenceValue = roleAccentImage;
        so.ApplyModifiedPropertiesWithoutUndo();

        return roleRevealUI;
    }

    private static void CreateCutsceneHierarchy(GameObject parent, LoadedAssets assets, RoleRevealUI roleRevealUI)
    {
        GameObject controllerObj = CreateUiChild(parent, "CutsceneController");
        StretchFull(controllerObj.GetComponent<RectTransform>());
        CutsceneController cutsceneController = controllerObj.AddComponent<CutsceneController>();

        GameObject panel = CreatePanelBox(controllerObj, "CutscenePanel", assets.panelSprite, Hex("#020617", 1f),
            new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
        StretchFull(panel.GetComponent<RectTransform>());
        CanvasGroup cg = panel.AddComponent<CanvasGroup>();

        GameObject imgObj = CreateUiChild(panel, "LevelImage", typeof(Image));
        RectTransform imgRect = imgObj.GetComponent<RectTransform>();
        imgRect.anchoredPosition = new Vector2(0f, 40f);
        imgRect.sizeDelta = new Vector2(960f, 540f);
        Image levelImage = imgObj.GetComponent<Image>();
        levelImage.preserveAspect = true;

        GameObject accentObj = CreateUiChild(panel, "ThemeAccentImage", typeof(Image));
        RectTransform accentRect = accentObj.GetComponent<RectTransform>();
        accentRect.anchoredPosition = new Vector2(0f, -260f);
        accentRect.sizeDelta = new Vector2(460f, 8f);
        Image themeAccentImage = accentObj.GetComponent<Image>();

        TMP_Text levelTitleText = CreateCenteredText(panel, "LevelTitleText", "The Spaceship", 48f, assets.tmpFont, new Vector2(0f, -310f), new Vector2(800f, 64f));
        panel.SetActive(false);

        SerializedObject so = new SerializedObject(cutsceneController);
        so.FindProperty("roleRevealUI").objectReferenceValue = roleRevealUI;
        so.FindProperty("cutscenePanel").objectReferenceValue = panel;
        so.FindProperty("canvasGroup").objectReferenceValue = cg;
        so.FindProperty("levelImage").objectReferenceValue = levelImage;
        so.FindProperty("themeAccentImage").objectReferenceValue = themeAccentImage;
        so.FindProperty("levelTitleText").objectReferenceValue = levelTitleText;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    #endregion

    #region MainMenu Scene

    private static void BuildMainMenuScene(LoadedAssets assets)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Main Camera
        GameObject camObj = new GameObject("Main Camera");
        camObj.tag = "MainCamera";
        Camera cam = camObj.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.backgroundColor = Hex("#0B1020");
        camObj.AddComponent<AudioListener>();
        camObj.transform.position = new Vector3(0f, 0f, -10f);

        // EventSystem
        CreateEventSystem();

        // AudioManager
        AudioManager audioManager = CreateAudioManager(assets);

        // MainMenuCanvas
        GameObject canvasObj = CreateCanvasRoot("MainMenuCanvas");
        MainMenu mainMenu = canvasObj.AddComponent<MainMenu>();

        // 1. MainMenuPanel
        GameObject mainMenuPanel = CreatePanelBox(canvasObj, "MainMenuPanel", assets.panelSprite, Hex("#0B1020", 0.92f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 540f), new Vector2(0.5f, 0.5f));
        CreateCenteredText(mainMenuPanel, "GameTitleText", "AMONG US 2D", 54f, assets.tmpFont, new Vector2(0f, 190f), new Vector2(480f, 70f));

        Button playBtn = CreateCenteredButton(mainMenuPanel, "PlayButton", "Play", assets, Hex("#16A34A"), new Vector2(0f, 75f), new Vector2(300f, 60f), out _);
        Button howToPlayBtn = CreateCenteredButton(mainMenuPanel, "HowToPlayButton", "How To Play", assets, Hex("#2563EB"), new Vector2(0f, -5f), new Vector2(300f, 60f), out _);
        Button settingsBtn = CreateCenteredButton(mainMenuPanel, "SettingsButton", "Settings", assets, Hex("#475569"), new Vector2(0f, -85f), new Vector2(300f, 60f), out _);
        Button exitBtn = CreateCenteredButton(mainMenuPanel, "ExitButton", "Exit", assets, Hex("#B91C1C"), new Vector2(0f, -165f), new Vector2(300f, 60f), out _);

        UnityEventTools.AddVoidPersistentListener(playBtn.onClick, mainMenu.OpenLevelSelection);
        UnityEventTools.AddVoidPersistentListener(howToPlayBtn.onClick, mainMenu.OpenHowToPlay);
        UnityEventTools.AddVoidPersistentListener(settingsBtn.onClick, mainMenu.OpenSettings);
        UnityEventTools.AddVoidPersistentListener(exitBtn.onClick, mainMenu.ExitGame);

        // 2. LevelSelectionPanel + LevelSelectionUI (3 cards)
        GameObject levelSelPanel = CreatePanelBox(canvasObj, "LevelSelectionPanel", assets.panelSprite, Hex("#0F172A", 0.96f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1040f, 540f), new Vector2(0.5f, 0.5f));
        LevelSelectionUI levelSelectionUI = levelSelPanel.AddComponent<LevelSelectionUI>();
        CreateCenteredText(levelSelPanel, "LevelSelectionTitle", "SELECT LEVEL", 42f, assets.tmpFont, new Vector2(0f, 200f), new Vector2(600f, 56f));

        string[] levelNames = { "Level 1: The Spaceship", "Level 2: The Space Station", "Level 3: The Alien Base" };
        SerializedObject lsSo = new SerializedObject(levelSelectionUI);
        lsSo.FindProperty("mainMenu").objectReferenceValue = mainMenu;
        SerializedProperty cardsProp = lsSo.FindProperty("levelCards");
        cardsProp.arraySize = 3;

        for (int i = 0; i < 3; i++)
        {
            int levelNum = i + 1;
            float x = -310f + i * 310f;
            GameObject cardObj = CreatePanelBox(levelSelPanel, $"LevelCard_{levelNum}", assets.panelSprite, Hex("#1E293B"),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 10f), new Vector2(280f, 280f), new Vector2(0.5f, 0.5f));
            CreateCenteredText(cardObj, "LevelTitle", levelNames[i], 24f, assets.tmpFont, new Vector2(0f, 80f), new Vector2(240f, 64f));
            TMP_Text statusText = CreateCenteredText(cardObj, "StatusText", levelNum == 1 ? "Unlocked" : "Locked", 20f, assets.tmpFont, new Vector2(0f, 10f), new Vector2(220f, 36f));
            Button selectBtn = CreateCenteredButton(cardObj, "SelectButton", "Select", assets, Hex("#2563EB"), new Vector2(0f, -85f), new Vector2(200f, 54f), out _);
            UnityEventTools.AddIntPersistentListener(selectBtn.onClick, levelSelectionUI.OnLevelSelected, levelNum);

            GameObject lockedOverlay = CreatePanelBox(cardObj, "LockedOverlay", assets.panelSprite, Hex("#000000", 0.55f),
                new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero, new Vector2(0.5f, 0.5f));
            StretchFull(lockedOverlay.GetComponent<RectTransform>());
            CreateCenteredText(lockedOverlay, "LockedText", "LOCKED", 28f, assets.tmpFont, Vector2.zero, new Vector2(200f, 44f));
            lockedOverlay.SetActive(levelNum != 1);

            SerializedProperty elem = cardsProp.GetArrayElementAtIndex(i);
            elem.FindPropertyRelative("levelNumber").intValue = levelNum;
            elem.FindPropertyRelative("selectButton").objectReferenceValue = selectBtn;
            elem.FindPropertyRelative("lockedOverlay").objectReferenceValue = lockedOverlay;
            elem.FindPropertyRelative("statusText").objectReferenceValue = statusText;
        }
        lsSo.ApplyModifiedPropertiesWithoutUndo();

        Button levelSelBackBtn = CreateCenteredButton(levelSelPanel, "BackButton", "Back", assets, Hex("#475569"), new Vector2(0f, -205f), new Vector2(220f, 52f), out _);
        UnityEventTools.AddVoidPersistentListener(levelSelBackBtn.onClick, mainMenu.ShowMainMenu);
        levelSelPanel.SetActive(false);

        // 3. GameConfigurationPanel
        GameObject configPanel = CreatePanelBox(canvasObj, "GameConfigurationPanel", assets.panelSprite, Hex("#0F172A", 0.96f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 600f), new Vector2(0.5f, 0.5f));
        CreateCenteredText(configPanel, "ConfigTitle", "MATCH CONFIGURATION", 38f, assets.tmpFont, new Vector2(0f, 240f), new Vector2(640f, 50f));
        TMP_Text selectedLevelText = CreateCenteredText(configPanel, "SelectedLevelText", "Level 1", 28f, assets.tmpFont, new Vector2(0f, 185f), new Vector2(400f, 40f));

        CreateCenteredText(configPanel, "TotalPlayersLabel", "Total Players:", 24f, assets.tmpFont, new Vector2(-210f, 115f), new Vector2(200f, 38f));
        TMP_Text totalPlayersText = CreateCenteredText(configPanel, "TotalPlayersText", "6", 26f, assets.tmpFont, new Vector2(-60f, 115f), new Vector2(70f, 38f));
        int[] playerCounts = { 6, 8, 10 };
        for (int i = 0; i < playerCounts.Length; i++)
        {
            int count = playerCounts[i];
            Button btn = CreateCenteredButton(configPanel, $"Players_{count}_Button", count.ToString(), assets, Hex("#2563EB"), new Vector2(45f + i * 95f, 115f), new Vector2(80f, 48f), out _);
            UnityEventTools.AddIntPersistentListener(btn.onClick, mainMenu.SelectTotalPlayers, count);
        }

        CreateCenteredText(configPanel, "ImpostorsLabel", "Impostors:", 24f, assets.tmpFont, new Vector2(-210f, 40f), new Vector2(200f, 38f));
        TMP_Text impostorCountText = CreateCenteredText(configPanel, "ImpostorCountText", "1", 26f, assets.tmpFont, new Vector2(-60f, 40f), new Vector2(70f, 38f));
        int[] impostorCounts = { 1, 2, 3 };
        for (int i = 0; i < impostorCounts.Length; i++)
        {
            int count = impostorCounts[i];
            Button btn = CreateCenteredButton(configPanel, $"Impostors_{count}_Button", count.ToString(), assets, Hex("#B91C1C"), new Vector2(45f + i * 95f, 40f), new Vector2(80f, 48f), out _);
            UnityEventTools.AddIntPersistentListener(btn.onClick, mainMenu.SelectImpostorCount, count);
        }

        TMP_Text doctorInfoText = CreateCenteredText(configPanel, "DoctorInfoText", "Doctor: 1 (Fixed)", 24f, assets.tmpFont, new Vector2(0f, -35f), new Vector2(400f, 38f));
        TMP_Text configErrorText = CreateCenteredText(configPanel, "ConfigErrorText", "", 20f, assets.tmpFont, new Vector2(0f, -100f), new Vector2(680f, 56f));
        configErrorText.color = Hex("#F87171");

        Button startMatchBtn = CreateCenteredButton(configPanel, "StartMatchButton", "Start Match", assets, Hex("#16A34A"), new Vector2(140f, -210f), new Vector2(240f, 58f), out _);
        Button configBackBtn = CreateCenteredButton(configPanel, "BackButton", "Back", assets, Hex("#475569"), new Vector2(-140f, -210f), new Vector2(220f, 58f), out _);
        UnityEventTools.AddVoidPersistentListener(startMatchBtn.onClick, mainMenu.StartMatch);
        UnityEventTools.AddVoidPersistentListener(configBackBtn.onClick, mainMenu.OpenLevelSelection);
        configPanel.SetActive(false);

        // 4. HowToPlayPanel
        GameObject howToPlayPanel = CreatePanelBox(canvasObj, "HowToPlayPanel", assets.panelSprite, Hex("#0F172A", 0.96f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(840f, 560f), new Vector2(0.5f, 0.5f));
        CreateCenteredText(howToPlayPanel, "HowToPlayTitle", "HOW TO PLAY", 40f, assets.tmpFont, new Vector2(0f, 215f), new Vector2(500f, 52f));
        TMP_Text instructions = CreateCenteredText(howToPlayPanel, "InstructionsText",
            "Controls:\n" +
            "- WASD / Arrow Keys: Move\n" +
            "- E: Use Task Station or Emergency Button\n" +
            "- K: Kill (Impostor only)\n" +
            "- F: Revive Dead Body (Doctor only, once per match)\n" +
            "- R: Report Dead Body\n" +
            "- Escape: Pause Menu\n\n" +
            "Crewmates & Doctor win by completing all tasks or voting out all Impostors.\n" +
            "Impostors win by eliminating all Crewmates.",
            22f, assets.tmpFont, new Vector2(0f, 10f), new Vector2(760f, 310f));
        instructions.alignment = TextAlignmentOptions.Left;
        Button howToBackBtn = CreateCenteredButton(howToPlayPanel, "BackButton", "Back", assets, Hex("#475569"), new Vector2(0f, -210f), new Vector2(220f, 54f), out _);
        UnityEventTools.AddVoidPersistentListener(howToBackBtn.onClick, mainMenu.ShowMainMenu);
        howToPlayPanel.SetActive(false);

        // 5. SettingsPanel + SettingsUI
        SettingsUiRefs settingsRefs = CreateSettingsPanel(canvasObj, assets, false);
        UnityEventTools.AddVoidPersistentListener(settingsRefs.backButton.onClick, mainMenu.ShowMainMenu);

        // Wire MainMenu
        SerializedObject mmSo = new SerializedObject(mainMenu);
        mmSo.FindProperty("mainMenuPanel").objectReferenceValue = mainMenuPanel;
        mmSo.FindProperty("levelSelectionPanel").objectReferenceValue = levelSelPanel;
        mmSo.FindProperty("gameConfigPanel").objectReferenceValue = configPanel;
        mmSo.FindProperty("howToPlayPanel").objectReferenceValue = howToPlayPanel;
        mmSo.FindProperty("settingsPanel").objectReferenceValue = settingsRefs.panel;
        mmSo.FindProperty("levelSelectionUI").objectReferenceValue = levelSelectionUI;
        mmSo.FindProperty("settingsUI").objectReferenceValue = settingsRefs.settingsUI;
        mmSo.FindProperty("selectedLevelText").objectReferenceValue = selectedLevelText;
        mmSo.FindProperty("totalPlayersText").objectReferenceValue = totalPlayersText;
        mmSo.FindProperty("impostorCountText").objectReferenceValue = impostorCountText;
        mmSo.FindProperty("doctorInfoText").objectReferenceValue = doctorInfoText;
        mmSo.FindProperty("configErrorText").objectReferenceValue = configErrorText;
        mmSo.FindProperty("startMatchButton").objectReferenceValue = startMatchBtn;
        mmSo.FindProperty("audioManager").objectReferenceValue = audioManager;
        mmSo.ApplyModifiedPropertiesWithoutUndo();

        if (settingsRefs.settingsUI != null)
        {
            SerializedObject suiSo = new SerializedObject(settingsRefs.settingsUI);
            suiSo.FindProperty("audioManager").objectReferenceValue = audioManager;
            suiSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.SaveScene(scene, MainMenuScenePath);
    }

    #endregion

    #region Level1 Integration

    private static void IntegrateLevel1Scene(LoadedAssets assets)
    {
        Scene scene = EditorSceneManager.OpenScene(Level1ScenePath, OpenSceneMode.Single);

        EventSystem existingEs = Object.FindObjectOfType<EventSystem>();
        if (existingEs == null)
        {
            CreateEventSystem();
        }
        else
        {
            existingEs.sendNavigationEvents = false;
        }

        AudioManager audioManager = Object.FindObjectOfType<AudioManager>();
        if (audioManager == null)
        {
            audioManager = CreateAudioManager(assets);
        }

        // Remove any previous GameSystems / GameplayCanvas instances so re-running BuildT13 is idempotent.
        GameManager[] existingGms = Object.FindObjectsOfType<GameManager>(true);
        for (int i = 0; i < existingGms.Length; i++)
        {
            if (existingGms[i] != null)
            {
                Object.DestroyImmediate(existingGms[i].gameObject);
            }
        }

        Canvas[] existingCanvases = Object.FindObjectsOfType<Canvas>(true);
        for (int i = 0; i < existingCanvases.Length; i++)
        {
            if (existingCanvases[i] != null && existingCanvases[i].gameObject.name.Contains("GameplayCanvas"))
            {
                Object.DestroyImmediate(existingCanvases[i].gameObject);
            }
        }

        GameObject gameSystemsPrefab = LoadRequired<GameObject>(GameSystemsPrefabPath);
        GameObject gameplayCanvasPrefab = LoadRequired<GameObject>(GameplayCanvasPrefabPath);

        GameObject gameSystemsInstance = (GameObject)PrefabUtility.InstantiatePrefab(gameSystemsPrefab, scene);
        GameObject gameplayCanvasInstance = (GameObject)PrefabUtility.InstantiatePrefab(gameplayCanvasPrefab, scene);

        GameManager gameManager = gameSystemsInstance.GetComponent<GameManager>();
        WinConditionManager winConditionManager = gameSystemsInstance.GetComponent<WinConditionManager>();
        TaskManager taskManager = gameSystemsInstance.GetComponent<TaskManager>();
        KillSystem killSystem = gameSystemsInstance.GetComponent<KillSystem>();
        ReviveSystem reviveSystem = gameSystemsInstance.GetComponent<ReviveSystem>();
        MeetingManager meetingManager = gameSystemsInstance.GetComponent<MeetingManager>();
        VotingManager votingManager = gameSystemsInstance.GetComponent<VotingManager>();
        MatchBootstrap matchBootstrap = gameSystemsInstance.GetComponent<MatchBootstrap>();

        LevelSettings levelSettings = Object.FindObjectOfType<LevelSettings>();
        EmergencyButton emergencyButton = Object.FindObjectOfType<EmergencyButton>();
        TaskLocation[] taskLocations = Object.FindObjectsOfType<TaskLocation>();
        Waypoint[] waypoints = Object.FindObjectsOfType<Waypoint>();

        GameplayUI gameplayUI = gameplayCanvasInstance.GetComponentInChildren<GameplayUI>(true);
        VotingUI votingUI = gameplayCanvasInstance.GetComponentInChildren<VotingUI>(true);
        PauseMenu pauseMenu = gameplayCanvasInstance.GetComponentInChildren<PauseMenu>(true);
        SettingsUI settingsUI = gameplayCanvasInstance.GetComponentInChildren<SettingsUI>(true);
        GameOverUI gameOverUI = gameplayCanvasInstance.GetComponentInChildren<GameOverUI>(true);
        RoleRevealUI roleRevealUI = gameplayCanvasInstance.GetComponentInChildren<RoleRevealUI>(true);
        CutsceneController cutsceneController = gameplayCanvasInstance.GetComponentInChildren<CutsceneController>(true);

        WiringTask wiringTask = gameplayCanvasInstance.GetComponentInChildren<WiringTask>(true);
        SwipeCardTask swipeCardTask = gameplayCanvasInstance.GetComponentInChildren<SwipeCardTask>(true);
        DownloadTask downloadTask = gameplayCanvasInstance.GetComponentInChildren<DownloadTask>(true);
        CollectTowelsTask towelsTask = gameplayCanvasInstance.GetComponentInChildren<CollectTowelsTask>(true);

        // Main Camera + CameraFollow
        Camera mainCam = Camera.main != null ? Camera.main : Object.FindObjectOfType<Camera>();
        if (mainCam != null)
        {
            mainCam.orthographic = true;
            mainCam.orthographicSize = 5f;
            CameraFollow camFollow = mainCam.GetComponent<CameraFollow>();
            if (camFollow == null)
            {
                camFollow = mainCam.gameObject.AddComponent<CameraFollow>();
            }
            SerializedObject cfSo = new SerializedObject(camFollow);
            cfSo.FindProperty("gameManager").objectReferenceValue = gameManager;
            cfSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // GameManager -> LevelSettings
        SerializedObject gmSo = new SerializedObject(gameManager);
        gmSo.FindProperty("levelSettings").objectReferenceValue = levelSettings;
        gmSo.ApplyModifiedPropertiesWithoutUndo();

        // MeetingManager -> EmergencyButton & AudioManager
        SerializedObject mmSo = new SerializedObject(meetingManager);
        mmSo.FindProperty("emergencyButton").objectReferenceValue = emergencyButton;
        mmSo.FindProperty("audioManager").objectReferenceValue = audioManager;
        mmSo.ApplyModifiedPropertiesWithoutUndo();

        // KillSystem & ReviveSystem -> AudioManager
        if (killSystem != null)
        {
            SerializedObject ksSo = new SerializedObject(killSystem);
            ksSo.FindProperty("audioManager").objectReferenceValue = audioManager;
            ksSo.ApplyModifiedPropertiesWithoutUndo();
        }

        if (reviveSystem != null)
        {
            SerializedObject rsSo = new SerializedObject(reviveSystem);
            rsSo.FindProperty("audioManager").objectReferenceValue = audioManager;
            rsSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // TaskManager -> 4 Task Panels & AudioManager
        SerializedObject tmSo = new SerializedObject(taskManager);
        tmSo.FindProperty("wiringPanel").objectReferenceValue = wiringTask != null ? wiringTask.gameObject : null;
        tmSo.FindProperty("swipeCardPanel").objectReferenceValue = swipeCardTask != null ? swipeCardTask.gameObject : null;
        tmSo.FindProperty("downloadPanel").objectReferenceValue = downloadTask != null ? downloadTask.gameObject : null;
        tmSo.FindProperty("towelsPanel").objectReferenceValue = towelsTask != null ? towelsTask.gameObject : null;
        tmSo.FindProperty("audioManager").objectReferenceValue = audioManager;
        tmSo.ApplyModifiedPropertiesWithoutUndo();

        // MatchBootstrap -> LevelSettings, CutsceneController, AudioManager, EmergencyButton, TaskLocations, Waypoints
        SerializedObject mbSo = new SerializedObject(matchBootstrap);
        mbSo.FindProperty("levelSettings").objectReferenceValue = levelSettings;
        mbSo.FindProperty("cutsceneController").objectReferenceValue = cutsceneController;
        mbSo.FindProperty("audioManager").objectReferenceValue = audioManager;
        mbSo.FindProperty("emergencyButton").objectReferenceValue = emergencyButton;
        SetObjectArray(mbSo.FindProperty("taskLocations"), taskLocations);
        SetObjectArray(mbSo.FindProperty("roomWaypoints"), waypoints);
        mbSo.ApplyModifiedPropertiesWithoutUndo();

        // GameplayUI
        if (gameplayUI != null)
        {
            SerializedObject guiSo = new SerializedObject(gameplayUI);
            guiSo.FindProperty("gameManager").objectReferenceValue = gameManager;
            guiSo.FindProperty("winConditionManager").objectReferenceValue = winConditionManager;
            guiSo.FindProperty("taskManager").objectReferenceValue = taskManager;
            guiSo.FindProperty("killSystem").objectReferenceValue = killSystem;
            guiSo.FindProperty("reviveSystem").objectReferenceValue = reviveSystem;
            guiSo.FindProperty("meetingManager").objectReferenceValue = meetingManager;
            guiSo.FindProperty("emergencyButton").objectReferenceValue = emergencyButton;
            guiSo.FindProperty("audioManager").objectReferenceValue = audioManager;
            SetObjectArray(guiSo.FindProperty("taskLocations"), taskLocations);
            guiSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // Task Mini-Games
        WireTaskScriptRefs(wiringTask, gameManager, taskManager);
        WireTaskScriptRefs(swipeCardTask, gameManager, taskManager);
        WireTaskScriptRefs(downloadTask, gameManager, taskManager);
        WireTaskScriptRefs(towelsTask, gameManager, taskManager);

        // VotingUI
        if (votingUI != null)
        {
            SerializedObject vuiSo = new SerializedObject(votingUI);
            vuiSo.FindProperty("gameManager").objectReferenceValue = gameManager;
            vuiSo.FindProperty("meetingManager").objectReferenceValue = meetingManager;
            vuiSo.FindProperty("votingManager").objectReferenceValue = votingManager;
            vuiSo.FindProperty("audioManager").objectReferenceValue = audioManager;
            vuiSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // PauseMenu
        if (pauseMenu != null)
        {
            SerializedObject pmSo = new SerializedObject(pauseMenu);
            pmSo.FindProperty("gameManager").objectReferenceValue = gameManager;
            pmSo.FindProperty("settingsUI").objectReferenceValue = settingsUI;
            pmSo.FindProperty("audioManager").objectReferenceValue = audioManager;
            pmSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // SettingsUI
        if (settingsUI != null)
        {
            SerializedObject suiSo = new SerializedObject(settingsUI);
            suiSo.FindProperty("audioManager").objectReferenceValue = audioManager;
            suiSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // GameOverUI
        if (gameOverUI != null)
        {
            SerializedObject goSo = new SerializedObject(gameOverUI);
            goSo.FindProperty("gameManager").objectReferenceValue = gameManager;
            goSo.FindProperty("audioManager").objectReferenceValue = audioManager;
            goSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // RoleRevealUI
        if (roleRevealUI != null)
        {
            SerializedObject rrSo = new SerializedObject(roleRevealUI);
            rrSo.FindProperty("gameManager").objectReferenceValue = gameManager;
            rrSo.FindProperty("audioManager").objectReferenceValue = audioManager;
            rrSo.ApplyModifiedPropertiesWithoutUndo();
        }

        // CutsceneController
        if (cutsceneController != null)
        {
            SerializedObject ccSo = new SerializedObject(cutsceneController);
            ccSo.FindProperty("gameManager").objectReferenceValue = gameManager;
            ccSo.FindProperty("levelSettings").objectReferenceValue = levelSettings;
            ccSo.FindProperty("audioManager").objectReferenceValue = audioManager;
            ccSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.SaveScene(scene, Level1ScenePath);
    }

    private static void WireTaskScriptRefs(MonoBehaviour taskScript, GameManager gm, TaskManager tm)
    {
        if (taskScript == null)
        {
            return;
        }

        SerializedObject so = new SerializedObject(taskScript);
        so.FindProperty("gameManager").objectReferenceValue = gm;
        so.FindProperty("taskManager").objectReferenceValue = tm;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void UpdateBuildSettings()
    {
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(MainMenuScenePath, true),
            new EditorBuildSettingsScene(Level1ScenePath, true)
        };
        if (System.IO.File.Exists("Assets/Scenes/Level2.unity"))
        {
            scenes.Add(new EditorBuildSettingsScene("Assets/Scenes/Level2.unity", true));
        }
        if (System.IO.File.Exists("Assets/Scenes/Level3.unity"))
        {
            scenes.Add(new EditorBuildSettingsScene("Assets/Scenes/Level3.unity", true));
        }
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    #endregion

    #region Shared UI & Scene Helpers

    private static void CreateEventSystem()
    {
        GameObject esObj = new GameObject("EventSystem");
        EventSystem es = esObj.AddComponent<EventSystem>();
        es.sendNavigationEvents = false;
        esObj.AddComponent<StandaloneInputModule>();
    }

    private static AudioManager CreateAudioManager(LoadedAssets assets)
    {
        GameObject audioObj = new GameObject("AudioManager");
        AudioSource musicSource = audioObj.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;

        AudioSource sfxSource = audioObj.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.loop = false;

        AudioSource footstepSource = audioObj.AddComponent<AudioSource>();
        footstepSource.playOnAwake = false;
        footstepSource.loop = true;

        AudioManager am = audioObj.AddComponent<AudioManager>();
        SerializedObject so = new SerializedObject(am);
        so.FindProperty("musicSource").objectReferenceValue = musicSource;
        so.FindProperty("sfxSource").objectReferenceValue = sfxSource;
        so.FindProperty("footstepSource").objectReferenceValue = footstepSource;

        so.FindProperty("menuMusic").objectReferenceValue = assets.menuMusic;
        so.FindProperty("gameplayMusic").objectReferenceValue = assets.gameplayMusic;
        so.FindProperty("meetingMusic").objectReferenceValue = assets.meetingMusic;
        so.FindProperty("victoryMusic").objectReferenceValue = assets.victoryMusic;
        so.FindProperty("defeatMusic").objectReferenceValue = assets.defeatMusic;

        so.FindProperty("buttonClickSFX").objectReferenceValue = assets.buttonClickSFX;
        so.FindProperty("footstepSFX").objectReferenceValue = assets.footstepSFX;
        so.FindProperty("roleRevealSFX").objectReferenceValue = assets.roleRevealSFX;
        so.FindProperty("killSFX").objectReferenceValue = assets.killSFX;
        so.FindProperty("reviveSFX").objectReferenceValue = assets.reviveSFX;
        so.FindProperty("reportSFX").objectReferenceValue = assets.reportSFX;
        so.FindProperty("meetingAlarmSFX").objectReferenceValue = assets.meetingAlarmSFX;
        so.FindProperty("voteSFX").objectReferenceValue = assets.voteSFX;
        so.FindProperty("ejectionSFX").objectReferenceValue = assets.ejectionSFX;
        so.FindProperty("taskCompleteSFX").objectReferenceValue = assets.taskCompleteSFX;
        so.FindProperty("levelUnlockSFX").objectReferenceValue = assets.levelUnlockSFX;
        so.FindProperty("cutsceneTransitionSFX").objectReferenceValue = assets.cutsceneTransitionSFX;
        so.ApplyModifiedPropertiesWithoutUndo();

        return am;
    }

    private static SettingsUiRefs CreateSettingsPanel(GameObject parent, LoadedAssets assets, bool inMatchDefault)
    {
        GameObject panel = CreateUiChild(parent, "SettingsPanel", typeof(Image));
        StretchFull(panel.GetComponent<RectTransform>());
        Image settingsBackdrop = panel.GetComponent<Image>();
        settingsBackdrop.color = Hex("#000000", 0.65f);
        settingsBackdrop.raycastTarget = true;

        GameObject settingsBox = CreatePanelBox(panel, "SettingsBox", assets.panelSprite, Hex("#0F172A", 0.96f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 640f), new Vector2(0.5f, 0.5f));
        SettingsUI settingsUI = panel.AddComponent<SettingsUI>();

        CreateCenteredText(settingsBox, "SettingsTitle", "SETTINGS", 40f, assets.tmpFont, new Vector2(0f, 265f), new Vector2(400f, 52f));

        // Customization Section
        GameObject customSection = CreateUiChild(settingsBox, "CustomizationSection");
        RectTransform customRect = customSection.GetComponent<RectTransform>();
        customRect.anchoredPosition = new Vector2(0f, 80f);
        customRect.sizeDelta = new Vector2(760f, 280f);

        CreateCenteredText(customSection, "NameLabel", "Player Name:", 22f, assets.tmpFont, new Vector2(-240f, 100f), new Vector2(180f, 36f));
        TMP_InputField nameInput = CreateInputField(customSection, "NameInputField", "Enter name...", assets, new Vector2(0f, 100f), new Vector2(260f, 46f));

        GameObject previewObj = CreateUiChild(customSection, "CharacterPreviewImage", typeof(Image));
        RectTransform previewRect = previewObj.GetComponent<RectTransform>();
        previewRect.anchoredPosition = new Vector2(240f, 30f);
        previewRect.sizeDelta = new Vector2(96f, 96f);
        Image previewImg = previewObj.GetComponent<Image>();
        previewImg.sprite = assets.crewmateBody;
        previewImg.preserveAspect = true;

        for (int i = 0; i < ApprovedColorSpecs.Length; i++)
        {
            int col = i % 6;
            int row = i / 6;
            string colorName = ApprovedColorSpecs[i].name;
            Color colorVal = Hex(ApprovedColorSpecs[i].hex);
            Vector2 pos = new Vector2(-240f + col * 68f, 15f - row * 68f);

            Button colorBtn = CreateCenteredButton(customSection, $"Color_{colorName}_Button", "", assets, colorVal, pos, new Vector2(56f, 56f), out _);
            UnityEventTools.AddStringPersistentListener(colorBtn.onClick, settingsUI.SelectColorByName, colorName);
        }

        // Audio Section
        CreateCenteredText(settingsBox, "MusicLabel", "Music Volume:", 22f, assets.tmpFont, new Vector2(-240f, -95f), new Vector2(180f, 36f));
        Slider musicSlider = CreateSlider(settingsBox, "MusicSlider", assets, new Vector2(10f, -95f), new Vector2(280f, 28f), true);
        TMP_Text musicPercentText = CreateCenteredText(settingsBox, "MusicPercentText", "100%", 22f, assets.tmpFont, new Vector2(210f, -95f), new Vector2(90f, 36f));

        CreateCenteredText(settingsBox, "SFXLabel", "SFX Volume:", 22f, assets.tmpFont, new Vector2(-240f, -155f), new Vector2(180f, 36f));
        Slider sfxSlider = CreateSlider(settingsBox, "SFXSlider", assets, new Vector2(10f, -155f), new Vector2(280f, 28f), true);
        TMP_Text sfxPercentText = CreateCenteredText(settingsBox, "SFXPercentText", "100%", 22f, assets.tmpFont, new Vector2(210f, -155f), new Vector2(90f, 36f));

        UnityEventTools.AddPersistentListener(nameInput.onEndEdit, settingsUI.OnNameChanged);
        UnityEventTools.AddPersistentListener(musicSlider.onValueChanged, settingsUI.OnMusicVolumeChanged);
        UnityEventTools.AddPersistentListener(sfxSlider.onValueChanged, settingsUI.OnSFXVolumeChanged);

        Button backBtn = CreateCenteredButton(settingsBox, "SettingsBackButton", "Back", assets, Hex("#475569"), new Vector2(0f, -245f), new Vector2(220f, 54f), out _);

        if (inMatchDefault)
        {
            customSection.SetActive(false);
        }
        panel.SetActive(false);

        SerializedObject so = new SerializedObject(settingsUI);
        so.FindProperty("customizationSection").objectReferenceValue = customSection;
        so.FindProperty("nameInput").objectReferenceValue = nameInput;
        so.FindProperty("characterPreviewImage").objectReferenceValue = previewImg;
        so.FindProperty("musicSlider").objectReferenceValue = musicSlider;
        so.FindProperty("sfxSlider").objectReferenceValue = sfxSlider;
        so.FindProperty("musicPercentText").objectReferenceValue = musicPercentText;
        so.FindProperty("sfxPercentText").objectReferenceValue = sfxPercentText;
        so.ApplyModifiedPropertiesWithoutUndo();

        return new SettingsUiRefs
        {
            panel = panel,
            settingsUI = settingsUI,
            backButton = backBtn
        };
    }

    private static GameObject CreateCanvasRoot(string name)
    {
        GameObject canvasObj = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;

        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        return canvasObj;
    }

    private static GameObject CreateUiChild(GameObject parent, string name, params System.Type[] extraComponents)
    {
        System.Type[] types = new System.Type[extraComponents.Length + 1];
        types[0] = typeof(RectTransform);
        for (int i = 0; i < extraComponents.Length; i++)
        {
            types[i + 1] = extraComponents[i];
        }

        GameObject go = new GameObject(name, types);
        go.transform.SetParent(parent.transform, false);
        return go;
    }

    private static void StretchFull(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static GameObject CreatePanelBox(
        GameObject parent,
        string name,
        Sprite sprite,
        Color color,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        Vector2 pivot)
    {
        GameObject panel = CreateUiChild(parent, name, typeof(Image));
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = sizeDelta;

        Image img = panel.GetComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.color = color;
        return panel;
    }

    private static GameObject CreateCenteredModal(GameObject parent, string name, string title, Vector2 size, LoadedAssets assets, out Button closeBtn)
    {
        GameObject panel = CreatePanelBox(parent, name, assets.panelSprite, Hex("#0F172A", 0.96f),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size, new Vector2(0.5f, 0.5f));
        CreateAnchoredText(panel, "TitleText", title, 32f, TextAlignmentOptions.Center, assets.tmpFont, new Vector2(0f, -18f), new Vector2(size.x - 140f, 44f));
        closeBtn = CreateButton(panel, "CloseButton", "X", assets, Hex("#B91C1C"),
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14f, -14f), new Vector2(44f, 44f), new Vector2(1f, 1f), out _);
        return panel;
    }

    private static TMP_Text CreateTmpText(GameObject parent, string name, string text, float fontSize, TextAlignmentOptions alignment, TMP_FontAsset font)
    {
        GameObject go = CreateUiChild(parent, name);
        TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
        if (font != null)
        {
            tmp.font = font;
        }
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = alignment;
        tmp.color = Color.white;
        return tmp;
    }

    private static TMP_Text CreateCenteredText(GameObject parent, string name, string text, float fontSize, TMP_FontAsset font, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        TMP_Text tmp = CreateTmpText(parent, name, text, fontSize, TextAlignmentOptions.Center, font);
        RectTransform rect = tmp.rectTransform;
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = sizeDelta;
        return tmp;
    }

    private static TMP_Text CreateAnchoredText(
        GameObject parent,
        string name,
        string text,
        float fontSize,
        TextAlignmentOptions alignment,
        TMP_FontAsset font,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        Vector2? anchor = null,
        Vector2? pivot = null)
    {
        TMP_Text tmp = CreateTmpText(parent, name, text, fontSize, alignment, font);
        RectTransform rect = tmp.rectTransform;
        Vector2 a = anchor ?? new Vector2(0.5f, 1f);
        Vector2 p = pivot ?? new Vector2(0.5f, 1f);
        rect.anchorMin = a;
        rect.anchorMax = a;
        rect.pivot = p;
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = sizeDelta;
        return tmp;
    }

    private static Button CreateCenteredButton(GameObject parent, string name, string label, LoadedAssets assets, Color color, Vector2 anchoredPos, Vector2 sizeDelta, out TMP_Text labelText)
    {
        return CreateButton(parent, name, label, assets, color,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPos, sizeDelta, new Vector2(0.5f, 0.5f), out labelText);
    }

    private static Button CreateButton(
        GameObject parent,
        string name,
        string label,
        LoadedAssets assets,
        Color color,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        Vector2 pivot,
        out TMP_Text labelText)
    {
        GameObject btnObj = CreateUiChild(parent, name, typeof(Image), typeof(Button));
        RectTransform rect = btnObj.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = sizeDelta;

        Image img = btnObj.GetComponent<Image>();
        img.sprite = assets.panelSprite;
        img.type = Image.Type.Sliced;
        img.color = color;

        Button btn = btnObj.GetComponent<Button>();
        btn.targetGraphic = img;
        Navigation nav = btn.navigation;
        nav.mode = Navigation.Mode.None;
        btn.navigation = nav;

        labelText = CreateTmpText(btnObj, "Text", label, 22f, TextAlignmentOptions.Center, assets.tmpFont);
        StretchFull(labelText.rectTransform);
        return btn;
    }

    private static Slider CreateSlider(GameObject parent, string name, LoadedAssets assets, Vector2 anchoredPos, Vector2 sizeDelta, bool includeHandle)
    {
        GameObject sliderObj = CreateUiChild(parent, name, typeof(Slider));
        RectTransform sliderRect = sliderObj.GetComponent<RectTransform>();
        sliderRect.anchoredPosition = anchoredPos;
        sliderRect.sizeDelta = sizeDelta;

        GameObject bgObj = CreateUiChild(sliderObj, "Background", typeof(Image));
        StretchFull(bgObj.GetComponent<RectTransform>());
        Image bgImg = bgObj.GetComponent<Image>();
        bgImg.sprite = assets.panelSprite;
        bgImg.type = Image.Type.Sliced;
        bgImg.color = Hex("#334155");

        GameObject fillArea = CreateUiChild(sliderObj, "Fill Area");
        StretchFull(fillArea.GetComponent<RectTransform>());

        GameObject fillObj = CreateUiChild(fillArea, "Fill", typeof(Image));
        StretchFull(fillObj.GetComponent<RectTransform>());
        Image fillImg = fillObj.GetComponent<Image>();
        fillImg.sprite = assets.panelSprite;
        fillImg.type = Image.Type.Filled;
        fillImg.fillMethod = Image.FillMethod.Horizontal;
        fillImg.color = Hex("#22C55E");

        Slider slider = sliderObj.GetComponent<Slider>();
        slider.fillRect = fillObj.GetComponent<RectTransform>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;

        if (includeHandle)
        {
            GameObject handleArea = CreateUiChild(sliderObj, "Handle Slide Area");
            StretchFull(handleArea.GetComponent<RectTransform>());
            GameObject handleObj = CreateUiChild(handleArea, "Handle", typeof(Image));
            RectTransform handleRect = handleObj.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(24f, 24f);
            Image handleImg = handleObj.GetComponent<Image>();
            handleImg.sprite = assets.circleSprite;
            handleImg.color = Color.white;
            slider.handleRect = handleRect;
            slider.targetGraphic = handleImg;
        }

        return slider;
    }

    private static TMP_InputField CreateInputField(GameObject parent, string name, string placeholder, LoadedAssets assets, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        GameObject root = CreateUiChild(parent, name, typeof(Image), typeof(TMP_InputField));
        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = sizeDelta;

        Image bgImg = root.GetComponent<Image>();
        bgImg.sprite = assets.panelSprite;
        bgImg.type = Image.Type.Sliced;
        bgImg.color = Hex("#1E293B");

        GameObject textArea = CreateUiChild(root, "Text Area", typeof(RectMask2D));
        RectTransform textAreaRect = textArea.GetComponent<RectTransform>();
        StretchFull(textAreaRect);
        textAreaRect.offsetMin = new Vector2(10f, 6f);
        textAreaRect.offsetMax = new Vector2(-10f, -6f);

        TMP_Text placeholderText = CreateTmpText(textArea, "Placeholder", placeholder, 22f, TextAlignmentOptions.Left, assets.tmpFont);
        placeholderText.color = Hex("#64748B");
        StretchFull(placeholderText.rectTransform);

        TMP_Text inputText = CreateTmpText(textArea, "Text", "", 22f, TextAlignmentOptions.Left, assets.tmpFont);
        StretchFull(inputText.rectTransform);

        TMP_InputField inputField = root.GetComponent<TMP_InputField>();
        inputField.targetGraphic = bgImg;
        inputField.textViewport = textAreaRect;
        inputField.textComponent = inputText;
        inputField.placeholder = placeholderText;
        return inputField;
    }

    private static void SetObjectArray<T>(SerializedProperty arrayProp, T[] items) where T : Object
    {
        if (arrayProp == null)
        {
            return;
        }

        if (items == null)
        {
            arrayProp.arraySize = 0;
            return;
        }

        arrayProp.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
        {
            arrayProp.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
        }
    }

    private static Color Hex(string hex, float alpha = 1f)
    {
        if (ColorUtility.TryParseHtmlString(hex, out Color c))
        {
            c.a = alpha;
            return c;
        }
        return Color.white;
    }

    #endregion
}
