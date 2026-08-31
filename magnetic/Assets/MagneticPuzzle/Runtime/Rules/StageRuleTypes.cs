using System;
using System.Collections.Generic;

/// <summary>重量制限に違反したときの扱いです。</summary>
public enum WeightLimitBehavior
{
    BlockPlacement,
    FailOnSimulationStart,
    ValidateOnGoal
}

/// <summary>制限時間を開始するタイミングです。</summary>
public enum TimerStartTiming
{
    StageLoaded,
    FirstPlayerOperation,
    SimulationStarted
}

/// <summary>操作回数上限に違反したときの扱いです。</summary>
public enum OperationLimitBehavior
{
    BlockFurtherOperations,
    FailImmediately,
    ValidateOnGoal
}

/// <summary>ギミックをクリア条件へ含める方法です。</summary>
public enum GimmickRequirementMode
{
    ActivatedAtLeastOnce,
    ActiveAtGoal,
    NeverDeactivatedAfterActivation
}

/// <summary>ルール違反の機械可読なコードです。UI文言をロジックに使わないために利用します。</summary>
public enum RuleViolationCode
{
    None,
    MagnetCountExceeded,
    RequiredMagnetCountNotMet,
    WeightExceeded,
    TimeExpired,
    OperationLimitExceeded,
    ResetProhibited,
    BallsNotSimultaneous,
    RequiredSwitchNotActivated,
    SwitchWasReleased,
    RequiredGimmickNotActivated,
    RequiredGimmickNotActive,
    RequiredGimmickWasDeactivated,
    BallFell,
    BallsStopped,
    InvalidStageConfiguration
}

/// <summary>プレイヤー操作の種類です。</summary>
public enum OperationType
{
    PlaceMagnet,
    MoveMagnet,
    DeleteMagnet,
    Undo,
    DeleteAllMagnets,
    InteractSwitch
}

/// <summary>ルールUIで表示する進捗状態です。</summary>
public enum RuleProgressStatus
{
    Incomplete,
    InProgress,
    Completed,
    Violated,
    Invalid
}

public enum RuleProgressKind
{
    Rule,
    Switch,
    Gimmick
}

/// <summary>シーン内の必須スイッチを、Core側から型安全に検証するための契約です。</summary>
public interface IStageRuleSwitchSource
{
    string SwitchId { get; }
}

/// <summary>シーン内の必須ギミックを、Core側から型安全に検証するための契約です。</summary>
public interface IStageRuleGimmickSource
{
    string GimmickId { get; }
}

[Serializable]
public class RequiredSwitchCondition
{
    public string switchId;
    public string displayName;
    public bool mustBeActivated = true;
    public bool mustRemainActiveAfterActivation;
}

[Serializable]
public class RequiredGimmickCondition
{
    public string gimmickId;
    public string displayName;
    public GimmickRequirementMode requirementMode = GimmickRequirementMode.ActivatedAtLeastOnce;
}

[Serializable]
public struct RuleProgressItem
{
    public string id;
    public string displayName;
    public RuleProgressKind kind;
    public RuleProgressStatus status;
    public string message;

    public bool IsCompleted => status == RuleProgressStatus.Completed;
    public bool IsViolated => status == RuleProgressStatus.Violated;
}

public struct RuleCheckResult
{
    public bool allowed;
    public RuleViolationCode violationCode;
    public string message;
    public bool shouldFail;

    public static RuleCheckResult Allowed()
    {
        return new RuleCheckResult
        {
            allowed = true,
            violationCode = RuleViolationCode.None,
            message = string.Empty,
            shouldFail = false
        };
    }

    public static RuleCheckResult Denied(RuleViolationCode code, string message, bool shouldFail)
    {
        return new RuleCheckResult
        {
            allowed = false,
            violationCode = code,
            message = message ?? string.Empty,
            shouldFail = shouldFail
        };
    }
}

public struct GoalValidationResult
{
    public bool canClear;
    public bool shouldFail;
    public RuleViolationCode violationCode;
    public string message;
    public List<RuleProgressItem> incompleteConditions;

    public static GoalValidationResult Success()
    {
        return new GoalValidationResult
        {
            canClear = true,
            shouldFail = false,
            violationCode = RuleViolationCode.None,
            message = string.Empty,
            incompleteConditions = new List<RuleProgressItem>()
        };
    }
}

public sealed class StageRuleSnapshot
{
    public float elapsedTime;
    public float remainingTime;
    public int operationCount;
    public int remainingOperations;
    public int magnetCount;
    public int maximumMagnetCount;
    public float currentWeight;
    public float maximumWeight;
    public bool timerRunning;
    public bool simulationStarted;
    public bool isFinished;
    public bool challengeCompleted;
    public IReadOnlyList<RuleProgressItem> ruleProgress;
}
