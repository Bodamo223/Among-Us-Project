using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>
/// Automated EditMode tests verifying deterministic T01-T13 rules and scene/prefab integrity.
/// </summary>
public class CoreGameplayTests
{
    private readonly List<GameObject> createdObjects = new List<GameObject>();

    [TearDown]
    public void TearDown()
    {
        for (int i = 0; i < createdObjects.Count; i++)
        {
            if (createdObjects[i] != null)
            {
                Object.DestroyImmediate(createdObjects[i]);
            }
        }
        createdObjects.Clear();
        Time.timeScale = 1f;
        GameConfiguration.ResetToDefaults();
    }

    private T CreateComponent<T>(string name) where T : Component
    {
        GameObject go = new GameObject(name);
        createdObjects.Add(go);
        return go.AddComponent<T>();
    }

    [Test]
    public void AC01_ValidConfigurationsPass_AndSixWithThreeRejected()
    {
        int[] playerCounts = { 6, 8, 10 };
        int[] impostorCounts = { 1, 2, 3 };

        for (int p = 0; p < playerCounts.Length; p++)
        {
            for (int i = 0; i < impostorCounts.Length; i++)
            {
                bool expected = !(playerCounts[p] == 6 && impostorCounts[i] == 3);
                Assert.AreEqual(expected, GameConfiguration.IsValidConfiguration(playerCounts[p], impostorCounts[i]));
            }
        }

        Assert.IsFalse(GameConfiguration.TrySetMatchConfiguration(1, 6, 3));
        Assert.IsTrue(GameConfiguration.TrySetMatchConfiguration(1, 8, 2));
        Assert.AreEqual(8, GameConfiguration.TotalPlayers);
        Assert.AreEqual(2, GameConfiguration.ImpostorCount);
    }

    [Test]
    public void AC02_RoleAssignerAssignsExactImpostorsAndOneDoctor()
    {
        RoleAssigner assigner = CreateComponent<RoleAssigner>("RoleAssigner");
        List<Character> roster = new List<Character>();

        for (int i = 0; i < 8; i++)
        {
            Character c = CreateComponent<Character>("Char_" + i);
            c.Initialize(i, "Player" + i, Color.white, "White", i == 0);
            roster.Add(c);
        }

        Assert.IsTrue(assigner.AssignRoles(roster, 2));

        int impostors = 0;
        int doctors = 0;
        int crewmates = 0;
        for (int i = 0; i < roster.Count; i++)
        {
            if (roster[i].Role == Role.Impostor) impostors++;
            else if (roster[i].Role == Role.Doctor) doctors++;
            else crewmates++;
        }

        Assert.AreEqual(2, impostors);
        Assert.AreEqual(1, doctors);
        Assert.AreEqual(5, crewmates);
    }

