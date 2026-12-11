using System.Linq;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Unit 14 level additions. Menu: My Game > Add Unit 14 Level Additions.
/// Builds these in Level_1, all grouped under "Unit 14 Additions" in the Hierarchy:
///  - Crate: a loose box you can push (MyFallingBox + SimpleIDBehaviour with the CrateId).
///  - PressurePlate: SimpleIDMatchBehaviour looking for CrateId. Its Match Event opens the cage,
///    plays a particle burst and a sound, swaps the plate sprite and shows a message.
///  - Cage: metal boxes around the Jump Boost.
///  - JumpBoost: a melon pickup (MyPlayerTrigger). Raises jump force, particles, sound, message.
///  - HighPlatform: three metal boxes up high. The final Chest is moved on top of it.
///    It can only be reached with the Jump Boost.
///  - Coins: 10 copies of the orange placed around the level.
///  - MessagePopup: on-screen text used by the plate and the boost.
/// Everything is a normal object/component afterwards, so it can be moved or edited by hand.
/// Refuses to run twice. Delete this file whenever you like; the game does not need it.
/// </summary>
public static class MyUnit14Setup
{
    private const string LevelPath = "Assets/Scenes/UI/Level_1.unity";
    private const string FallingBoxGuid = "6c52d98e0d634e54a97fd0cea02d49ff";
    private const string AnchoredBoxGuid = "dca6b03f6decac944a25099a874dc3ca";
    private const string CoinParticlesGuid = "7dd8fa7b942b0ba47bcd0563ad47c950";
    private const string PlateSpritePath = "Assets/Pixel Adventure 1/Assets/Traps/Platforms/Grey Off.png";
    private const string PlatePressedSpritePath = "Assets/Pixel Adventure 1/Assets/Traps/Platforms/Brown Off.png";
    private const string BoostSpritePath = "Assets/Pixel Adventure 1/Assets/Items/Fruits/Melon.png";
    private const string CrateIdPath = "Assets/ScriptableObjects/CrateId.asset";

    private const float RightGroundTop = 0.57f;   // top of the ground to the right of the gap
    private const float BoostedJumpForce = 4f;    // normal is 2

    [MenuItem("My Game/Add Unit 14 Level Additions")]
    private static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(LevelPath);
        if (GameObject.Find("Unit 14 Additions") != null)
        {
            EditorUtility.DisplayDialog("My Game", "The Unit 14 additions are already in Level_1.", "OK");
            return;
        }

        var log = new StringBuilder("Unit 14 additions built in Level_1:\n");
        Undo.SetCurrentGroupName("Add Unit 14 Level Additions");
        var group = Undo.GetCurrentGroup();

        var root = new GameObject("Unit 14 Additions");
        Undo.RegisterCreatedObjectUndo(root, "Unit 14");

        var player = Object.FindFirstObjectByType<MySimpleCharacterController>();
        var gm = Object.FindFirstObjectByType<MyGameManager>();
        var orange = GameObject.Find("Orange_0");
        var ping = orange.GetComponent<AudioSource>().clip;

