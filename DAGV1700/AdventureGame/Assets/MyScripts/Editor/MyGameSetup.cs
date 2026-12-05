using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-time setup used for the polish pass. Menu: My Game > Apply Polish Fixes.
/// It edits Level_1 the same way you would by hand in the Inspector:
///  1. Player: swaps the class SimpleCharacterController for MySimpleCharacterController
///     (same speed/jump/gravity values) and removes the two FlipTransformBehaviours.
///  2. Player: adds PlayerHealth and FallCheckpoint.
///  3. Pig, Bee, Spiked Ball, Apple, Orange (and any other SimpleTriggerEventBehaviour):
///     moves their events onto MyPlayerTrigger so only the player sets them off.
///     Health changes now go through PlayerHealth.TakeDamage / Heal.
///  4. Adds a GameManager object and a Game Over panel on the Canvas.
///  5. Fixes Build Settings: your UI/Start scene first, then UI/Level_1.
/// It refuses to run twice. You can delete this file whenever you like;
/// the game does not need it.
/// </summary>
public static class MyGameSetup
{
    private const string LevelPath = "Assets/Scenes/UI/Level_1.unity";
    private const string StartPath = "Assets/Scenes/UI/Start.unity";
    private const string HealthGuid = "879ccf83a7dcc8f46b28d318712b69e8"; // ScriptableObjects/Health.asset
    private const string ScoreGuid = "66a28484f2f7f43cd887c08001b4a4b9";  // the score IntData asset

    [MenuItem("My Game/Apply Polish Fixes")]
    private static void Apply()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(LevelPath);

        if (Object.FindFirstObjectByType<MyGameManager>() != null)
        {
            EditorUtility.DisplayDialog("My Game", "The polish fixes are already applied to Level_1.", "OK");
            return;
        }

        var log = new StringBuilder("Polish fixes applied to Level_1:\n");
        Undo.SetCurrentGroupName("Apply Polish Fixes");
        var group = Undo.GetCurrentGroup();

        var healthSO = AssetDatabase.LoadAssetAtPath<SimpleFloatData>(AssetDatabase.GUIDToAssetPath(HealthGuid));
        var scoreSO = AssetDatabase.LoadAssetAtPath<IntData>(AssetDatabase.GUIDToAssetPath(ScoreGuid));
        var player = GameObject.Find("Player");
        var art = player.transform.Find("Art");
        var healthBar = Object.FindFirstObjectByType<SimpleImageBehaviour>();

        // 1. Movement ---------------------------------------------------------
        var oldMover = player.GetComponent<SimpleCharacterController>();
        var mover = Undo.AddComponent<MySimpleCharacterController>(player);
        if (oldMover != null)
        {
            mover.moveSpeed = oldMover.moveSpeed;
            mover.jumpForce = oldMover.jumpForce;
            mover.gravity = oldMover.gravity;
            Undo.DestroyObjectImmediate(oldMover);
            log.AppendLine("- Player: SimpleCharacterController -> MySimpleCharacterController");
        }
        foreach (var flip in player.GetComponents<FlipTransformBehaviour>())
        {
            Undo.DestroyObjectImmediate(flip);
            log.AppendLine("- Player: removed a FlipTransformBehaviour");
        }

        // 2. Health and falling -------------------------------------------------
        var playerHealth = Undo.AddComponent<PlayerHealth>(player);
        playerHealth.health = healthSO;
        playerHealth.healthBar = healthBar;
        playerHealth.art = art != null ? art.GetComponent<SpriteRenderer>() : null;
        log.AppendLine("- Player: added PlayerHealth");

        var fall = Undo.AddComponent<FallCheckpoint>(player);
        UnityEventTools.AddFloatPersistentListener(fall.onRespawn, playerHealth.TakeDamage, 0.1f);
        log.AppendLine("- Player: added FallCheckpoint (falling costs 10% health)");