    [Test]
    public void AC06_AC07_TaskManagerPreventsDuplicateScore_AndExcludesDeadUnfinishedUntilRevived()
    {
        GameManager gm = CreateComponent<GameManager>("GameManager");
        ScoreManager sm = CreateComponent<ScoreManager>("ScoreManager");
        WinConditionManager wm = CreateComponent<WinConditionManager>("WinConditionManager");
        LevelSettings ls = CreateComponent<LevelSettings>("LevelSettings");
        GameObject hallGo = new GameObject("Hall");
        createdObjects.Add(hallGo);
        Transform hall = hallGo.transform;
        Transform[] spawns = new Transform[] { hall };
        SetPrivateField(ls, "levelNumber", 1);
        SetPrivateField(ls, "levelName", "TestLevel");
        SetPrivateField(ls, "centralHallPoint", hall);
        SetPrivateField(ls, "spawnPoints", spawns);
        TaskManager tm = CreateComponent<TaskManager>("TaskManager");

        SetPrivateField(gm, "levelSettings", ls);
        SetPrivateField(gm, "scoreManager", sm);
        SetPrivateField(gm, "winConditionManager", wm);
        SetPrivateField(tm, "gameManager", gm);

        List<Character> roster = new List<Character>();
        Character humanCrew = CreateComponent<Character>("HumanCrew");
        humanCrew.Initialize(0, "Human", Color.red, "Red", true);
        humanCrew.AssignRole(Role.Crewmate);
        roster.Add(humanCrew);

        Character botImp = CreateComponent<Character>("BotImp");
        botImp.Initialize(1, "Imp", Color.blue, "Blue", false);
        botImp.AssignRole(Role.Impostor);
        roster.Add(botImp);

        gm.InitializeMatch(roster);
        gm.BeginGameplay();

        tm.AssignTasks(roster, 4);
        tm.CalculateProgress(roster, out int completed, out int required);
        Assert.AreEqual(0, completed);
        Assert.AreEqual(4, required);

        // Towel points awarded once per towel index
        Assert.IsTrue(tm.TryCollectTowel(humanCrew, 0));
        Assert.IsFalse(tm.TryCollectTowel(humanCrew, 0));
        Assert.AreEqual(GameConstants.ScoreTowel, sm.Score);

        // Complete task once
        Assert.IsTrue(tm.CompleteTask(humanCrew, TaskType.Wiring));
        Assert.IsFalse(tm.CompleteTask(humanCrew, TaskType.Wiring));
        Assert.AreEqual(GameConstants.ScoreTowel + GameConstants.ScoreTaskComplete, sm.Score);

        // Dead unfinished tasks excluded, completed kept
        humanCrew.MarkKilled();
        tm.CalculateProgress(roster, out completed, out required);
        Assert.AreEqual(1, completed);
        Assert.AreEqual(1, required);

        // Revive restores unfinished tasks
        humanCrew.Revive(Vector3.zero);
        tm.CalculateProgress(roster, out completed, out required);
        Assert.AreEqual(1, completed);
        Assert.AreEqual(4, required);
    }

    [Test]
    public void AC09_VotingManagerHandlesUniqueTieSkipAndZeroVotes()
    {
        VotingManager vm = CreateComponent<VotingManager>("VotingManager");
        List<Character> roster = new List<Character>();
        for (int i = 0; i < 4; i++)
        {
            Character c = CreateComponent<Character>("V_" + i);
            c.Initialize(i, "V" + i, Color.white, "White", i == 0);
            roster.Add(c);
        }

        // Zero votes -> no ejection
        vm.StartVoting(roster);
        vm.TallyVotes(out int ejected, out bool tie, out bool skipped);
        Assert.AreEqual(GameConstants.SkipVoteId, ejected);
        Assert.IsFalse(tie);
        Assert.IsFalse(skipped);

        // Self vote & duplicate vote rejected
        Assert.IsFalse(vm.TryVote(0, 0, roster));
        Assert.IsTrue(vm.TryVote(0, 1, roster));
        Assert.IsFalse(vm.TryVote(0, 2, roster));
        Assert.IsTrue(vm.TryVote(1, 2, roster));
        vm.TallyVotes(out ejected, out tie, out skipped);
        Assert.IsTrue(tie);
        Assert.AreEqual(GameConstants.SkipVoteId, ejected);

        // Skip wins
        vm.StartVoting(roster);
        Assert.IsTrue(vm.TryVote(0, GameConstants.SkipVoteId, roster));
        Assert.IsTrue(vm.TryVote(1, GameConstants.SkipVoteId, roster));
        Assert.IsTrue(vm.TryVote(2, 1, roster));
        vm.TallyVotes(out ejected, out tie, out skipped);
        Assert.IsTrue(skipped);
        Assert.AreEqual(GameConstants.SkipVoteId, ejected);
    }

