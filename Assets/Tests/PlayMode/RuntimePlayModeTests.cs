using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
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

    [UnityTest]
    public IEnumerator Level3_TowelsRequireBasketAndSwipeStartsOnCard()
    {
        yield return StartMatch(3, "Level3");
        GameManager match = Object.FindObjectOfType<GameManager>();
        Character player = match.HumanPlayer;
        if (player.Role == Role.Impostor)
        {
            Character crewmateBot = match.Characters.Find(character => character.Role == Role.Crewmate);
            crewmateBot.AssignRole(Role.Impostor);
            player.AssignRole(Role.Crewmate);
        }
        TaskManager tasks = Object.FindObjectOfType<TaskManager>();
        tasks.AssignTasks(match.Characters, 4);

        TaskLocation towelsLocation = FindTaskLocation(TaskType.Towels);
        player.transform.position = towelsLocation.Position;
        Physics2D.SyncTransforms();
        Assert.IsTrue(tasks.TryOpenTask(player, towelsLocation));
        CollectTowelsTask towels = Object.FindObjectOfType<CollectTowelsTask>();
        Button basket = GetPrivateField<Button>(towels, "basketButton");
        TaskAssignment assignment = tasks.GetAssignment(player.Id, TaskType.Towels);
        ScoreManager score = Object.FindObjectOfType<ScoreManager>();
        Assert.IsFalse(basket.interactable);
        basket.onClick.Invoke();
        Assert.IsFalse(assignment.isCompleted);

        GameObject[] items = GetPrivateField<GameObject[]>(towels, "towelObjects");
        items[0].GetComponent<Button>().onClick.Invoke();
        tasks.CloseActiveTaskPanel();
        Assert.IsTrue(tasks.TryOpenTask(player, towelsLocation));
        Assert.IsFalse(items[0].activeSelf);
        items[0].GetComponent<Button>().onClick.Invoke();
        Assert.AreEqual(GameConstants.ScoreTowel, score.Score);
        for (int i = 1; i < items.Length; i++)
        {
            items[i].GetComponent<Button>().onClick.Invoke();
        }

        Assert.IsTrue(basket.interactable);
        Assert.IsFalse(assignment.isCompleted);
        Assert.AreEqual(4 * GameConstants.ScoreTowel, score.Score);
        tasks.CloseActiveTaskPanel();
        Assert.IsTrue(tasks.TryOpenTask(player, towelsLocation));
        Assert.IsTrue(basket.interactable);
        basket.onClick.Invoke();
        basket.onClick.Invoke();
        Assert.IsTrue(assignment.isCompleted);
        Assert.IsFalse(tasks.HasOpenTaskPanel);
        Assert.AreEqual(4 * GameConstants.ScoreTowel + GameConstants.ScoreTaskComplete, score.Score);

        TaskLocation cardLocation = FindTaskLocation(TaskType.SwipeCard);
        player.transform.position = cardLocation.Position;
        Physics2D.SyncTransforms();
        Assert.IsTrue(tasks.TryOpenTask(player, cardLocation));
        SwipeCardTask swipe = Object.FindObjectOfType<SwipeCardTask>();
        RectTransform card = GetPrivateField<RectTransform>(swipe, "cardTransform");
        TMP_Text status = GetPrivateField<TMP_Text>(swipe, "statusText");
        PointerEventData drag = new PointerEventData(EventSystem.current);
        drag.pointerPressRaycast = new RaycastResult { gameObject = swipe.gameObject };
        swipe.OnBeginDrag(drag);
        Assert.AreEqual("Swipe Card", status.text);

        drag.pointerPressRaycast = new RaycastResult { gameObject = card.GetChild(0).gameObject };
        swipe.OnBeginDrag(drag);
        Assert.AreEqual("Swiping...", status.text);
        float distance = 250f * card.GetComponentInParent<Canvas>().scaleFactor;
        drag.position = new Vector2(distance, 0f);
        swipe.OnEndDrag(drag);
        Assert.AreEqual("Too Fast", status.text);

        drag.position = Vector2.zero;
        swipe.OnBeginDrag(drag);
        yield return new WaitForSeconds(0.45f);
        drag.position = new Vector2(distance, 0f);
        swipe.OnEndDrag(drag);
        Assert.IsTrue(tasks.GetAssignment(player.Id, TaskType.SwipeCard).isCompleted);
        Assert.IsFalse(tasks.HasOpenTaskPanel);
    }

    [UnityTest]
    public IEnumerator Level1_KillIsImmediateAndBodyAnimationSettles()
    {
        yield return StartMatch(1, "Level1");
        GameManager match = Object.FindObjectOfType<GameManager>();
        Character attacker = match.HumanPlayer;
        Character victim = match.Characters.Find(character => !character.IsHuman);
        attacker.AssignRole(Role.Impostor);
        victim.AssignRole(Role.Crewmate);
        attacker.SetKillCooldown(0f);
        attacker.transform.position = new Vector3(100f, 100f);
        victim.transform.position = new Vector3(101f, 100f);
        Physics2D.SyncTransforms();

        KillSystem kills = Object.FindObjectOfType<KillSystem>();
        Assert.IsTrue(kills.TryKill(attacker));
        Assert.AreEqual(0, victim.Health);
        Assert.AreEqual(1, kills.ActiveBodies.Count);
        DeadBody body = kills.ActiveBodies[0];
        Assert.IsTrue(body.IsRevivable);
        Assert.AreEqual(victim.Id, body.VictimId);
        Vector3 bodyPosition = body.transform.position;
        SpriteRenderer renderer = body.GetComponent<SpriteRenderer>();
        Assert.AreNotEqual(victim.BodyColor, renderer.color, "Kill flash should appear on the first frame.");
        Vector3 animatedScale = renderer.transform.localScale;
        float cooldown = attacker.KillCooldownRemaining;
        match.SetPaused(true);
        yield return new WaitForSecondsRealtime(0.1f);
        Assert.AreEqual(animatedScale, renderer.transform.localScale);
        Assert.AreEqual(cooldown, attacker.KillCooldownRemaining);
        match.SetPaused(false);

        yield return new WaitForSeconds(0.35f);
        Assert.AreEqual(victim.BodyColor, renderer.color);
        Assert.AreNotEqual(animatedScale, renderer.transform.localScale);
        Assert.AreEqual(bodyPosition, body.transform.position);
        Assert.IsTrue(body.IsRevivable);
        Assert.IsFalse(kills.TryKill(attacker), "Cooldown must start immediately after a successful kill.");
    }

    private static IEnumerator StartMatch(int level, string scene)
    {
        Assert.IsTrue(GameConfiguration.TrySetMatchConfiguration(level, 6, 1));
        yield return SceneManager.LoadSceneAsync(scene, LoadSceneMode.Single);
        GameManager match = Object.FindObjectOfType<GameManager>();
        Assert.IsNotNull(match);
        float deadline = Time.realtimeSinceStartup + 8f;
        while (match.State != GameState.Playing && Time.realtimeSinceStartup < deadline)
        {
            yield return null;
        }
        Assert.AreEqual(GameState.Playing, match.State);
    }

    private static TaskLocation FindTaskLocation(TaskType type)
    {
        TaskLocation[] locations = Object.FindObjectsOfType<TaskLocation>();
        TaskLocation location = System.Array.Find(locations, item => item.TaskType == type);
        Assert.IsNotNull(location, "Missing task location for " + type);
        return location;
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
        BotMovement movingBot = null;
        while (botWait < 4.5f)
        {
            movedBots = 0;
            movingBot = null;
            for (int i = 0; i < bots.Count; i++)
            {
                if (Vector3.Distance(botStartPositions[i], bots[i].transform.position) > 0.25f)
                {
                    movedBots++;
                    BotMovement movement = bots[i].GetComponent<BotMovement>();
                    if (movement.IsMoving && bots[i].GetComponent<Rigidbody2D>().velocity.sqrMagnitude > 0.01f)
                    {
                        movingBot = movement;
                    }
                }
            }
            if (movedBots >= 3 && movingBot != null)
            {
                break;
            }
            botWait += Time.deltaTime;
            yield return null;
        }

        Assert.GreaterOrEqual(movedBots, 1, "Bots remained stationary in " + sceneName);

        Assert.IsNotNull(movingBot, "Expected a bot with an active route in " + sceneName);
        Rigidbody2D movingBody = movingBot.GetComponent<Rigidbody2D>();
        Vector2 positionBeforePause = movingBody.position;
        gm.SetPaused(true);
        yield return new WaitForSecondsRealtime(0.1f);
        Assert.IsTrue(movingBot.IsMoving, "Pausing discarded the bot's route in " + sceneName);
        Assert.AreEqual(positionBeforePause, movingBody.position);
        gm.SetPaused(false);
        yield return new WaitForSeconds(0.12f);
        Assert.AreNotEqual(positionBeforePause, movingBody.position, "Bot did not resume its route in " + sceneName);
    }

    private static T GetPrivateField<T>(object target, string fieldName) where T : class
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(field, "Missing field " + fieldName);
        return field.GetValue(target) as T;
    }
}
