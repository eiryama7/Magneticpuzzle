using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// StageRuleConfigを1回の試行へ適用し、すべてのルール状態を一元管理します。
/// 既存シーンにStageRuleProviderがなければ、このコンポーネントはゲームへ影響しません。
/// </summary>
public class StageRuleRuntime : MonoBehaviour
{
    private readonly Dictionary<string, bool> switchStates = new Dictionary<string, bool>();
    private readonly Dictionary<string, bool> switchEverActivated = new Dictionary<string, bool>();
    private readonly HashSet<string> switchReleaseViolations = new HashSet<string>();
    private readonly Dictionary<string, bool> gimmickStates = new Dictionary<string, bool>();
    private readonly Dictionary<string, bool> gimmickEverActivated = new Dictionary<string, bool>();
    private readonly HashSet<string> gimmickDeactivationViolations = new HashSet<string>();

    private StageRuleConfig config;
    private string sceneName;
    private bool initialized;
    private bool configurationError;
    private bool timerRunning;
    private bool simulationStarted;
    private bool attemptFinished;
    private bool challengeCompleted;
    private bool resetting;
    private bool allBallsInGoal;
    private float simultaneousGoalHoldElapsed;
    private float elapsedTime;
    private int operationCount;
    private int magnetCount;
    private float currentWeight;
    private RuleViolationCode failureCode;
    private string failureMessage;
    private int lastNotifiedTimeDecisecond = -1;
    private int lastNotifiedGoalHoldDecisecond = -1;

    public static StageRuleRuntime Active { get; private set; }

    public StageRuleConfig Config => config;
    public bool IsInitialized => initialized;
    public bool HasConfigurationError => configurationError;
    public bool IsRulesEnabled => config != null && config.rulesEnabled;
    public bool TimerRunning => timerRunning;
    public bool SimulationStarted => simulationStarted;
    public bool IsFinished => attemptFinished;
    public bool ChallengeCompleted => challengeCompleted;
    public bool IsResetting => resetting;
    public float ElapsedTime => elapsedTime;
    public float SimultaneousGoalHoldElapsed => simultaneousGoalHoldElapsed;
    public int OperationCount => operationCount;
    public int MagnetCount => magnetCount;
    public float CurrentWeight => currentWeight;
    public RuleViolationCode FailureCode => failureCode;
    public string FailureMessage => failureMessage ?? string.Empty;

    public event Action StateChanged;
    public event Action<RuleViolationCode, string> FailureRequested;

    private void Awake()
    {
        if (Active == null || Active == this)
        {
            Active = this;
        }
    }

    private void OnDestroy()
    {
        if (Active == this)
        {
            Active = null;
        }
    }

    /// <summary>StageRuleProviderから呼び出す初期化入口です。</summary>
    public void Initialize(StageRuleConfig ruleConfig, string activeSceneName)
    {
        config = ruleConfig;
        sceneName = activeSceneName ?? string.Empty;
        initialized = true;
        configurationError = false;

        if (config != null)
        {
            List<string> validationMessages = config.GetValidationMessages();
            configurationError = validationMessages.Count > 0;
            if (!string.IsNullOrWhiteSpace(config.stageId) &&
                !string.Equals(config.stageId.Trim(), sceneName.Trim(), StringComparison.Ordinal))
            {
                configurationError = true;
                Debug.LogError("StageRuleConfigのstageIdとシーン名が一致しません。Config=" +
                    config.stageId + ", Scene=" + sceneName, config);
            }
        }

        if (configurationError && config != null)
        {
            Debug.LogError("ステージルール設定にエラーがあります: " + config.name, config);
        }

        ResetConditionState();
        BeginStage();
        if (!resetting) StateChanged?.Invoke();
    }

