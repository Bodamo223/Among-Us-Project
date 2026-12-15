using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>
/// Actual PlayMode runtime tests across Level1, Level2, and Level3 verifying:
/// match initialization, natural Intro->Playing transition, human movement,
/// bot movement, HUD visibility & role elements, and horizontal name rendering.
/// </summary>
public class RuntimePlayModeTests
{
    [TearDown]
    public void TearDown()
    {
        Time.timeScale = 1f;
        GameConfiguration.ResetToDefaults();
    }

    [UnityTest]
    public IEnumerator Level1_EndToEndRuntimeFlow_PassesAllChecks()
    {
        yield return VerifyLevelRuntimeFlow(1, "Level1");
    }

    [UnityTest]
    public IEnumerator Level2_EndToEndRuntimeFlow_PassesAllChecks()
    {
        yield return VerifyLevelRuntimeFlow(2, "Level2");
    }

    [UnityTest]
    public IEnumerator Level3_EndToEndRuntimeFlow_PassesAllChecks()
    {
        yield return VerifyLevelRuntimeFlow(3, "Level3");
    }

    private static IEnumerator VerifyLevelRuntimeFlow(int levelNumber, string sceneName)
    {
        Assert.IsTrue(GameConfiguration.TrySetMatchConfiguration(levelNumber, 6, 1));
        AsyncOperation loadOp = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        while (!loadOp.isDone)
        {
            yield return null;
        }

        // Wait one frame for MatchBootstrap.Start()
        yield return null;

        GameManager gm = Object.FindObjectOfType<GameManager>();
        Assert.IsNotNull(gm, "GameManager missing in " + sceneName);
        Assert.IsTrue(gm.IsMatchInitialized, "Match not initialized in " + sceneName);
        Assert.AreEqual(GameState.Intro, gm.State, "Expected GameState.Intro on match start in " + sceneName + " (actual: " + gm.State + ")");
        Assert.AreEqual(1f, Time.timeScale, 0.001f, "Time.timeScale should be 1f in " + sceneName);
        Assert.AreEqual(6, gm.Characters.Count, "Expected 6 spawned characters in " + sceneName);
        Assert.IsNotNull(gm.HumanPlayer, "HumanPlayer missing in " + sceneName);
        Assert.Greater(gm.RequiredTasks, 0, "RequiredTasks should be > 0 after MatchBootstrap in " + sceneName);

        CutsceneController cutscene = Object.FindObjectOfType<CutsceneController>(true);
        Assert.IsNotNull(cutscene, "CutsceneController missing in " + sceneName);
        Assert.IsTrue(cutscene.gameObject.activeInHierarchy, "CutsceneController GameObject must stay active.");
        Assert.IsTrue(cutscene.IsPlaying, "Cutscene should be playing during Intro in " + sceneName);

        // Verify character spawning and horizontal non-wrapping name labels
        HashSet<int> ids = new HashSet<int>();
        HashSet<string> names = new HashSet<string>();
        HashSet<string> colorNames = new HashSet<string>();
        for (int i = 0; i < gm.Characters.Count; i++)
        {
            Character c = gm.Characters[i];
            Assert.IsNotNull(c);
            Assert.IsTrue(ids.Add(c.Id), "Duplicate Character Id");
            Assert.IsTrue(names.Add(c.DisplayName.ToLowerInvariant()), "Duplicate Character DisplayName");
            Assert.IsTrue(colorNames.Add(c.BodyColorName), "Duplicate Character BodyColorName");

            TMP_Text label = GetPrivateField<TMP_Text>(c, "nameLabel");
            Assert.IsNotNull(label, "Missing nameLabel on " + c.DisplayName);
            Assert.AreEqual(c.DisplayName, label.text);
            Assert.IsFalse(label.enableWordWrapping, "Name label must not wrap vertically on " + c.DisplayName);
            Assert.AreEqual(TextAlignmentOptions.Center, label.alignment);

            RectTransform canvasRect = label.transform.parent.GetComponent<RectTransform>();
            Assert.IsNotNull(canvasRect);
            Assert.GreaterOrEqual(canvasRect.sizeDelta.x, 200f, "NameCanvas width too narrow for horizontal text");
        }

        // Wait naturally for 3s Cutscene + 2s RoleReveal -> Playing (no bypassing GameState!)
        float timeout = 7.5f;
        float waited = 0f;
        while (gm.State == GameState.Intro && waited < timeout)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }

        Assert.AreEqual(GameState.Playing, gm.State, "GameManager did not transition to GameState.Playing in " + sceneName);
        Assert.AreEqual(1f, Time.timeScale, 0.001f);

        // Give HUD one Update frame in Playing
        yield return null;

        // Verify GameplayUI & HUD visibility + role-specific elements
        GameplayUI hud = Object.FindObjectOfType<GameplayUI>(true);
        Assert.IsNotNull(hud, "GameplayUI missing in " + sceneName);
        Assert.IsTrue(hud.gameObject.activeInHierarchy, "GameplayUI GameObject must stay active.");

        GameObject hudRoot = GetPrivateField<GameObject>(hud, "hudRoot");
        Assert.IsNotNull(hudRoot);
        Assert.IsTrue(hudRoot.activeInHierarchy, "HUDPanel (hudRoot) must be visible in Playing state in " + sceneName);

