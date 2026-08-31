#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>ルール基盤の動作確認用Prefab・設定アセット・専用シーンを生成します。</summary>
public static class StageRuleTestAssetCreator
{
    private const string TestScenePath = "Assets/Scenes/StageRuleSystemTest.unity";
    private const string ConfigPath = "Assets/MagneticPuzzle/Settings/StageRules/StageRuleSystemTest.asset";

    [MenuItem("Magnetic Puzzle/Create Stage Rule Test Assets")]
    public static void CreateAll()
    {
        StageRuleConfig config = CreateConfig();
        CreatePrefabs();
        CreateTestScene(config);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("ステージルール基盤のテストアセットを生成しました。" + TestScenePath);
    }

    private static StageRuleConfig CreateConfig()
    {
        StageRuleConfig config = AssetDatabase.LoadAssetAtPath<StageRuleConfig>(ConfigPath);
        if (config == null)
        {
            config = ScriptableObject.CreateInstance<StageRuleConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
        }
        config.stageId = "StageRuleSystemTest";
        config.displayName = "ステージルール基盤テスト";
        config.challengeId = "switch-door";
        config.configVersion = 1;
        config.rulesEnabled = true;
        config.useMaximumMagnetCount = true;
        config.maximumMagnetCount = 3;
        config.requireExactMagnetCountOnClear = false;
        config.useWeightLimit = true;
        config.maximumWeight = 15f;
        config.weightLimitBehavior = WeightLimitBehavior.BlockPlacement;
        config.useTimeLimit = false;
        config.useOperationLimit = true;
        config.maximumOperationCount = 20;
        config.operationLimitBehavior = OperationLimitBehavior.BlockFurtherOperations;
        config.prohibitReset = false;
        config.requireAllBallsSimultaneously = true;
        config.simultaneousGoalHoldSeconds = 2f;
        config.useFallFailure = true;
        config.fallThresholdY = -10f;
        config.useStoppedBallFailure = false;
        config.requiredSwitches = new List<RequiredSwitchCondition>
        {
            new RequiredSwitchCondition { switchId = "test-switch", displayName = "テストスイッチ", mustBeActivated = true }
        };
        config.requiredGimmicks = new List<RequiredGimmickCondition>
        {
            new RequiredGimmickCondition { gimmickId = "test-door", displayName = "テスト扉", requirementMode = GimmickRequirementMode.ActiveAtGoal }
        };
        EditorUtility.SetDirty(config);
        return config;
    }

    private static void CreatePrefabs()
    {
        CreateSwitchPrefab();
        CreateDoorPrefab();
        CreateMovingPlatformPrefab();
        CreateIndicatorPrefab();
        CreateTriggerPrefab();
        GameObject ruleUi = new GameObject("TestRuleUI");
        ruleUi.AddComponent<StageRulePanel>();
        SavePrefab(ruleUi, "Assets/MagneticPuzzle/Prefabs/Test/TestRuleUI.prefab");
        Object.DestroyImmediate(ruleUi);
    }

    private static void CreateSwitchPrefab()
    {
        GameObject root = GameObject.CreatePrimitive(PrimitiveType.Cube);
        root.name = "TestStageSwitch";
        StageSwitch stageSwitch = root.AddComponent<StageSwitch>();
        SignalEmitter emitter = root.AddComponent<SignalEmitter>();
        SetString(stageSwitch, "switchId", "test-switch");
        SetString(stageSwitch, "displayName", "テストスイッチ");
        SetBool(stageSwitch, "playerInteractable", true);
        SetReference(stageSwitch, "emitter", emitter);
        SetString(emitter, "signalId", "test-switch");
        SavePrefab(root, "Assets/MagneticPuzzle/Prefabs/Test/TestStageSwitch.prefab");
        Object.DestroyImmediate(root);
    }

    private static void CreateDoorPrefab()
    {
        GameObject root = GameObject.CreatePrimitive(PrimitiveType.Cube);
        root.name = "TestSignalDoor";
        SignalDoor door = root.AddComponent<SignalDoor>();
        SignalReceiver receiver = root.AddComponent<SignalReceiver>();
        SetString(door, "gimmickId", "test-door");
        SetString(door, "displayName", "テスト扉");
        SetReference(door, "receiver", receiver);
        SetSignalIds(receiver, "test-switch");
        SavePrefab(root, "Assets/MagneticPuzzle/Prefabs/Test/TestSignalDoor.prefab");
        Object.DestroyImmediate(root);
    }

