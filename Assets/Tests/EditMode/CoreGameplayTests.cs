using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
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
    public void Scenes_MainMenuAndLevel1ExistWithValidSettings()
    {
        Scene menu = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
        Assert.IsTrue(menu.IsValid());
        Assert.IsNotNull(Object.FindObjectOfType<MainMenu>(true));
        Assert.IsNotNull(Object.FindObjectOfType<LevelSelectionUI>(true));
        Assert.IsNotNull(Object.FindObjectOfType<SettingsUI>(true));

        Scene lvl1 = EditorSceneManager.OpenScene("Assets/Scenes/Level1.unity", OpenSceneMode.Single);
        Assert.IsTrue(lvl1.IsValid());
        LevelSettings ls = Object.FindObjectOfType<LevelSettings>();
        Assert.IsNotNull(ls);
        Assert.IsTrue(ls.ValidateSettings());
        Assert.IsNotNull(Object.FindObjectOfType<GameManager>());
        Assert.IsNotNull(Object.FindObjectOfType<MatchBootstrap>());
    }

    private static void SetPrivateField(object target, string fieldName, object value)
    {
        var field = target.GetType().GetField(fieldName, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        Assert.IsNotNull(field, "Missing field " + fieldName);
        field.SetValue(target, value);
    }
}