        // ---- Message popup (top of the screen) ------------------------------------------
        var canvas = gm.gameOverPanel.transform.parent;
        var popupGo = new GameObject("MessagePopup", typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(popupGo, "Unit 14");
        popupGo.transform.SetParent(canvas, false);
        popupGo.transform.SetSiblingIndex(gm.gameOverPanel.transform.GetSiblingIndex()); // end screens draw on top
        var popupText = popupGo.AddComponent<TextMeshProUGUI>();
        popupText.text = "";
        popupText.fontSize = 34;
        popupText.fontStyle = FontStyles.Bold;
        popupText.color = new Color(1f, 0.9f, 0.3f);
        popupText.alignment = TextAlignmentOptions.Center;
        var popupRect = (RectTransform)popupGo.transform;
        popupRect.anchorMin = popupRect.anchorMax = new Vector2(0.5f, 1f);
        popupRect.pivot = new Vector2(0.5f, 1f);
        popupRect.anchoredPosition = new Vector2(0, -60);
        popupRect.sizeDelta = new Vector2(800, 60);
        var popup = popupGo.AddComponent<MyMessagePopup>();
        log.AppendLine("- Canvas/MessagePopup");

        // ---- Crate ID asset -----------------------------------------------------------
        var crateId = AssetDatabase.LoadAssetAtPath<Id>(CrateIdPath);
        if (crateId == null)
        {
            crateId = ScriptableObject.CreateInstance<Id>();
            AssetDatabase.CreateAsset(crateId, CrateIdPath);
        }

        // ---- Crate ------------------------------------------------------------------
        var crate = Spawn(AnchorPrefab(FallingBoxGuid), root.transform, "Crate", new Vector3(9.4f, RightGroundTop + 0.52f, 0));
        foreach (var old in crate.GetComponents<SimpleTriggerEventBehaviour>()) Remove(old);
        foreach (var col in crate.GetComponents<BoxCollider>()) if (col.isTrigger) Remove(col);
        var crateBox = Undo.AddComponent<MyFallingBox>(crate);
        crateBox.startHeld = false;
        crateBox.dropWhenTouched = false;
        var crateIdTag = Undo.AddComponent<SimpleIDBehaviour>(crate);
        crateIdTag.id = crateId;
        log.AppendLine("- Crate (pushable, ID = CrateId)");

        // ---- Cage around the boost -----------------------------------------------------
        var cage = new GameObject("Cage");
        Undo.RegisterCreatedObjectUndo(cage, "Unit 14");
        cage.transform.SetParent(root.transform);
        var boxY = RightGroundTop + 0.52f;
        foreach (var p in new[] { new Vector2(12.55f, boxY), new Vector2(14.6f, boxY),
                                  new Vector2(12.55f, boxY + 1.03f), new Vector2(13.575f, boxY + 1.03f), new Vector2(14.6f, boxY + 1.03f) })
        {
            Spawn(AnchorPrefab(AnchoredBoxGuid), cage.transform, "CageBox", p);
        }
        var cageBurst = Spawn(AnchorPrefab(CoinParticlesGuid), root.transform, "CageBurst", new Vector3(13.575f, boxY + 0.5f, 0))
            .GetComponent<ParticleSystem>();
        log.AppendLine("- Cage (5 metal boxes) + CageBurst particles");

        // ---- Pressure plate ------------------------------------------------------------
        var plate = new GameObject("PressurePlate");
        Undo.RegisterCreatedObjectUndo(plate, "Unit 14");
        plate.transform.SetParent(root.transform);
        plate.transform.position = new Vector3(10.9f, RightGroundTop + 0.15f, 0);
        plate.layer = LayerMask.NameToLayer("Level");    // this project's physics only lets Level touch Level (the crate)
        var plateSprite = plate.AddComponent<SpriteRenderer>();
        plateSprite.sprite = LoadSprite(PlateSpritePath);
        plateSprite.sortingOrder = 5;                     // draw in front of the grass
        var plateScale = 1.6f / plateSprite.sprite.bounds.size.x;           // 1.6 units wide
        plate.transform.localScale = Vector3.one * plateScale;
        var plateCol = plate.AddComponent<BoxCollider>();
        plateCol.isTrigger = true;
        plateCol.center = new Vector3(0, 0.5f, 0) / plateScale;              // reaches up to the crate's middle
        plateCol.size = new Vector3(1.5f, 1.2f, 2f) / plateScale;
        var plateAudio = plate.AddComponent<AudioSource>();
        plateAudio.playOnAwake = false;
        plateAudio.clip = ping;
        plateAudio.pitch = 0.7f;
        var match = plate.AddComponent<SimpleIDMatchBehaviour>();
        match.id = crateId;
        if (match.matchEvent == null) match.matchEvent = new UnityEvent();     // new components start with empty events
        if (match.noMatchEvent == null) match.noMatchEvent = new UnityEvent();
        UnityEventTools.AddBoolPersistentListener(match.matchEvent, cage.SetActive, false);
        UnityEventTools.AddIntPersistentListener(match.matchEvent, new UnityAction<int>(cageBurst.Emit), 30);
        UnityEventTools.AddVoidPersistentListener(match.matchEvent, new UnityAction(plateAudio.Play));
        var setSprite = (UnityAction<Sprite>)System.Delegate.CreateDelegate(typeof(UnityAction<Sprite>), plateSprite, "set_sprite");
        UnityEventTools.AddObjectPersistentListener(match.matchEvent, setSprite, LoadSprite(PlatePressedSpritePath));
        UnityEventTools.AddStringPersistentListener(match.matchEvent, popup.Show, "The cage is open!");
        log.AppendLine("- PressurePlate (SimpleIDMatchBehaviour, opens the cage)");

        // ---- Jump boost -----------------------------------------------------------------
        var boost = new GameObject("JumpBoost");
        Undo.RegisterCreatedObjectUndo(boost, "Unit 14");
        boost.transform.SetParent(root.transform);
        boost.transform.position = new Vector3(13.575f, RightGroundTop + 0.6f, 0);
        boost.layer = LayerMask.NameToLayer("PowerUps");  // PowerUps touches Player, like the keys
        var boostSprite = boost.AddComponent<SpriteRenderer>();
        boostSprite.sprite = LoadSprite(BoostSpritePath);
        var boostScale = orange.transform.localScale.x;                       // same size as the coins
        boost.transform.localScale = Vector3.one * boostScale;
        var pulser = boost.AddComponent<ScalePulser>();
        pulser.minScale = boostScale * 0.85f;
        pulser.maxScale = boostScale * 1.15f;
        pulser.pulseSpeed = boostScale * 0.3f;
        var boostCol = boost.AddComponent<BoxCollider>();
        boostCol.isTrigger = true;
        boostCol.size = new Vector3(0.9f, 0.9f, 2f) / boostScale;
        var boostAudio = boost.AddComponent<AudioSource>();
        boostAudio.playOnAwake = false;
        boostAudio.clip = ping;
        boostAudio.pitch = 1.6f;
        var boostBurst = Spawn(AnchorPrefab(CoinParticlesGuid), root.transform, "BoostBurst", boost.transform.position)
            .GetComponent<ParticleSystem>();
        var boostTrigger = boost.AddComponent<MyPlayerTrigger>();
        boostTrigger.onlyOnce = true;
        boostTrigger.hideAfterUse = true;
        if (boostTrigger.triggerEvent == null) boostTrigger.triggerEvent = new UnityEvent();
        UnityEventTools.AddFloatPersistentListener(boostTrigger.triggerEvent, player.SetJumpForce, BoostedJumpForce);
        UnityEventTools.AddIntPersistentListener(boostTrigger.triggerEvent, new UnityAction<int>(boostBurst.Emit), 40);
        UnityEventTools.AddVoidPersistentListener(boostTrigger.triggerEvent, new UnityAction(boostAudio.Play));
        UnityEventTools.AddStringPersistentListener(boostTrigger.triggerEvent, popup.Show, "JUMP BOOST!  You can jump way higher now");
        log.AppendLine($"- JumpBoost (MyPlayerTrigger: jump force 2 -> {BoostedJumpForce}, particles, sound, message)");

        // ---- High platform + final chest --------------------------------------------------
        var high = new GameObject("HighPlatform");
        Undo.RegisterCreatedObjectUndo(high, "Unit 14");
        high.transform.SetParent(root.transform);
        foreach (var x in new[] { 14.45f, 15.475f, 16.5f })
            Spawn(AnchorPrefab(AnchoredBoxGuid), high.transform, "HighBox", new Vector3(x, 6.6f, 0));
        var chest = GameObject.Find("Chest");
        Undo.RecordObject(chest.transform, "Unit 14");
        chest.transform.position = new Vector3(15.475f, 6.6f + 1.046f, 0);
        var key = GameObject.Find("Key");
        Undo.RecordObject(key.transform, "Unit 14");
        key.transform.position = new Vector3(16.4f, key.transform.position.y, 0);   // out of the cage's way
        log.AppendLine("- HighPlatform (3 metal boxes); Chest moved on top; Key moved to x 16.4");

        // ---- Coins ----------------------------------------------------------------------
        var coins = new GameObject("Coins");
        Undo.RegisterCreatedObjectUndo(coins, "Unit 14");
        coins.transform.SetParent(root.transform);
        var spots = new[]
        {
            new Vector2(8.3f, 1.22f), new Vector2(9.4f, 2.45f), new Vector2(10.9f, 1.9f),
            new Vector2(13.575f, 3.25f), new Vector2(14.1f, 4.4f), new Vector2(14.8f, 5.6f),
            new Vector2(17.7f, 1.22f), new Vector2(2.3f, 0.55f), new Vector2(0.11f, 3.75f), new Vector2(-8.3f, -2.6f)
        };
        Undo.RecordObject(orange.GetComponent<AudioSource>(), "Unit 14");
        orange.GetComponent<AudioSource>().playOnAwake = false;   // no "ping" at level start
        for (var i = 0; i < spots.Length; i++)
        {
            var coin = Object.Instantiate(orange, coins.transform);
            Undo.RegisterCreatedObjectUndo(coin, "Unit 14");
            coin.name = "Coin " + (i + 1);
            coin.transform.position = new Vector3(spots[i].x, spots[i].y, 0);
        }
        log.AppendLine($"- Coins: {spots.Length} new oranges (+ the original = {spots.Length + 1})");

        Undo.CollapseUndoOperations(group);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log(log.ToString());
        EditorUtility.DisplayDialog("My Game", log.ToString(), "OK");
    }

