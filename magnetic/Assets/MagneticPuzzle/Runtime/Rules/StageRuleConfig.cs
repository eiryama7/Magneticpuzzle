using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ステージ単位の制限・クリア条件・失敗条件を保持する設定アセットです。
/// 既存シーンへ設定しなければ、従来のステージ動作がそのまま維持されます。
/// </summary>
[CreateAssetMenu(menuName = "Magnetic Puzzle/Stage Rule Config", fileName = "StageRuleConfig")]
public class StageRuleConfig : ScriptableObject
{
    [Header("基本情報")]
    public string stageId;
    public string displayName;
    public string challengeId;
    public int configVersion = 1;
    public bool rulesEnabled = true;

    [Header("磁石数")]
    public bool useMaximumMagnetCount;
    [Min(0)] public int maximumMagnetCount;
    public bool requireExactMagnetCountOnClear;
    [Min(0)] public int requiredMagnetCountOnClear;

    [Header("重量")]
    public bool useWeightLimit;
    [Min(0f)] public float maximumWeight = 15f;
    public WeightLimitBehavior weightLimitBehavior = WeightLimitBehavior.BlockPlacement;

    [Header("時間")]
    public bool useTimeLimit;
    [Min(0f)] public float timeLimitSeconds;
    public TimerStartTiming timerStartTiming = TimerStartTiming.SimulationStarted;

    [Header("操作回数")]
    public bool useOperationLimit;
    [Min(0)] public int maximumOperationCount;
    public OperationLimitBehavior operationLimitBehavior = OperationLimitBehavior.BlockFurtherOperations;

    [Header("禁止操作")]
    public bool prohibitReset;

    [Header("ゴール")]
    public bool requireAllBallsSimultaneously;
    [Min(0f)] public float simultaneousGoalHoldSeconds = 3f;

    [Header("スイッチ")]
    public bool requireSwitchNeverReleased;
    public List<RequiredSwitchCondition> requiredSwitches = new List<RequiredSwitchCondition>();

    [Header("ギミック")]
    public List<RequiredGimmickCondition> requiredGimmicks = new List<RequiredGimmickCondition>();

    [Header("失敗条件")]
    public bool useFallFailure = true;
    public float fallThresholdY = -10f;
    public bool useStoppedBallFailure = true;
    [Min(0f)] public float stoppedVelocityThreshold = 0.05f;
    [Min(0f)] public float stoppedDurationSeconds = 5f;

    [Header("UI")]
    public bool showRulesAtStageStart = true;
    public bool showRulePanelDuringPlay = true;
    public bool showRemainingTime = true;
    public bool showRemainingOperations = true;
    public bool showMagnetCount = true;
    public bool showWeight = true;
    public bool showSwitchProgress = true;
    public bool showGimmickProgress = true;
    public bool showTemporaryConditionMessages = true;

    [Header("保存")]
    public bool saveChallengeCompletion = true;
    public bool saveBestWeight = true;
    public bool saveBestTime = true;
    public bool saveBestOperations = true;
    public bool saveBestMagnetCount = true;

    /// <summary>設定ファイル自身だけで判定できるエラーを返します。</summary>
    public List<string> GetValidationMessages()
    {
        List<string> messages = new List<string>();
        if (string.IsNullOrWhiteSpace(stageId)) messages.Add("stageIdが空です。");
        if (string.IsNullOrWhiteSpace(challengeId)) messages.Add("challengeIdが空です。");
        if (configVersion < 0) messages.Add("configVersionは0以上にしてください。");

        if (useMaximumMagnetCount && maximumMagnetCount < 0)
            messages.Add("maximumMagnetCountは0以上にしてください。");
        if (requireExactMagnetCountOnClear && requiredMagnetCountOnClear < 0)
            messages.Add("requiredMagnetCountOnClearは0以上にしてください。");
        if (useMaximumMagnetCount && requireExactMagnetCountOnClear &&
            requiredMagnetCountOnClear > maximumMagnetCount)
            messages.Add("requiredMagnetCountOnClearがmaximumMagnetCountを超えています。");

        if (useWeightLimit && maximumWeight <= 0f)
            messages.Add("maximumWeightは0より大きくしてください。");
        if (useTimeLimit && timeLimitSeconds <= 0f)
            messages.Add("timeLimitSecondsは0より大きくしてください。");
        if (useOperationLimit && maximumOperationCount < 0)
            messages.Add("maximumOperationCountは0以上にしてください。");
        if (simultaneousGoalHoldSeconds < 0f)
            messages.Add("simultaneousGoalHoldSecondsは0以上にしてください。");
        if (stoppedVelocityThreshold < 0f)
            messages.Add("stoppedVelocityThresholdは0以上にしてください。");
        if (stoppedDurationSeconds < 0f)
            messages.Add("stoppedDurationSecondsは0以上にしてください。");

        HashSet<string> switchIds = new HashSet<string>();
        if (requiredSwitches == null) requiredSwitches = new List<RequiredSwitchCondition>();
        for (int index = 0; index < requiredSwitches.Count; index++)
        {
            RequiredSwitchCondition condition = requiredSwitches[index];
            if (condition == null || string.IsNullOrWhiteSpace(condition.switchId))
            {
                messages.Add("requiredSwitchに空のswitchIdがあります。");
                continue;
            }
            if (!switchIds.Add(condition.switchId.Trim()))
                messages.Add("switchIdが重複しています: " + condition.switchId);
        }

        HashSet<string> gimmickIds = new HashSet<string>();
        if (requiredGimmicks == null) requiredGimmicks = new List<RequiredGimmickCondition>();
        for (int index = 0; index < requiredGimmicks.Count; index++)
        {
            RequiredGimmickCondition condition = requiredGimmicks[index];
            if (condition == null || string.IsNullOrWhiteSpace(condition.gimmickId))
            {
                messages.Add("requiredGimmickに空のgimmickIdがあります。");
                continue;
            }
            if (!gimmickIds.Add(condition.gimmickId.Trim()))
                messages.Add("gimmickIdが重複しています: " + condition.gimmickId);
        }

        return messages;
    }
}
