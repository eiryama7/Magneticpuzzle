#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class StageRuleRuntimeTests
{
    [Test]
    public void MagnetCount_上限未満は許可し上限到達後は拒否する()
    {
        StageRuleConfig config = CreateConfig();
        config.useMaximumMagnetCount = true;
        config.maximumMagnetCount = 1;
        StageRuleRuntime runtime = CreateRuntime(config);

        Assert.That(runtime.CanPlaceMagnet(0, 0f, 1f).allowed, Is.True);
        RuleCheckResult denied = runtime.CanPlaceMagnet(1, 1f, 1f);
        Assert.That(denied.allowed, Is.False);
        Assert.That(denied.violationCode, Is.EqualTo(RuleViolationCode.MagnetCountExceeded));

        DestroyRuntime(runtime);
        Object.DestroyImmediate(config);
    }

    [Test]
    public void MagnetCount_削除後の本数なら再配置できる()
    {
        StageRuleConfig config = CreateConfig();
        config.useMaximumMagnetCount = true;
        config.maximumMagnetCount = 1;
        StageRuleRuntime runtime = CreateRuntime(config);

        Assert.That(runtime.CanPlaceMagnet(1, 1f, 1f).allowed, Is.False);
        Assert.That(runtime.CanPlaceMagnet(0, 0f, 1f).allowed, Is.True);

        DestroyRuntime(runtime);
        Object.DestroyImmediate(config);
    }

    [Test]
    public void WeightLimit_BlockPlacementは上限境界を含めて判定する()
    {
        StageRuleConfig config = CreateConfig();
        config.useWeightLimit = true;
        config.maximumWeight = 10f;
        config.weightLimitBehavior = WeightLimitBehavior.BlockPlacement;
        StageRuleRuntime runtime = CreateRuntime(config);

        Assert.That(runtime.CanPlaceMagnet(0, 5f, 5f).allowed, Is.True);
        RuleCheckResult denied = runtime.CanPlaceMagnet(0, 5f, 5.01f);
        Assert.That(denied.allowed, Is.False);
        Assert.That(denied.violationCode, Is.EqualTo(RuleViolationCode.WeightExceeded));

        DestroyRuntime(runtime);
        Object.DestroyImmediate(config);
    }

    [Test]
    public void WeightLimit_物理開始時判定とゴール時判定を使い分ける()
    {
        StageRuleConfig startConfig = CreateConfig();
        startConfig.useWeightLimit = true;
        startConfig.maximumWeight = 10f;
        startConfig.weightLimitBehavior = WeightLimitBehavior.FailOnSimulationStart;
        StageRuleRuntime startRuntime = CreateRuntime(startConfig);
        startRuntime.NotifyWeightChanged(10.01f);
        startRuntime.BeginSimulation();
        Assert.That(startRuntime.FailureCode, Is.EqualTo(RuleViolationCode.WeightExceeded));
        DestroyRuntime(startRuntime);
        Object.DestroyImmediate(startConfig);

        StageRuleConfig goalConfig = CreateConfig();
        goalConfig.useWeightLimit = true;
        goalConfig.maximumWeight = 10f;
        goalConfig.weightLimitBehavior = WeightLimitBehavior.ValidateOnGoal;
        StageRuleRuntime goalRuntime = CreateRuntime(goalConfig);
        goalRuntime.NotifyWeightChanged(10.01f);
        GoalValidationResult result = goalRuntime.ValidateGoal();
        Assert.That(result.canClear, Is.False);
        Assert.That(result.shouldFail, Is.False);
        Assert.That(result.violationCode, Is.EqualTo(RuleViolationCode.WeightExceeded));
        DestroyRuntime(goalRuntime);
        Object.DestroyImmediate(goalConfig);
    }

    [Test]
    public void RequiredMagnetCount_完全一致でなければクリア不可()
    {
        StageRuleConfig config = CreateConfig();
        config.requireExactMagnetCountOnClear = true;
        config.requiredMagnetCountOnClear = 2;
        StageRuleRuntime runtime = CreateRuntime(config);
        runtime.NotifyMagnetCountChanged(1);

        GoalValidationResult result = runtime.ValidateGoal();
        Assert.That(result.canClear, Is.False);
        Assert.That(result.shouldFail, Is.False);
        Assert.That(result.violationCode, Is.EqualTo(RuleViolationCode.RequiredMagnetCountNotMet));

        runtime.NotifyMagnetCountChanged(2);
        Assert.That(runtime.ValidateGoal().canClear, Is.True);

        DestroyRuntime(runtime);
        Object.DestroyImmediate(config);
    }

    [Test]
    public void OperationLimit_BlockFurtherOperationsは上限到達後の操作だけ拒否する()
    {
        StageRuleConfig config = CreateConfig();
        config.useOperationLimit = true;
        config.maximumOperationCount = 1;
        config.operationLimitBehavior = OperationLimitBehavior.BlockFurtherOperations;
        StageRuleRuntime runtime = CreateRuntime(config);

        Assert.That(runtime.CanPerformOperation(OperationType.PlaceMagnet).allowed, Is.True);
        runtime.NotifyOperation(OperationType.PlaceMagnet);
        RuleCheckResult denied = runtime.CanPerformOperation(OperationType.DeleteMagnet);
        Assert.That(denied.allowed, Is.False);
        Assert.That(denied.shouldFail, Is.False);
        Assert.That(runtime.OperationCount, Is.EqualTo(1));

        DestroyRuntime(runtime);
        Object.DestroyImmediate(config);
    }

    [Test]
    public void OperationLimit_FailImmediatelyは超過操作を失敗扱いにする()
    {
        StageRuleConfig config = CreateConfig();
        config.useOperationLimit = true;
        config.maximumOperationCount = 1;
        config.operationLimitBehavior = OperationLimitBehavior.FailImmediately;
        StageRuleRuntime runtime = CreateRuntime(config);

        runtime.NotifyOperation(OperationType.PlaceMagnet);
        RuleCheckResult denied = runtime.CanPerformOperation(OperationType.MoveMagnet);
        Assert.That(denied.allowed, Is.False);
        Assert.That(denied.shouldFail, Is.True);
        Assert.That(denied.violationCode, Is.EqualTo(RuleViolationCode.OperationLimitExceeded));

        DestroyRuntime(runtime);
        Object.DestroyImmediate(config);
    }

    [Test]
    public void Timer_最初の有効操作から開始する()
    {
        StageRuleConfig config = CreateConfig();
        config.useTimeLimit = true;
        config.timeLimitSeconds = 1f;
        config.timerStartTiming = TimerStartTiming.FirstPlayerOperation;
        StageRuleRuntime runtime = CreateRuntime(config);

        runtime.Tick(0.5f);
        Assert.That(runtime.ElapsedTime, Is.EqualTo(0f));
        runtime.NotifyOperation(OperationType.PlaceMagnet);
        runtime.Tick(0.5f);
        Assert.That(runtime.ElapsedTime, Is.EqualTo(0.5f).Within(0.0001f));

        DestroyRuntime(runtime);
        Object.DestroyImmediate(config);
    }

    [Test]
    public void TimeLimit_境界到達時に失敗要求を出す()
    {
        StageRuleConfig config = CreateConfig();
        config.useTimeLimit = true;
        config.timeLimitSeconds = 1f;
        config.timerStartTiming = TimerStartTiming.SimulationStarted;
        StageRuleRuntime runtime = CreateRuntime(config);
        runtime.BeginSimulation();
        runtime.Tick(0.99f);
        Assert.That(runtime.FailureCode, Is.EqualTo(RuleViolationCode.None));

        runtime.Tick(0.01f);
        Assert.That(runtime.FailureCode, Is.EqualTo(RuleViolationCode.TimeExpired));
        Assert.That(runtime.FailureMessage, Is.EqualTo("制限時間を超えました"));

        DestroyRuntime(runtime);
        Object.DestroyImmediate(config);
    }

    [Test]
    public void ResetProhibited_リセットを許可しない()
    {
        StageRuleConfig config = CreateConfig();
        config.prohibitReset = true;
        StageRuleRuntime runtime = CreateRuntime(config);

        RuleCheckResult result = runtime.CanReset();
        Assert.That(result.allowed, Is.False);
        Assert.That(result.shouldFail, Is.False);
        Assert.That(result.violationCode, Is.EqualTo(RuleViolationCode.ResetProhibited));

        DestroyRuntime(runtime);
        Object.DestroyImmediate(config);
    }

    [Test]
    public void Switch_一度解除されたら不可逆違反になる()
    {
        StageRuleConfig config = CreateConfig();
        config.requireSwitchNeverReleased = true;
        config.requiredSwitches.Add(new RequiredSwitchCondition
        {
            switchId = "switch-a",
            displayName = "Aスイッチ",
            mustBeActivated = true
        });
        StageRuleRuntime runtime = CreateRuntime(config);
        runtime.NotifySwitchStateChanged("switch-a", true);
        runtime.NotifySwitchStateChanged("switch-a", false);
        runtime.NotifySwitchStateChanged("switch-a", true);

        GoalValidationResult result = runtime.ValidateGoal();
        Assert.That(result.canClear, Is.False);
        Assert.That(result.shouldFail, Is.True);
        Assert.That(result.violationCode, Is.EqualTo(RuleViolationCode.SwitchWasReleased));

        DestroyRuntime(runtime);
        Object.DestroyImmediate(config);
    }

    [TestCase(GimmickRequirementMode.ActivatedAtLeastOnce, false, true, false)]
    [TestCase(GimmickRequirementMode.ActiveAtGoal, true, false, false)]
    [TestCase(GimmickRequirementMode.NeverDeactivatedAfterActivation, true, false, true)]
    public void GimmickRequirement_モードごとの達成判定(
        GimmickRequirementMode mode, bool deactivate, bool expectedCanClear, bool expectedShouldFail)
    {
        StageRuleConfig config = CreateConfig();
        config.requiredGimmicks.Add(new RequiredGimmickCondition
        {
            gimmickId = "door-a",
            displayName = "A扉",
            requirementMode = mode
        });
        StageRuleRuntime runtime = CreateRuntime(config);
        runtime.NotifyGimmickStateChanged("door-a", true);
        if (deactivate)
        {
            runtime.NotifyGimmickStateChanged("door-a", false);
        }

        GoalValidationResult result = runtime.ValidateGoal();
        Assert.That(result.canClear, Is.EqualTo(expectedCanClear));
        Assert.That(result.shouldFail, Is.EqualTo(expectedShouldFail));

        DestroyRuntime(runtime);
        Object.DestroyImmediate(config);
    }

    [Test]
    public void ConfigValidation_重複IDと矛盾を検出する()
    {
        StageRuleConfig config = CreateConfig();
        config.useMaximumMagnetCount = true;
        config.maximumMagnetCount = 1;
        config.requireExactMagnetCountOnClear = true;
        config.requiredMagnetCountOnClear = 2;
        config.requiredSwitches.Add(new RequiredSwitchCondition { switchId = "same" });
        config.requiredSwitches.Add(new RequiredSwitchCondition { switchId = "same" });

        Assert.That(config.GetValidationMessages().Count, Is.GreaterThanOrEqualTo(2));
        Object.DestroyImmediate(config);
    }

    [Test]
    public void SceneValidation_必須IDが存在しなければ実行時設定エラーになる()
    {
        StageRuleConfig config = CreateConfig();
        config.requiredSwitches.Add(new RequiredSwitchCondition { switchId = "missing-switch" });
        StageRuleRuntime runtime = CreateRuntime(config);

        LogAssert.Expect(LogType.Error, "requiredSwitchがシーンに存在しません: missing-switch");
        runtime.ValidateSceneRequirements();

        Assert.That(runtime.HasConfigurationError, Is.True);
        Assert.That(runtime.ValidateGoal().violationCode, Is.EqualTo(RuleViolationCode.InvalidStageConfiguration));
        DestroyRuntime(runtime);
        Object.DestroyImmediate(config);
    }

    [Test]
    public void SceneValidation_重複したSceneIDを実行時設定エラーにする()
    {
        StageRuleConfig config = CreateConfig();
        GameObject first = new GameObject("switch-source-a");
        GameObject second = new GameObject("switch-source-b");
        first.AddComponent<StageRuleSwitchSourceTestDouble>().id = "duplicate-switch";
        second.AddComponent<StageRuleSwitchSourceTestDouble>().id = "duplicate-switch";
        StageRuleRuntime runtime = CreateRuntime(config);

        LogAssert.Expect(LogType.Error, "シーン内のswitchIdが重複しています: duplicate-switch");
        runtime.ValidateSceneRequirements();

        Assert.That(runtime.HasConfigurationError, Is.True);
        DestroyRuntime(runtime);
        Object.DestroyImmediate(first);
        Object.DestroyImmediate(second);
        Object.DestroyImmediate(config);
    }

    private static StageRuleConfig CreateConfig()
    {
        StageRuleConfig config = ScriptableObject.CreateInstance<StageRuleConfig>();
        config.stageId = "1-1";
        config.challengeId = "test";
        config.rulesEnabled = true;
        return config;
    }

    private static StageRuleRuntime CreateRuntime(StageRuleConfig config)
    {
        GameObject root = new GameObject("stage-rule-runtime-test");
        StageRuleRuntime runtime = root.AddComponent<StageRuleRuntime>();
        runtime.Initialize(config, "1-1");
        return runtime;
    }

    private static void DestroyRuntime(StageRuleRuntime runtime)
    {
        if (runtime != null)
        {
            Object.DestroyImmediate(runtime.gameObject);
        }
    }
}

public sealed class StageRuleSwitchSourceTestDouble : MonoBehaviour, IStageRuleSwitchSource
{
    public string id;
    public string SwitchId => id;
}
#endif