    private static void CreateMovingPlatformPrefab()
    {
        GameObject root = GameObject.CreatePrimitive(PrimitiveType.Cube);
        root.name = "TestSignalMovingPlatform";
        SignalMovingPlatform platform = root.AddComponent<SignalMovingPlatform>();
        SignalReceiver receiver = root.AddComponent<SignalReceiver>();
        SetString(platform, "gimmickId", "test-platform");
        SetString(platform, "displayName", "テスト移動床");
        SetReference(platform, "receiver", receiver);
        SetSignalIds(receiver, "test-switch");
        SavePrefab(root, "Assets/MagneticPuzzle/Prefabs/Test/TestSignalMovingPlatform.prefab");
        Object.DestroyImmediate(root);
    }

    private static void CreateIndicatorPrefab()
    {
        GameObject root = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        root.name = "TestSignalIndicator";
        SignalIndicator indicator = root.AddComponent<SignalIndicator>();
        SignalReceiver receiver = root.AddComponent<SignalReceiver>();
        SetString(indicator, "gimmickId", "test-indicator");
        SetString(indicator, "displayName", "テストインジケーター");
        SetReference(indicator, "targetRenderer", root.GetComponent<Renderer>());
        SetReference(indicator, "receiver", receiver);
        SetSignalIds(receiver, "test-switch");
        SavePrefab(root, "Assets/MagneticPuzzle/Prefabs/Test/TestSignalIndicator.prefab");
        Object.DestroyImmediate(root);
    }

    private static void CreateTriggerPrefab()
    {
        GameObject root = GameObject.CreatePrimitive(PrimitiveType.Cube);
        root.name = "TestStageTrigger";
        root.GetComponent<Collider>().isTrigger = true;
        StageTrigger trigger = root.AddComponent<StageTrigger>();
        SignalEmitter emitter = root.AddComponent<SignalEmitter>();
        SetString(trigger, "gimmickId", "test-trigger");
        SetString(trigger, "displayName", "テストトリガー");
        SetReference(trigger, "emitter", emitter);
        SetString(emitter, "signalId", "test-trigger");
        SavePrefab(root, "Assets/MagneticPuzzle/Prefabs/Test/TestStageTrigger.prefab");
        Object.DestroyImmediate(root);
    }

    private static void CreateTestScene(StageRuleConfig config)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject providerObject = new GameObject("StageRuleProvider");
        StageRuleProvider provider = providerObject.AddComponent<StageRuleProvider>();
        provider.ruleConfig = config;
        new GameObject("StageResetManager").AddComponent<StageResetManager>();
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        GameObject rulePanelObject = new GameObject("StageRulePanel", typeof(RectTransform));
        rulePanelObject.AddComponent<StageRulePanel>();

        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor";
        floor.transform.position = new Vector3(0f, -1f, 0f);
        floor.transform.localScale = new Vector3(20f, 1f, 12f);

        GameObject balls = new GameObject("Balls");
        CreateBall(balls.transform, "BallA", new Vector3(-3f, 1f, 0f));
        CreateBall(balls.transform, "BallB", new Vector3(3f, 1f, 0f));

        GameObject goal = GameObject.CreatePrimitive(PrimitiveType.Cube);
        goal.name = "Goal";
        goal.transform.position = new Vector3(0f, 0.2f, 0f);
        goal.transform.localScale = new Vector3(8f, 0.5f, 5f);
        BoxCollider goalCollider = goal.GetComponent<BoxCollider>();
        goalCollider.isTrigger = true;
        Goalcontroll goalController = goal.AddComponent<Goalcontroll>();
        SetReference(goalController, "balls", balls);
        SetInt(goalController, "stagenunber", 99);