    [Test]
    public void AC10_WinConditionsAndZeroTasksAndSingleVictoryBonus()
    {
        WinConditionManager wm = CreateComponent<WinConditionManager>("WinConditionManager");
        Assert.AreEqual(0f, wm.CalculateTaskProgressPercent(0, 0));
        Assert.IsFalse(wm.EvaluateWinner(new List<Character>(), 0, 0, out _));

        Character crew = CreateComponent<Character>("Crew");
        crew.Initialize(0, "Crew", Color.red, "Red", true);
        crew.AssignRole(Role.Crewmate);

        Character imp = CreateComponent<Character>("Imp");
        imp.Initialize(1, "Imp", Color.blue, "Blue", false);
        imp.AssignRole(Role.Impostor);

        List<Character> roster = new List<Character> { crew, imp };

        // Last crewmate dead -> Impostors win even if tasks >= required
        crew.MarkKilled();
        Assert.IsTrue(wm.EvaluateWinner(roster, 4, 4, out Team winner));
        Assert.AreEqual(Team.Impostors, winner);

        // ScoreManager awards +500 once
        ScoreManager sm = CreateComponent<ScoreManager>("ScoreManager");
        sm.ResetScore();
        sm.AwardVictoryBonusOnce();
        sm.AwardVictoryBonusOnce();
        Assert.AreEqual(GameConstants.ScoreWin, sm.Score);
    }

    [Test]
    public void AC12_LevelManagerUnlocksOnlyOnVictoryAndClamps()
    {
        int prev = LevelManager.GetHighestUnlockedLevel();
        try
        {
            LevelManager.ResetAllProgress();
            Assert.IsTrue(LevelManager.IsLevelUnlocked(1));
            Assert.IsFalse(LevelManager.IsLevelUnlocked(2));
            LevelManager.UnlockNextLevelOnVictory(1);
            Assert.IsTrue(LevelManager.IsLevelUnlocked(2));
            LevelManager.UnlockNextLevelOnVictory(2);
            LevelManager.UnlockNextLevelOnVictory(3);
            Assert.AreEqual(3, LevelManager.GetHighestUnlockedLevel());
        }
        finally
        {
            PlayerPrefs.SetInt(LevelManager.HighestUnlockedLevelKey, prev);
            PlayerPrefs.Save();
        }
    }

    [Test]
    public void Scenes_AllFourScenesRegisteredAndValidWithoutMissingScripts()
    {
        UnityEditor.EditorBuildSettingsScene[] buildScenes = UnityEditor.EditorBuildSettings.scenes;
        Assert.AreEqual(4, buildScenes.Length, "Expected 4 scenes in EditorBuildSettings.");
        Assert.AreEqual("Assets/Scenes/MainMenu.unity", buildScenes[0].path);
        Assert.AreEqual("Assets/Scenes/Level1.unity", buildScenes[1].path);
        Assert.AreEqual("Assets/Scenes/Level2.unity", buildScenes[2].path);
        Assert.AreEqual("Assets/Scenes/Level3.unity", buildScenes[3].path);
        for (int i = 0; i < buildScenes.Length; i++)
        {
            Assert.IsTrue(buildScenes[i].enabled, "Scene not enabled: " + buildScenes[i].path);
        }

        Scene menu = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
        Assert.IsTrue(menu.IsValid());
        AssertNoMissingScripts(menu);
        Assert.IsNotNull(Object.FindObjectOfType<MainMenu>(true));
        Assert.IsNotNull(Object.FindObjectOfType<LevelSelectionUI>(true));
        Assert.IsNotNull(Object.FindObjectOfType<SettingsUI>(true));

        VerifyLevelScene("Assets/Scenes/Level1.unity", 1, "The Spaceship", 3f, 30f, 2, 4);
        VerifyLevelScene("Assets/Scenes/Level2.unity", 2, "The Space Station", 3.5f, 25f, 3, 5);
        VerifyLevelScene("Assets/Scenes/Level3.unity", 3, "The Alien Base", 4f, 20f, 4, 6);
    }