        TMP_Text healthText = GetPrivateField<TMP_Text>(hud, "healthText");
        TMP_Text scoreText = GetPrivateField<TMP_Text>(hud, "scoreText");
        TMP_Text roleText = GetPrivateField<TMP_Text>(hud, "roleText");
        TMP_Text progressText = GetPrivateField<TMP_Text>(hud, "taskProgressText");
        TMP_Text taskListText = GetPrivateField<TMP_Text>(hud, "taskListText");
        Button killBtn = GetPrivateField<Button>(hud, "killButton");
        Button reviveBtn = GetPrivateField<Button>(hud, "reviveButton");

        Assert.IsTrue(healthText.text.Contains("100%"), "Health HUD should show 100%");
        Assert.IsFalse(string.IsNullOrEmpty(scoreText.text));
        Assert.IsFalse(string.IsNullOrEmpty(roleText.text));
        Assert.IsFalse(string.IsNullOrEmpty(progressText.text));
        Assert.IsFalse(string.IsNullOrEmpty(taskListText.text));
        Assert.AreEqual(gm.HumanPlayer.Role == Role.Impostor, killBtn.gameObject.activeSelf, "Kill button visibility mismatch");
        Assert.AreEqual(gm.HumanPlayer.Role == Role.Doctor, reviveBtn.gameObject.activeSelf, "Revive button visibility mismatch");

        // Verify Human Player Controller & Physics configuration + Animator non-teleportation
        PlayerController player = gm.HumanPlayer.GetComponent<PlayerController>();
        Assert.IsNotNull(player);
        Assert.IsTrue(player.CanMove(), "PlayerController.CanMove() should be true in Playing state in " + sceneName);

        Rigidbody2D playerRb = gm.HumanPlayer.GetComponent<Rigidbody2D>();
        Assert.IsNotNull(playerRb);
        Assert.AreEqual(RigidbodyType2D.Dynamic, playerRb.bodyType);
        Assert.AreEqual(0f, playerRb.gravityScale, 0.001f);
        Assert.IsTrue(playerRb.freezeRotation);

        // Verify CameraFollow tracks the HumanPlayer and EventSystem navigation is disabled
        CameraFollow camFollow = Object.FindObjectOfType<CameraFollow>();
        Assert.IsNotNull(camFollow, "CameraFollow missing in " + sceneName);
        UnityEngine.EventSystems.EventSystem es = Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>();
        Assert.IsNotNull(es, "EventSystem missing in " + sceneName);
        Assert.IsFalse(es.sendNavigationEvents, "EventSystem.sendNavigationEvents must be false to prevent UI stealing WASD/Arrows");

        // Verify Animator does not pin/teleport character root transform to (0,0) when moving
        Animator anim = gm.HumanPlayer.GetComponent<Animator>();
        Assert.IsNotNull(anim);
        gm.HumanPlayer.transform.position = new Vector3(2.5f, 1.5f, 0f);
        anim.SetBool("IsMoving", true);
        yield return new WaitForSeconds(0.15f);
        Assert.Greater(Vector3.Distance(gm.HumanPlayer.transform.position, Vector3.zero), 1.0f,
            "Animator teleported/pinned HumanPlayer back toward origin in " + sceneName);
        anim.SetBool("IsMoving", false);

        // Verify SetFacingLeft flips both Body and Visor symmetrically
        gm.HumanPlayer.SetFacingLeft(true);
        SpriteRenderer[] srs = gm.HumanPlayer.GetComponentsInChildren<SpriteRenderer>(true);
        for (int i = 0; i < srs.Length; i++)
        {
            Assert.IsTrue(srs[i].flipX, "Renderer " + srs[i].name + " did not flipX=true");
        }
        gm.HumanPlayer.SetFacingLeft(false);

        // Verify CanMove() stops during Pause and resumes after
        gm.SetPaused(true);
        Assert.IsFalse(player.CanMove(), "Player must not move while paused");
        gm.SetPaused(false);
        Assert.IsTrue(player.CanMove(), "Player must resume movement after unpause");

        // Record bot positions and wait up to 4s for bots to finish 1-3s idle and move
        List<Character> bots = new List<Character>();
        List<Vector3> botStartPositions = new List<Vector3>();
        for (int i = 0; i < gm.Characters.Count; i++)
        {
            if (!gm.Characters[i].IsHuman)
            {
                bots.Add(gm.Characters[i]);
                botStartPositions.Add(gm.Characters[i].transform.position);
            }
        }

        float botWait = 0f;
        int movedBots = 0;
        while (botWait < 4.5f)
        {
            movedBots = 0;
            for (int i = 0; i < bots.Count; i++)
            {
                if (Vector3.Distance(botStartPositions[i], bots[i].transform.position) > 0.25f)
                {
                    movedBots++;
                }
            }
            if (movedBots >= 3)
            {
                break;
            }
            botWait += Time.deltaTime;
            yield return null;
        }

        Assert.GreaterOrEqual(movedBots, 1, "Bots remained stationary in " + sceneName);
    }

    private static T GetPrivateField<T>(object target, string fieldName) where T : class
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(field, "Missing field " + fieldName);
        return field.GetValue(target) as T;
    }
}