        GameObject cameraObject = new GameObject("MainCamera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.position = new Vector3(0f, 0f, -20f);
        cameraObject.transform.rotation = Quaternion.identity;
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 8f;
        cameraObject.AddComponent<PlayerControler>();
        instantiatemagumeto placer = cameraObject.AddComponent<instantiatemagumeto>();
        SetReference(placer, "nomalmagumeto", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/prefab/nomalnaguneto/maguneto (1).prefab"));
        SetReference(placer, "arundmagumeto", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/prefab/nomalnaguneto/barmagnet.prefab"));
        SetReference(placer, "Electromagnet", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/prefab/nomalnaguneto/E_barmagnet.prefab"));

        GameObject switchObject = PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MagneticPuzzle/Prefabs/Test/TestStageSwitch.prefab")) as GameObject;
        switchObject.name = "TestSwitch";
        switchObject.transform.position = new Vector3(-6f, 0f, 0f);
        switchObject.transform.localScale = new Vector3(1f, 0.3f, 1f);

        GameObject doorObject = PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MagneticPuzzle/Prefabs/Test/TestSignalDoor.prefab")) as GameObject;
        doorObject.name = "TestDoor";
        doorObject.transform.position = new Vector3(0f, 2f, 0f);
        Transform closed = CreateMarker("DoorClosedPoint", new Vector3(0f, 2f, 0f));
        Transform open = CreateMarker("DoorOpenPoint", new Vector3(0f, 6f, 0f));
        SetReference(doorObject.GetComponent<SignalDoor>(), "closedTransform", closed);
        SetReference(doorObject.GetComponent<SignalDoor>(), "openTransform", open);

        GameObject platformObject = PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MagneticPuzzle/Prefabs/Test/TestSignalMovingPlatform.prefab")) as GameObject;
        platformObject.name = "TestMovingPlatform";
        platformObject.transform.position = new Vector3(0f, 3f, 0f);
        SetReference(platformObject.GetComponent<SignalMovingPlatform>(), "pointA",
            CreateMarker("PlatformPointA", new Vector3(-4f, 3f, 0f)));
        SetReference(platformObject.GetComponent<SignalMovingPlatform>(), "pointB",
            CreateMarker("PlatformPointB", new Vector3(4f, 3f, 0f)));

        GameObject indicatorObject = PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MagneticPuzzle/Prefabs/Test/TestSignalIndicator.prefab")) as GameObject;
        indicatorObject.name = "TestIndicator";
        indicatorObject.transform.position = new Vector3(-6f, 1f, 0f);

        GameObject triggerObject = PrefabUtility.InstantiatePrefab(
            AssetDatabase.LoadAssetAtPath<GameObject>("Assets/MagneticPuzzle/Prefabs/Test/TestStageTrigger.prefab")) as GameObject;
        triggerObject.name = "TestTrigger";
        triggerObject.transform.position = new Vector3(6f, 0f, 0f);

        EditorSceneManager.SaveScene(scene, TestScenePath);
    }

    private static void CreateBall(Transform parent, string name, Vector3 position)
    {
        GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball.name = name;
        ball.transform.SetParent(parent);
        ball.transform.position = position;
        ball.transform.localScale = Vector3.one * 0.8f;
        Rigidbody body = ball.AddComponent<Rigidbody>();
        body.useGravity = false;
        ball.AddComponent<balls>();
        ball.AddComponent<beachball>();
        TrySetTag(ball, "beachball");
    }

    private static Transform CreateMarker(string name, Vector3 position)
    {
        GameObject marker = new GameObject(name);
        marker.transform.position = position;
        return marker.transform;
    }

    private static void SavePrefab(GameObject root, string path)
    {
        EnsureFolder(path.Substring(0, path.LastIndexOf('/')));
        PrefabUtility.SaveAsPrefabAsset(root, path);
    }

    private static void EnsureFolder(string folderPath)
    {
        string[] parts = folderPath.Split('/');
        string current = parts[0];
        for (int index = 1; index < parts.Length; index++)
        {
            string next = current + "/" + parts[index];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[index]);
            current = next;
        }
    }

    private static void SetSignalIds(Object target, string signalId)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty("acceptedSignalIds");
        property.arraySize = 1;
        property.GetArrayElementAtIndex(0).stringValue = signalId;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void SetString(Object target, string propertyName, string value) => SetProperty(target, propertyName, p => p.stringValue = value);
    private static void SetBool(Object target, string propertyName, bool value) => SetProperty(target, propertyName, p => p.boolValue = value);
    private static void SetInt(Object target, string propertyName, int value) => SetProperty(target, propertyName, p => p.intValue = value);
    private static void SetReference(Object target, string propertyName, Object value) => SetProperty(target, propertyName, p => p.objectReferenceValue = value);

    private static void SetProperty(Object target, string propertyName, System.Action<SerializedProperty> setter)
    {
        SerializedObject serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(propertyName);
        if (property != null)
        {
            setter(property);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    private static void TrySetTag(GameObject target, string tag)
    {
        try { target.tag = tag; } catch (UnityException) { }
    }
}
#endif