        // 3. Triggers that only the player can set off -----------------------------
        var triggers = Object.FindObjectsByType<SimpleTriggerEventBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var oldTrigger in triggers)
        {
            ConvertTrigger(oldTrigger, healthSO, playerHealth, log);
        }

        // 4. Game manager + Game Over panel ------------------------------------------
        var gmObject = new GameObject("GameManager");
        Undo.RegisterCreatedObjectUndo(gmObject, "Create GameManager");
        var gm = gmObject.AddComponent<MyGameManager>();
        gm.score = scoreSO;
        gm.player = mover;
        UnityEventTools.AddPersistentListener(playerHealth.onDeath, gm.ShowGameOver);

        var canvas = healthBar.GetComponentInParent<Canvas>();
        BuildGameOverPanel(canvas.transform, gm);
        log.AppendLine("- Added GameManager and Canvas/GameOverPanel");

        // 5. Build settings ------------------------------------------------------
        FixBuildSettings(log);

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log(log.ToString());
        EditorUtility.DisplayDialog("My Game", log.ToString(), "OK");
    }

    /// <summary>
    /// Step 2 (added later): boxes.
    /// For every object in Level_1 whose name starts with "FallingBox":
    ///  - adds MyFallingBox (holds it up until the player touches it, then it falls and can be pushed),
    ///  - removes the MyPlayerTrigger that only did Rigidbody.WakeUp (MyFallingBox does that now),
    ///  - removes any NavMeshObstacle an earlier version of this step added.
    /// Then adds MyEnemyBlocker to the Pig Agent so it stops at boxes instead of walking through them.
    /// Safe to run more than once.
    /// </summary>
    [MenuItem("My Game/Set Up Falling Boxes")]
    private static void SetUpFallingBoxes()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(LevelPath);

        var log = new StringBuilder("Boxes set up in Level_1:\n");
        Undo.SetCurrentGroupName("Set Up Falling Boxes");
        var group = Undo.GetCurrentGroup();

        foreach (var body in Object.FindObjectsByType<Rigidbody>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var go = body.gameObject;
            if (!go.name.StartsWith("FallingBox")) continue;

            if (go.GetComponent<MyFallingBox>() == null) Undo.AddComponent<MyFallingBox>(go);

            var oldTrigger = go.GetComponent<MyPlayerTrigger>();
            if (oldTrigger != null) Undo.DestroyObjectImmediate(oldTrigger);

            var obstacle = go.GetComponent<UnityEngine.AI.NavMeshObstacle>();
            if (obstacle != null) Undo.DestroyObjectImmediate(obstacle);

            log.AppendLine($"- {go.name}: MyFallingBox (stays up until touched, then falls and can be pushed)");
        }

        var pig = GameObject.Find("Pig Agent");
        if (pig != null && pig.GetComponent<MyEnemyBlocker>() == null)
        {
            Undo.AddComponent<MyEnemyBlocker>(pig);
        }
        if (pig != null) log.AppendLine("- Pig Agent: MyEnemyBlocker (stops at boxes)");

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log(log.ToString());
        EditorUtility.DisplayDialog("My Game", log.ToString(), "OK");
    }

    private static void ConvertTrigger(SimpleTriggerEventBehaviour oldTrigger, SimpleFloatData healthSO,
        PlayerHealth playerHealth, StringBuilder log)
    {
        var go = oldTrigger.gameObject;
        var oldSO = new SerializedObject(oldTrigger);
        var calls = oldSO.FindProperty("triggerEvent.m_PersistentCalls.m_Calls");

        // Work out what this trigger did
        var healthChange = 0f;
        var givesScore = false;
        for (var i = 0; i < calls.arraySize; i++)
        {
            var call = calls.GetArrayElementAtIndex(i);
            var target = call.FindPropertyRelative("m_Target").objectReferenceValue;
            var method = call.FindPropertyRelative("m_MethodName").stringValue;
            if (target == healthSO && method == "UpdateValue")
                healthChange += call.FindPropertyRelative("m_Arguments.m_FloatArgument").floatValue;
            if (target is IntData && method == "UpdateValue") givesScore = true;
        }

        // New component, with a copy of the old event list
        var newTrigger = Undo.AddComponent<MyPlayerTrigger>(go);
        var newSO = new SerializedObject(newTrigger);
        newSO.CopyFromSerializedProperty(oldSO.FindProperty("triggerEvent"));
        newSO.ApplyModifiedProperties();

        // Remove the direct health / health-bar calls; PlayerHealth does those now
        var ev = newTrigger.triggerEvent;
        for (var i = ev.GetPersistentEventCount() - 1; i >= 0; i--)
        {
            var target = ev.GetPersistentTarget(i);
            if (target == healthSO || target is SimpleImageBehaviour)
                UnityEventTools.RemovePersistentListener(ev, i);
        }
        if (healthChange < 0f) UnityEventTools.AddFloatPersistentListener(ev, playerHealth.TakeDamage, -healthChange);
        if (healthChange > 0f) UnityEventTools.AddFloatPersistentListener(ev, playerHealth.Heal, healthChange);

        // Pickups (fruit) only work once and disappear
        if (healthChange > 0f || givesScore)
        {
            newTrigger.onlyOnce = true;
            newTrigger.hideAfterUse = true;
        }
        PrefabUtility.RecordPrefabInstancePropertyModifications(newTrigger);

        // Remove the old trigger. If Unity won't remove it (prefab), empty its event instead.
        try
        {
            Undo.DestroyObjectImmediate(oldTrigger);
        }
        catch
        {
            calls.arraySize = 0;
            oldSO.ApplyModifiedProperties();
        }

        var kind = healthChange < 0f ? $"damage {-healthChange:0.##}" :
                   healthChange > 0f ? $"heal {healthChange:0.##}, one use" :
                   givesScore ? "score pickup, one use" : "player only";
        log.AppendLine($"- {go.name}: SimpleTriggerEventBehaviour -> MyPlayerTrigger ({kind})");
    }

    private static void BuildGameOverPanel(Transform canvas, MyGameManager gm)
    {
        gm.gameOverPanel = BuildEndPanel(canvas, gm, "GameOverPanel", "GAME OVER", new Color(1f, 0.35f, 0.35f),
            "Retry", "Press R to retry", out var scoreText);
        gm.finalScoreText = scoreText;
    }

    private static GameObject BuildEndPanel(Transform canvas, MyGameManager gm, string panelName, string title,
        Color titleColor, string retryLabel, string hint, out TextMeshProUGUI scoreText)
    {
        var panel = new GameObject(panelName, typeof(RectTransform), typeof(Image));
        Undo.RegisterCreatedObjectUndo(panel, "Create GameOverPanel");
        panel.transform.SetParent(canvas, false);
        panel.transform.SetAsLastSibling();
        var rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);

        MakeText(panel.transform, "Title", title, 64, new Vector2(0, 110), titleColor);
        scoreText = MakeText(panel.transform, "FinalScore", "Score: 0", 32, new Vector2(0, 30), Color.white);

        var retry = MakeButton(panel.transform, "RetryButton", retryLabel, new Vector2(-110, -60));
        UnityEventTools.AddPersistentListener(retry.onClick, gm.Retry);
        var menu = MakeButton(panel.transform, "MainMenuButton", "Main Menu", new Vector2(110, -60));
        UnityEventTools.AddPersistentListener(menu.onClick, gm.MainMenu);

        panel.SetActive(false);
        return panel;
    }

    /// <summary>
    /// Step 3 (added later): win screen.
    /// Adds Canvas/WinPanel and connects every chest's Match Event to MyGameManager.ChestOpened,
    /// so unlocking all three chests shows "YOU WIN!".
    /// </summary>
    [MenuItem("My Game/Add Win Screen")]
    private static void AddWinScreen()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(LevelPath);

        var gm = Object.FindFirstObjectByType<MyGameManager>();
        if (gm == null) { EditorUtility.DisplayDialog("My Game", "Run Apply Polish Fixes first.", "OK"); return; }
        if (gm.winPanel != null) { EditorUtility.DisplayDialog("My Game", "The win screen is already added.", "OK"); return; }

        var log = new StringBuilder("Win screen added to Level_1:\n");
        Undo.SetCurrentGroupName("Add Win Screen");
        var group = Undo.GetCurrentGroup();
        Undo.RecordObject(gm, "Add Win Screen");

        var canvas = gm.gameOverPanel.transform.parent;
        gm.winPanel = BuildEndPanel(canvas, gm, "WinPanel", "YOU WIN!", new Color(1f, 0.85f, 0.25f),
            "Play Again", "All 3 chests unlocked!  Press R to play again", out var winScore);
        gm.winScoreText = winScore;
        log.AppendLine("- Added Canvas/WinPanel");

        var chests = Object.FindObjectsByType<SimpleIDMatchBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var chest in chests)
        {
            Undo.RecordObject(chest, "Add Win Screen");
            UnityEventTools.AddObjectPersistentListener<GameObject>(chest.matchEvent, gm.ChestOpened, chest.gameObject);
            log.AppendLine($"- {chest.name}: Match Event -> MyGameManager.ChestOpened");
        }
        gm.chestsToWin = chests.Length;
        log.AppendLine($"- Chests needed to win: {chests.Length}");

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log(log.ToString());
        EditorUtility.DisplayDialog("My Game", log.ToString(), "OK");
    }

    private static TextMeshProUGUI MakeText(Transform parent, string name, string text, float size, Vector2 pos, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        var r = go.GetComponent<RectTransform>();
        r.anchoredPosition = pos;
        r.sizeDelta = new Vector2(600, size * 1.5f);
        return t;
    }

    private static Button MakeButton(Transform parent, string name, string label, Vector2 pos)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var r = go.GetComponent<RectTransform>();
        r.anchoredPosition = pos;
        r.sizeDelta = new Vector2(180, 50);
        var img = go.GetComponent<Image>();
        img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        img.type = Image.Type.Sliced;
        var labelText = MakeText(go.transform, "Label", label, 24, Vector2.zero, new Color(0.15f, 0.15f, 0.15f));
        labelText.rectTransform.sizeDelta = r.sizeDelta;
        return go.GetComponent<Button>();
    }

    private static void FixBuildSettings(StringBuilder log)
    {
        var scenes = new List<EditorBuildSettingsScene>
        {
            new EditorBuildSettingsScene(StartPath, true),
            new EditorBuildSettingsScene(LevelPath, true)
        };
        foreach (var s in EditorBuildSettings.scenes)
        {
            if (s.path == StartPath || s.path == LevelPath) continue;
            scenes.Add(new EditorBuildSettingsScene(s.path, false)); // keep the others listed, but off
        }
        EditorBuildSettings.scenes = scenes.ToArray();
        log.AppendLine("- Build Settings: 0 = UI/Start, 1 = UI/Level_1 (other scenes unchecked)");
    }
}