    /// <summary>シーン内の必須IDの存在と重複を起動時に検証します。</summary>
    public void ValidateSceneRequirements()
    {
        if (!initialized || config == null || !config.rulesEnabled)
        {
            return;
        }

        HashSet<string> switchIds = new HashSet<string>();
        HashSet<string> gimmickIds = new HashSet<string>();
        MonoBehaviour[] components = FindObjectsByType<MonoBehaviour>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int index = 0; index < components.Length; index++)
        {
            MonoBehaviour component = components[index];
            if (component is IStageRuleSwitchSource switchSource)
            {
                string id = SafeId(switchSource.SwitchId);
                if (!string.IsNullOrEmpty(id) && !switchIds.Add(id))
                {
                    ReportSceneConfigurationError("シーン内のswitchIdが重複しています: " + id, component);
                }
            }
            if (component is IStageRuleGimmickSource gimmickSource)
            {
                string id = SafeId(gimmickSource.GimmickId);
                if (!string.IsNullOrEmpty(id) && !gimmickIds.Add(id))
                {
                    ReportSceneConfigurationError("シーン内のgimmickIdが重複しています: " + id, component);
                }
            }
        }

        for (int index = 0; index < config.requiredSwitches.Count; index++)
        {
            RequiredSwitchCondition condition = config.requiredSwitches[index];
            string id = condition != null ? SafeId(condition.switchId) : string.Empty;
            if (!string.IsNullOrEmpty(id) && !switchIds.Contains(id))
            {
                ReportSceneConfigurationError("requiredSwitchがシーンに存在しません: " + id, config);
            }
        }
        for (int index = 0; index < config.requiredGimmicks.Count; index++)
        {
            RequiredGimmickCondition condition = config.requiredGimmicks[index];
            string id = condition != null ? SafeId(condition.gimmickId) : string.Empty;
            if (!string.IsNullOrEmpty(id) && !gimmickIds.Contains(id))
            {
                ReportSceneConfigurationError("requiredGimmickがシーンに存在しません: " + id, config);
            }
        }