    /// <summary>
    /// Pig squash. Menu: My Game > Add Pig Squash.
    /// Adds MyCrushable to the Pig Agent. Its On Crushed event adds 50 score, updates the score text,
    /// bursts the pig's BloodFX particles and plays its sound.
    /// </summary>
    [MenuItem("My Game/Add Pig Squash")]
    private static void AddPigSquash()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(LevelPath);
        var pig = GameObject.Find("Pig Agent");
        if (pig.GetComponent<MyCrushable>() != null)
        {
            EditorUtility.DisplayDialog("My Game", "The pig can already be squashed.", "OK");
            return;
        }

        var gm = Object.FindFirstObjectByType<MyGameManager>();
        var scoreText = GameObject.Find("ScoreAmount").GetComponent<TextMeshProBehaviour>();
        var blood = pig.transform.Find("BloodFX").GetComponent<ParticleSystem>();
        var sound = pig.GetComponent<AudioSource>();

        var crush = Undo.AddComponent<MyCrushable>(pig);
        if (crush.onCrushed == null) crush.onCrushed = new UnityEvent();
        UnityEventTools.AddIntPersistentListener(crush.onCrushed, gm.score.UpdateValue, 50);
        UnityEventTools.AddObjectPersistentListener(crush.onCrushed, new UnityAction<IntData>(scoreText.UpdateText), gm.score);
        UnityEventTools.AddIntPersistentListener(crush.onCrushed, new UnityAction<int>(blood.Emit), 30);
        UnityEventTools.AddVoidPersistentListener(crush.onCrushed, new UnityAction(sound.Play));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        EditorUtility.DisplayDialog("My Game", "Pig Agent: added MyCrushable (falling box squashes it: +50, blood burst, sound).", "OK");
    }

    private static GameObject AnchorPrefab(string guid) =>
        AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));

    private static GameObject Spawn(GameObject prefab, Transform parent, string name, Vector3 position)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        Undo.RegisterCreatedObjectUndo(go, "Unit 14");
        go.name = name;
        go.transform.position = position;
        foreach (var ps in go.GetComponentsInChildren<ParticleSystem>())
        {
            var main = ps.main;
            main.playOnAwake = false;   // only burst when an event calls Emit
        }
        return go;
    }

    private static void Remove(Component c)
    {
        try { Undo.DestroyObjectImmediate(c); }
        catch { if (c is Behaviour b) b.enabled = false; }
    }

    private static Sprite LoadSprite(string path) =>
        AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name.Length).ThenBy(s => s.name).First();
}