    private static void VerifyLevelScene(
        string scenePath,
        int expectedLevel,
        string expectedName,
        float expectedSpeed,
        float expectedCooldown,
        int expectedTasks,
        int expectedRooms)
    {
        Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        Assert.IsTrue(scene.IsValid(), "Invalid scene: " + scenePath);
        AssertNoMissingScripts(scene);

        LevelSettings ls = Object.FindObjectOfType<LevelSettings>();
        Assert.IsNotNull(ls, "Missing LevelSettings in " + scenePath);
        Assert.IsTrue(ls.ValidateSettings(), "LevelSettings.ValidateSettings() failed in " + scenePath);
        Assert.AreEqual(expectedLevel, ls.LevelNumber);
        Assert.AreEqual(expectedName, ls.LevelName);
        Assert.AreEqual(expectedSpeed, ls.BotMoveSpeed, 0.01f);
        Assert.AreEqual(expectedCooldown, ls.KillCooldown, 0.01f);
        Assert.AreEqual(expectedTasks, ls.TasksPerCrewmate);
        Assert.AreEqual(expectedRooms, ls.RoomCount);

        Assert.IsNotNull(Object.FindObjectOfType<GameManager>(), "Missing GameManager in " + scenePath);
        Assert.IsNotNull(Object.FindObjectOfType<MatchBootstrap>(), "Missing MatchBootstrap in " + scenePath);
        Assert.IsNotNull(Object.FindObjectOfType<CameraFollow>(), "Missing CameraFollow in " + scenePath);
        Assert.IsNotNull(Object.FindObjectOfType<EmergencyButton>(), "Missing EmergencyButton in " + scenePath);
        Assert.AreEqual(4, Object.FindObjectsOfType<TaskLocation>().Length, "Expected 4 TaskLocations in " + scenePath);
        Assert.GreaterOrEqual(Object.FindObjectsOfType<Waypoint>().Length, expectedRooms + 1, "Missing Waypoints in " + scenePath);
    }

    [Test]
    public void Regression_AnimationClips_HaveNoRootPositionOrScaleCurves()
    {
        string[] clipPaths =
        {
            "Assets/Animations/CharacterIdle.anim",
            "Assets/Animations/CharacterWalk.anim"
        };

        for (int i = 0; i < clipPaths.Length; i++)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPaths[i]);
            Assert.IsNotNull(clip, "Missing animation clip: " + clipPaths[i]);

            EditorCurveBinding[] bindings = AnimationUtility.GetCurveBindings(clip);
            Assert.Greater(bindings.Length, 0, "Expected animation curves in " + clipPaths[i]);