        if (configurationError)
        {
            StateChanged?.Invoke();
        }
    }

    public void BeginStage()
    {
        elapsedTime = 0f;
        operationCount = 0;
        magnetCount = 0;
        currentWeight = 0f;
        simultaneousGoalHoldElapsed = 0f;
        allBallsInGoal = false;
        timerRunning = IsRulesEnabled && config.timerStartTiming == TimerStartTiming.StageLoaded;
        simulationStarted = false;
        attemptFinished = false;
        challengeCompleted = false;
        failureCode = RuleViolationCode.None;
        failureMessage = string.Empty;
        lastNotifiedTimeDecisecond = 0;
        lastNotifiedGoalHoldDecisecond = 0;
        ResetConditionState();
        if (!resetting) StateChanged?.Invoke();
    }

    public void BeginSimulation()
    {
        if (!initialized || attemptFinished)
        {
            return;
        }

        simulationStarted = true;
        if (IsRulesEnabled && config.timerStartTiming == TimerStartTiming.SimulationStarted)
        {
            timerRunning = true;
        }

        if (IsRulesEnabled && config.useWeightLimit &&
            config.weightLimitBehavior == WeightLimitBehavior.FailOnSimulationStart &&
            currentWeight > config.maximumWeight)
        {
            RequestFailure(RuleViolationCode.WeightExceeded, "重量上限を超えています");
        }

        StateChanged?.Invoke();
    }

    /// <summary>Time.deltaTimeを受け取り、時間制限と同時ゴール保持時間を進めます。</summary>
    public void Tick(float deltaTime)
    {
        if (!initialized || attemptFinished || deltaTime <= 0f)
        {
            return;
        }

        if (timerRunning)
        {
            elapsedTime += deltaTime;
            if (IsRulesEnabled && config.useTimeLimit && elapsedTime >= config.timeLimitSeconds)
            {
                elapsedTime = Mathf.Min(elapsedTime, Mathf.Max(0f, config.timeLimitSeconds));
                RequestFailure(RuleViolationCode.TimeExpired, "制限時間を超えました");
                return;
            }

            int currentDecisecond = Mathf.FloorToInt(elapsedTime * 10f);
            if (currentDecisecond != lastNotifiedTimeDecisecond)
            {
                lastNotifiedTimeDecisecond = currentDecisecond;
                StateChanged?.Invoke();
            }
        }
    }

    /// <summary>Goalcontrollから呼び出し、同時ゴールの保持時間だけを進めます。</summary>
    public void TickGoalHold(float deltaTime)
    {
        if (!initialized || attemptFinished || !IsRulesEnabled ||
            !config.requireAllBallsSimultaneously || deltaTime <= 0f)
        {
            return;
        }

        if (allBallsInGoal)
        {
            simultaneousGoalHoldElapsed += deltaTime;
            int currentDecisecond = Mathf.FloorToInt(simultaneousGoalHoldElapsed * 10f);
            if (currentDecisecond != lastNotifiedGoalHoldDecisecond)
            {
                lastNotifiedGoalHoldDecisecond = currentDecisecond;
                StateChanged?.Invoke();
            }
        }
        else if (simultaneousGoalHoldElapsed > 0f)
        {
            simultaneousGoalHoldElapsed = 0f;
            lastNotifiedGoalHoldDecisecond = 0;
            StateChanged?.Invoke();
        }
    }

    public RuleCheckResult CanPlaceMagnet(int currentCount, float currentWeightBeforePlacement, float addedWeight)
    {
        if (!initialized || !IsRulesEnabled)
        {
            return RuleCheckResult.Allowed();
        }

        if (configurationError)
        {
            return RuleCheckResult.Denied(RuleViolationCode.InvalidStageConfiguration,
                "ステージ設定にエラーがあります", false);
        }

        if (config.useMaximumMagnetCount && currentCount >= config.maximumMagnetCount)
        {
            return RuleCheckResult.Denied(RuleViolationCode.MagnetCountExceeded,
                "磁石は最大" + config.maximumMagnetCount + "本までです", false);
        }

        if (float.IsNaN(addedWeight) || float.IsInfinity(addedWeight) ||
            float.IsNaN(currentWeightBeforePlacement) || float.IsInfinity(currentWeightBeforePlacement))
        {
            return RuleCheckResult.Denied(RuleViolationCode.InvalidStageConfiguration,
                "重量を判定できません", false);
        }

        if (config.useWeightLimit && config.weightLimitBehavior == WeightLimitBehavior.BlockPlacement &&
            currentWeightBeforePlacement + addedWeight > config.maximumWeight)
        {
            return RuleCheckResult.Denied(RuleViolationCode.WeightExceeded,
                "重量上限を超えています", false);
        }

        return RuleCheckResult.Allowed();
    }

    public RuleCheckResult CanPerformOperation(OperationType operationType)
    {
        if (!initialized || !IsRulesEnabled || !config.useOperationLimit)
        {
            return RuleCheckResult.Allowed();
        }

        if (configurationError)
        {
            return RuleCheckResult.Denied(RuleViolationCode.InvalidStageConfiguration,
                "ステージ設定にエラーがあります", false);
        }

        if (config.operationLimitBehavior == OperationLimitBehavior.ValidateOnGoal)
        {
            return RuleCheckResult.Allowed();
        }

        if (operationCount >= config.maximumOperationCount)
        {
            bool shouldFail = config.operationLimitBehavior == OperationLimitBehavior.FailImmediately;
            return RuleCheckResult.Denied(RuleViolationCode.OperationLimitExceeded,
                shouldFail ? "操作回数を超えました" : "残り操作回数がありません", shouldFail);
        }

        return RuleCheckResult.Allowed();
    }

    public RuleCheckResult CanReset()
    {
        if (!initialized || !IsRulesEnabled || !config.prohibitReset)
        {
            return RuleCheckResult.Allowed();
        }

        return RuleCheckResult.Denied(RuleViolationCode.ResetProhibited,
            "このステージではリセットできません", false);
    }

    public void NotifyOperation(OperationType operationType)
    {
        if (!initialized || attemptFinished || resetting)
        {
            return;
        }

        operationCount++;
        if (IsRulesEnabled && config.timerStartTiming == TimerStartTiming.FirstPlayerOperation &&
            !timerRunning)
        {
            timerRunning = true;
        }

        StateChanged?.Invoke();
    }

    public void NotifyMagnetCountChanged(int count)
    {
        if (resetting) return;
        int safeCount = Mathf.Max(0, count);
        if (magnetCount == safeCount) return;
        magnetCount = safeCount;
        StateChanged?.Invoke();
    }

    public void NotifyWeightChanged(float weight)
    {
        if (resetting) return;
        float safeWeight = float.IsNaN(weight) || float.IsInfinity(weight) ? 0f : Mathf.Max(0f, weight);
        if (Mathf.Approximately(currentWeight, safeWeight)) return;
        currentWeight = safeWeight;
        StateChanged?.Invoke();
    }

    public void NotifyAllBallsInGoal(bool allInGoal)
    {
        if (resetting) return;
        if (allBallsInGoal == allInGoal) return;
        allBallsInGoal = allInGoal;
        if (!allInGoal)
        {
            simultaneousGoalHoldElapsed = 0f;
            lastNotifiedGoalHoldDecisecond = 0;
        }
        StateChanged?.Invoke();
    }

    /// <summary>ゴール条件が一時的に未達になったとき、保持時間だけを初期化します。</summary>
    public void ResetGoalHold()
    {
        if (resetting) return;
        if (!allBallsInGoal && simultaneousGoalHoldElapsed <= 0f) return;
        allBallsInGoal = false;
        simultaneousGoalHoldElapsed = 0f;
        lastNotifiedGoalHoldDecisecond = 0;
        StateChanged?.Invoke();
    }

    public void NotifySwitchStateChanged(string switchId, bool active)
    {
        if (resetting) return;
        if (string.IsNullOrWhiteSpace(switchId)) return;
        string safeId = switchId.Trim();
        if (switchStates.TryGetValue(safeId, out bool currentState) && currentState == active)
        {
            return;
        }
        switchStates[safeId] = active;
        if (active)
        {
            switchEverActivated[safeId] = true;
        }
        else if (switchEverActivated.TryGetValue(safeId, out bool wasActive) && wasActive &&
            IsSwitchRequiredToRemainActive(safeId))
        {
            switchReleaseViolations.Add(safeId);
        }
        StateChanged?.Invoke();
    }

    public void NotifyGimmickStateChanged(string gimmickId, bool active)
    {
        if (resetting) return;
        if (string.IsNullOrWhiteSpace(gimmickId)) return;
        string safeId = gimmickId.Trim();
        if (gimmickStates.TryGetValue(safeId, out bool currentState) && currentState == active)
        {
            return;
        }
        gimmickStates[safeId] = active;
        if (active)
        {
            gimmickEverActivated[safeId] = true;
        }
        else if (gimmickEverActivated.TryGetValue(safeId, out bool wasActive) && wasActive &&
            IsGimmickRequiredToRemainActive(safeId))
        {
            gimmickDeactivationViolations.Add(safeId);
        }
        StateChanged?.Invoke();
    }

    public GoalValidationResult ValidateGoal()
    {
        GoalValidationResult result = GoalValidationResult.Success();
        if (!initialized || !IsRulesEnabled)
        {
            return result;
        }

        if (configurationError)
        {
            result.canClear = false;
            result.shouldFail = true;
            result.violationCode = RuleViolationCode.InvalidStageConfiguration;
            result.message = "ステージ設定にエラーがあります";
            return result;
        }

        if (failureCode != RuleViolationCode.None)
        {
            result.canClear = false;
            result.shouldFail = true;
            result.violationCode = failureCode;
            result.message = failureMessage;
            return result;
        }

        if (config.requireExactMagnetCountOnClear && magnetCount != config.requiredMagnetCountOnClear)
        {
            AddIncomplete(ref result, RuleViolationCode.RequiredMagnetCountNotMet,
                "クリアには磁石が" + config.requiredMagnetCountOnClear + "本必要です", "magnet-count");
        }

        if (config.useWeightLimit && config.weightLimitBehavior == WeightLimitBehavior.ValidateOnGoal &&
            currentWeight > config.maximumWeight)
        {
            AddIncomplete(ref result, RuleViolationCode.WeightExceeded, "重量上限を超えています", "weight");
        }

        if (config.useOperationLimit && config.operationLimitBehavior == OperationLimitBehavior.ValidateOnGoal &&
            operationCount > config.maximumOperationCount)
        {
            AddIncomplete(ref result, RuleViolationCode.OperationLimitExceeded,
                "操作回数を超えました", "operations");
        }

        if (config.requireAllBallsSimultaneously &&
            (!allBallsInGoal || simultaneousGoalHoldElapsed + 0.0001f < config.simultaneousGoalHoldSeconds))
        {
            AddIncomplete(ref result, RuleViolationCode.BallsNotSimultaneous,
                "すべてのボールを同時にゴールへ入れてください", "all-balls");
        }

        for (int index = 0; index < config.requiredSwitches.Count; index++)
        {
            RequiredSwitchCondition condition = config.requiredSwitches[index];
            if (condition == null || !condition.mustBeActivated) continue;
            string id = SafeId(condition.switchId);
            bool ever = GetValue(switchEverActivated, id);
            bool active = GetValue(switchStates, id);
            bool mustRemain = condition.mustRemainActiveAfterActivation || config.requireSwitchNeverReleased;
            if (mustRemain && switchReleaseViolations.Contains(id))
            {
                AddViolation(ref result, RuleViolationCode.SwitchWasReleased,
                    "スイッチ「" + DisplayName(condition.displayName) + "」が途中で解除されました", id);
            }
            else if (!ever)
            {
                AddIncomplete(ref result, RuleViolationCode.RequiredSwitchNotActivated,
                    "スイッチ「" + DisplayName(condition.displayName) + "」を作動させてください", id);
            }
            else if (mustRemain && !active)
            {
                AddViolation(ref result, RuleViolationCode.SwitchWasReleased,
                    "スイッチ「" + DisplayName(condition.displayName) + "」が解除されています", id);
            }
        }

        for (int index = 0; index < config.requiredGimmicks.Count; index++)
        {
            RequiredGimmickCondition condition = config.requiredGimmicks[index];
            if (condition == null) continue;
            string id = SafeId(condition.gimmickId);
            bool ever = GetValue(gimmickEverActivated, id);
            bool active = GetValue(gimmickStates, id);
            if (condition.requirementMode == GimmickRequirementMode.NeverDeactivatedAfterActivation &&
                gimmickDeactivationViolations.Contains(id))
            {
                AddViolation(ref result, RuleViolationCode.RequiredGimmickWasDeactivated,
                    "ギミック「" + DisplayName(condition.displayName) + "」が途中で解除されました", id);
            }
            else if (!ever)
            {
                AddIncomplete(ref result, RuleViolationCode.RequiredGimmickNotActivated,
                    "ギミック「" + DisplayName(condition.displayName) + "」を先に作動させてください", id);
            }
            else if (condition.requirementMode == GimmickRequirementMode.ActiveAtGoal && !active)
            {
                AddIncomplete(ref result, RuleViolationCode.RequiredGimmickNotActive,
                    "ギミック「" + DisplayName(condition.displayName) + "」を作動状態にしてください", id);
            }
        }

        if (result.incompleteConditions.Count > 0 || result.shouldFail)
        {
            result.canClear = false;
            if (string.IsNullOrWhiteSpace(result.message))
            {
                result.message = result.incompleteConditions[0].message;
            }
        }
        return result;
    }

    public void MarkCompleted()
    {
        challengeCompleted = true;
        attemptFinished = true;
        StateChanged?.Invoke();
    }

    public void MarkFinished()
    {
        attemptFinished = true;
        StateChanged?.Invoke();
    }

    public void RequestFailure(RuleViolationCode code, string message)
    {
        if (attemptFinished || failureCode != RuleViolationCode.None)
        {
            return;
        }

        failureCode = code;
        failureMessage = message ?? string.Empty;
        attemptFinished = true;
        FailureRequested?.Invoke(code, failureMessage);
        StateChanged?.Invoke();
    }

    public void ResetAttempt()
    {
        BeginStage();
    }

    public void BeginReset()
    {
        resetting = true;
    }

    public void EndReset()
    {
        resetting = false;
        StateChanged?.Invoke();
    }

    public StageRuleSnapshot GetSnapshot()
    {
        float remainingTime = -1f;
        int remainingOperations = -1;
        int maximumMagnetCount = -1;
        float maximumWeight = -1f;
        if (IsRulesEnabled)
        {
            if (config.useTimeLimit) remainingTime = Mathf.Max(0f, config.timeLimitSeconds - elapsedTime);
            if (config.useOperationLimit) remainingOperations = Mathf.Max(0, config.maximumOperationCount - operationCount);
            if (config.useMaximumMagnetCount) maximumMagnetCount = config.maximumMagnetCount;
            if (config.useWeightLimit) maximumWeight = config.maximumWeight;
        }

        return new StageRuleSnapshot
        {
            elapsedTime = elapsedTime,
            remainingTime = remainingTime,
            operationCount = operationCount,
            remainingOperations = remainingOperations,
            magnetCount = magnetCount,
            maximumMagnetCount = maximumMagnetCount,
            currentWeight = currentWeight,
            maximumWeight = maximumWeight,
            timerRunning = timerRunning,
            simulationStarted = simulationStarted,
            isFinished = attemptFinished,
            challengeCompleted = challengeCompleted,
            ruleProgress = BuildRuleProgress()
        };
    }

    private void ResetConditionState()
    {
        switchStates.Clear();
        switchEverActivated.Clear();
        switchReleaseViolations.Clear();
        gimmickStates.Clear();
        gimmickEverActivated.Clear();
        gimmickDeactivationViolations.Clear();
        if (config == null) return;
        for (int index = 0; index < config.requiredSwitches.Count; index++)
        {
            RequiredSwitchCondition condition = config.requiredSwitches[index];
            if (condition != null && !string.IsNullOrWhiteSpace(condition.switchId))
                switchStates[condition.switchId.Trim()] = false;
        }
        for (int index = 0; index < config.requiredGimmicks.Count; index++)
        {
            RequiredGimmickCondition condition = config.requiredGimmicks[index];
            if (condition != null && !string.IsNullOrWhiteSpace(condition.gimmickId))
                gimmickStates[condition.gimmickId.Trim()] = false;
        }
    }

    private List<RuleProgressItem> BuildRuleProgress()
    {
        List<RuleProgressItem> progress = new List<RuleProgressItem>();
        if (!IsRulesEnabled) return progress;
        if (configurationError)
        {
            progress.Add(new RuleProgressItem
            {
                id = "configuration",
                displayName = "ステージ設定",
                status = RuleProgressStatus.Invalid,
                message = "ステージ設定にエラーがあります"
            });
            return progress;
        }

        if (config.useMaximumMagnetCount)
            progress.Add(MakeProgress("magnet-limit", "磁石数", magnetCount <= config.maximumMagnetCount ?
                RuleProgressStatus.Completed : RuleProgressStatus.Violated,
                magnetCount + "/" + config.maximumMagnetCount));
        if (config.requireExactMagnetCountOnClear)
            progress.Add(MakeProgress("magnet-required", "必要磁石数", magnetCount == config.requiredMagnetCountOnClear ?
                RuleProgressStatus.Completed : RuleProgressStatus.Incomplete,
                magnetCount + "/" + config.requiredMagnetCountOnClear));
        if (config.useWeightLimit)
            progress.Add(MakeProgress("weight", "重量", currentWeight <= config.maximumWeight ?
                RuleProgressStatus.Completed : RuleProgressStatus.Violated,
                currentWeight.ToString("F2") + "/" + config.maximumWeight.ToString("F2") + " kg"));
        if (config.useTimeLimit)
            progress.Add(MakeProgress("time", "制限時間", failureCode == RuleViolationCode.TimeExpired ?
                RuleProgressStatus.Violated : RuleProgressStatus.InProgress,
                Mathf.Max(0f, config.timeLimitSeconds - elapsedTime).ToString("F1") + " 秒"));
        if (config.useOperationLimit)
            progress.Add(MakeProgress("operations", "操作回数", operationCount <= config.maximumOperationCount ?
                RuleProgressStatus.InProgress : RuleProgressStatus.Violated,
                operationCount + "/" + config.maximumOperationCount));
        if (config.requireAllBallsSimultaneously)
            progress.Add(MakeProgress("all-balls", "同時ゴール", allBallsInGoal ?
                RuleProgressStatus.InProgress : RuleProgressStatus.Incomplete,
                allBallsInGoal ? simultaneousGoalHoldElapsed.ToString("F1") + " 秒" : "未達成"));

        if (config.showSwitchProgress)
        {
            for (int index = 0; index < config.requiredSwitches.Count; index++)
            {
                RequiredSwitchCondition condition = config.requiredSwitches[index];
                if (condition == null) continue;
                string id = SafeId(condition.switchId);
                bool ever = GetValue(switchEverActivated, id);
                bool active = GetValue(switchStates, id);
                bool remain = condition.mustRemainActiveAfterActivation || config.requireSwitchNeverReleased;
                RuleProgressStatus status = !ever ? RuleProgressStatus.Incomplete :
                    (remain && switchReleaseViolations.Contains(id) ? RuleProgressStatus.Violated :
                    (remain && !active ? RuleProgressStatus.InProgress : RuleProgressStatus.Completed));
                progress.Add(MakeProgress(id, DisplayName(condition.displayName), status,
                    status == RuleProgressStatus.Completed ? "達成" : "未達成", RuleProgressKind.Switch));
            }
        }

        if (config.showGimmickProgress)
        {
            for (int index = 0; index < config.requiredGimmicks.Count; index++)
            {
                RequiredGimmickCondition condition = config.requiredGimmicks[index];
                if (condition == null) continue;
                string id = SafeId(condition.gimmickId);
                bool ever = GetValue(gimmickEverActivated, id);
                bool active = GetValue(gimmickStates, id);
                RuleProgressStatus status;
                if (!ever) status = RuleProgressStatus.Incomplete;
                else if (condition.requirementMode == GimmickRequirementMode.NeverDeactivatedAfterActivation &&
                    gimmickDeactivationViolations.Contains(id)) status = RuleProgressStatus.Violated;
                else if (condition.requirementMode == GimmickRequirementMode.ActiveAtGoal && !active)
                    status = RuleProgressStatus.InProgress;
                else status = RuleProgressStatus.Completed;
                progress.Add(MakeProgress(id, DisplayName(condition.displayName), status,
                    status == RuleProgressStatus.Completed ? "達成" : "未達成", RuleProgressKind.Gimmick));
            }
        }
        return progress;
    }

    private bool IsSwitchRequiredToRemainActive(string switchId)
    {
        if (config == null) return false;
        for (int index = 0; index < config.requiredSwitches.Count; index++)
        {
            RequiredSwitchCondition condition = config.requiredSwitches[index];
            if (condition != null && SafeId(condition.switchId) == switchId)
                return condition.mustBeActivated && (condition.mustRemainActiveAfterActivation || config.requireSwitchNeverReleased);
        }
        return false;
    }

    private bool IsGimmickRequiredToRemainActive(string gimmickId)
    {
        if (config == null) return false;
        for (int index = 0; index < config.requiredGimmicks.Count; index++)
        {
            RequiredGimmickCondition condition = config.requiredGimmicks[index];
            if (condition != null && SafeId(condition.gimmickId) == gimmickId)
                return condition.requirementMode == GimmickRequirementMode.NeverDeactivatedAfterActivation;
        }
        return false;
    }

    private static bool GetValue(Dictionary<string, bool> values, string id)
    {
        return !string.IsNullOrEmpty(id) && values.TryGetValue(id, out bool value) && value;
    }

    private static string SafeId(string id)
    {
        return (id ?? string.Empty).Trim();
    }

    private static string DisplayName(string displayName)
    {
        return string.IsNullOrWhiteSpace(displayName) ? "名称未設定" : displayName.Trim();
    }

    private static RuleProgressItem MakeProgress(string id, string displayName, RuleProgressStatus status, string message,
        RuleProgressKind kind = RuleProgressKind.Rule)
    {
        return new RuleProgressItem { id = id, displayName = displayName, kind = kind, status = status, message = message };
    }

    private void ReportSceneConfigurationError(string message, UnityEngine.Object context)
    {
        configurationError = true;
        Debug.LogError(message, context);
    }

    private static void AddIncomplete(ref GoalValidationResult result, RuleViolationCode code, string message, string id)
    {
        result.incompleteConditions.Add(new RuleProgressItem
        {
            id = id,
            displayName = message,
            status = RuleProgressStatus.Incomplete,
            message = message
        });
        if (string.IsNullOrWhiteSpace(result.message))
        {
            result.violationCode = code;
            result.message = message;
        }
    }

    private static void AddViolation(ref GoalValidationResult result, RuleViolationCode code, string message, string id)
    {
        result.incompleteConditions.Add(new RuleProgressItem
        {
            id = id,
            displayName = message,
            status = RuleProgressStatus.Violated,
            message = message
        });
        if (!result.shouldFail)
        {
            result.shouldFail = true;
            result.violationCode = code;
            result.message = message;
        }
    }
}