            for (int b = 0; b < bindings.Length; b++)
            {
                Assert.IsFalse(string.IsNullOrEmpty(bindings[b].path),
                    clipPaths[i] + " must not animate root path \"\" (" + bindings[b].propertyName + ")");
                Assert.IsTrue(bindings[b].path == "Body" || bindings[b].path == "Visor",
                    "Unexpected curve path '" + bindings[b].path + "' in " + clipPaths[i]);
            }
        }
    }

    [Test]
    public void Regression_PrefabsAndPanelSprite_HaveApprovedSortingAndNineSlice()
    {
        string[] charPrefabPaths =
        {
            "Assets/Prefabs/Characters/HumanPlayer.prefab",
            "Assets/Prefabs/Characters/BotPlayer.prefab"
        };

        for (int i = 0; i < charPrefabPaths.Length; i++)
        {
            GameObject charPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(charPrefabPaths[i]);
            Assert.IsNotNull(charPrefab, "Missing prefab: " + charPrefabPaths[i]);

            SpriteRenderer bodySr = charPrefab.transform.Find("Body")?.GetComponent<SpriteRenderer>();
            SpriteRenderer visorSr = charPrefab.transform.Find("Visor")?.GetComponent<SpriteRenderer>();
            Canvas nameCanvas = charPrefab.transform.Find("NameCanvas")?.GetComponent<Canvas>();

            Assert.IsNotNull(bodySr);
            Assert.IsNotNull(visorSr);
            Assert.IsNotNull(nameCanvas);
            Assert.AreEqual(3, bodySr.sortingOrder);
            Assert.AreEqual(4, visorSr.sortingOrder);
            Assert.AreEqual(10, nameCanvas.sortingOrder);
        }

        GameObject deadBodyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Gameplay/DeadBody.prefab");
        Assert.IsNotNull(deadBodyPrefab, "Missing DeadBody.prefab");
        SpriteRenderer deadSr = deadBodyPrefab.GetComponent<SpriteRenderer>();
        Assert.IsNotNull(deadSr);
        Assert.AreEqual(2, deadSr.sortingOrder);

        Sprite panelSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/PanelSprite.png");
        Assert.IsNotNull(panelSprite, "Missing Assets/Art/UI/PanelSprite.png");
        Assert.AreEqual(new Vector4(8f, 8f, 8f, 8f), panelSprite.border, "PanelSprite must have 9-slice border (8,8,8,8)");
    }

    [Test]
    public void Regression_Scenes_DisableEventSystemNavigationAndWireAudioManager()
    {
        Scene menuScene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
        Assert.IsTrue(menuScene.IsValid());
        EventSystem menuEs = Object.FindObjectOfType<EventSystem>();
        Assert.IsNotNull(menuEs);
        Assert.IsFalse(menuEs.sendNavigationEvents, "MainMenu EventSystem.sendNavigationEvents must be false");
        AssertFieldNotNull(Object.FindObjectOfType<MainMenu>(true), "audioManager", "MainMenu");
        AssertFieldNotNull(Object.FindObjectOfType<SettingsUI>(true), "audioManager", "MainMenu SettingsUI");

        string[] levelPaths =
        {
            "Assets/Scenes/Level1.unity",
            "Assets/Scenes/Level2.unity",
            "Assets/Scenes/Level3.unity"
        };

        for (int i = 0; i < levelPaths.Length; i++)
        {
            Scene levelScene = EditorSceneManager.OpenScene(levelPaths[i], OpenSceneMode.Single);
            Assert.IsTrue(levelScene.IsValid());

            EventSystem es = Object.FindObjectOfType<EventSystem>();
            Assert.IsNotNull(es, "Missing EventSystem in " + levelPaths[i]);
            Assert.IsFalse(es.sendNavigationEvents, "sendNavigationEvents must be false in " + levelPaths[i]);

            AssertFieldNotNull(Object.FindObjectOfType<KillSystem>(true), "audioManager", levelPaths[i] + " KillSystem");
            AssertFieldNotNull(Object.FindObjectOfType<ReviveSystem>(true), "audioManager", levelPaths[i] + " ReviveSystem");
            AssertFieldNotNull(Object.FindObjectOfType<MeetingManager>(true), "audioManager", levelPaths[i] + " MeetingManager");
            AssertFieldNotNull(Object.FindObjectOfType<TaskManager>(true), "audioManager", levelPaths[i] + " TaskManager");
            AssertFieldNotNull(Object.FindObjectOfType<SettingsUI>(true), "audioManager", levelPaths[i] + " SettingsUI");
        }
    }

    [Test]
    public void Regression_CharacterSetFacingLeft_FlipsBodyAndVisor()
    {
        GameObject root = new GameObject("FaceTestChar");
        createdObjects.Add(root);
        SpriteRenderer bodySr = new GameObject("Body").AddComponent<SpriteRenderer>();
        SpriteRenderer visorSr = new GameObject("Visor").AddComponent<SpriteRenderer>();
        bodySr.transform.SetParent(root.transform);
        visorSr.transform.SetParent(root.transform);

        Character ch = root.AddComponent<Character>();
        SetPrivateField(ch, "bodyRenderer", bodySr);
        SetPrivateField(ch, "visorRenderer", visorSr);

        ch.SetFacingLeft(true);
        Assert.IsTrue(bodySr.flipX);
        Assert.IsTrue(visorSr.flipX);

        ch.SetFacingLeft(false);
        Assert.IsFalse(bodySr.flipX);
        Assert.IsFalse(visorSr.flipX);
    }

    [Test]
    public void Regression_TaskManagerNullPanelGuard_AndKillClosesHumanTaskPanel()
    {
        LevelSettings ls = CreateComponent<LevelSettings>("LS_Reg");
        GameObject hallGo = new GameObject("Hall_Reg");
        createdObjects.Add(hallGo);
        Transform hall = hallGo.transform;
        SetPrivateField(ls, "levelNumber", 1);
        SetPrivateField(ls, "levelName", "TestLevel");
        SetPrivateField(ls, "centralHallPoint", hall);
        SetPrivateField(ls, "spawnPoints", new Transform[] { hall });
        ScoreManager sm = CreateComponent<ScoreManager>("SM_Reg");
        WinConditionManager wm = CreateComponent<WinConditionManager>("WM_Reg");
        GameManager gm = CreateComponent<GameManager>("GM_Reg");
        TaskManager tm = CreateComponent<TaskManager>("TM_Reg");
        KillSystem ks = CreateComponent<KillSystem>("KS_Reg");

        SetPrivateField(gm, "levelSettings", ls);
        SetPrivateField(gm, "scoreManager", sm);
        SetPrivateField(gm, "winConditionManager", wm);
        SetPrivateField(tm, "gameManager", gm);
        SetPrivateField(ks, "gameManager", gm);
        SetPrivateField(ks, "taskManager", tm);

        Character humanCrew = CreateComponent<Character>("HumanCrew");
        humanCrew.Initialize(0, "Human", Color.green, "Green", true);
        humanCrew.AssignRole(Role.Crewmate);
        humanCrew.transform.position = Vector3.zero;

        Character imp = CreateComponent<Character>("Imp");
        imp.Initialize(1, "Imp", Color.red, "Red", false);
        imp.AssignRole(Role.Impostor);
        imp.transform.position = new Vector3(0.5f, 0f, 0f);
        imp.SetKillCooldown(0f);

        List<Character> roster = new List<Character> { humanCrew, imp };
        gm.InitializeMatch(roster);
        gm.BeginGameplay();
        imp.SetKillCooldown(0f);
        tm.AssignTasks(roster, 4);

        TaskLocation loc = CreateComponent<TaskLocation>("TaskLoc_Wiring");
        SetPrivateField(loc, "taskType", TaskType.Wiring);
        loc.transform.position = Vector3.zero;

        // Null panel guard: wiringPanel is null -> TryOpenTask returns false cleanly
        Assert.IsFalse(tm.TryOpenTask(humanCrew, loc));
        Assert.IsFalse(tm.HasOpenTaskPanel);

        // With panel wired -> opens, then KillSystem.TryKill closes active human task panel
        GameObject wiringPanel = new GameObject("WiringPanel");
        createdObjects.Add(wiringPanel);
        wiringPanel.SetActive(false);
        SetPrivateField(tm, "wiringPanel", wiringPanel);

        Assert.IsTrue(tm.TryOpenTask(humanCrew, loc));
        Assert.IsTrue(tm.HasOpenTaskPanel);
        Assert.IsTrue(wiringPanel.activeSelf);

        Assert.IsTrue(ks.TryKill(imp));
        Assert.IsFalse(humanCrew.IsAlive);
        Assert.IsFalse(tm.HasOpenTaskPanel);
        Assert.IsFalse(wiringPanel.activeSelf);
    }

    private static void AssertFieldNotNull(object target, string fieldName, string context)
    {
        Assert.IsNotNull(target, "Missing component for " + context);
        var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        Assert.IsNotNull(field, "Missing field " + fieldName + " on " + context);
        Assert.IsNotNull(field.GetValue(target) as Object, "Unassigned " + fieldName + " on " + context);
    }

    private static void AssertNoMissingScripts(Scene scene)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            Transform[] all = roots[i].GetComponentsInChildren<Transform>(true);
            for (int j = 0; j < all.Length; j++)
            {
                int missing = UnityEditor.GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(all[j].gameObject);
                Assert.AreEqual(0, missing, "Missing script on " + all[j].name + " in " + scene.path);
            }
        }
    }

    private static void SetPrivateField(object target, string fieldName, object value)
    {
        var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        Assert.IsNotNull(field, "Missing field " + fieldName);
        field.SetValue(target, value);
    }
}
