using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 1回の挑戦に必要な時間・操作数・開始前状態を管理します。
/// 失敗判定もここへ集約し、既存の物理スクリプトとは独立して動かします。
/// </summary>
public class MagneticPuzzleSession : MonoBehaviour
{
    [Header("失敗判定")]
    [Tooltip("このY座標より下へ落ちると失敗です。")]
    [SerializeField] private float fall判定Y座標 = -10f;
    [Tooltip("ボール停止による失敗判定を使います。")]
    [SerializeField] private bool 停止判定を有効にする = true;
    [Tooltip("この速度以下を停止とみなします。")]
    [SerializeField, Min(0f)] private float 停止とみなす速度 = 0.05f;
    [Tooltip("停止状態がこの秒数続くと失敗です。")]
    [SerializeField, Min(0.1f)] private float 停止継続秒数 = 5f;
    [Tooltip("制限時間を秒で指定します。0以下なら無制限です。")]
    [SerializeField, Min(0f)] private float 制限時間 = 0f;
    [Tooltip("制限時間による失敗判定を使います。")]
    [SerializeField] private bool 時間切れ判定を有効にする = false;

    private readonly List<PartSnapshot> startSnapshot = new List<PartSnapshot>();
    private readonly List<GameObject> ballTargets = new List<GameObject>();
    private Goalcontroll goalController;
    private StageRuleRuntime stageRuleRuntime;
    private bool snapshotCaptured;
    private bool attemptFinished;
    private bool missingBallWarningShown;
    private bool runtimeWasInitializedBeforeSession;
    private float legacyElapsedTime;
    private int legacyOperationCount;
    private float stoppedTime;

    public static MagneticPuzzleSession Active { get; private set; }
    public float ElapsedTime => RulesActive ? stageRuleRuntime.ElapsedTime : legacyElapsedTime;
    public int OperationCount => RulesActive ? stageRuleRuntime.OperationCount : legacyOperationCount;
    public bool HasStartedAttempt { get; private set; }
    public bool IsFinished => attemptFinished;

    private bool RulesActive => stageRuleRuntime != null &&
        stageRuleRuntime.IsInitialized && stageRuleRuntime.IsRulesEnabled;

    private void Awake()
    {
        if (!IsPlayableStage(SceneManager.GetActiveScene().name))
        {
            enabled = false;
            return;
        }

        Active = this;
        goalController = FindFirstObjectByType<Goalcontroll>();
        stageRuleRuntime = StageRuleProvider.Active != null ? StageRuleProvider.Active.Runtime : null;
        if (stageRuleRuntime != null)
        {
            runtimeWasInitializedBeforeSession = stageRuleRuntime.IsInitialized;
            stageRuleRuntime.FailureRequested += OnRuleFailureRequested;
        }
    }

    private void Start()
    {
        CacheBallTargets();
        BeginStage();
    }

    private void OnDestroy()
    {
        if (Active == this)
        {
            Active = null;
        }

        if (stageRuleRuntime != null)
        {
            stageRuleRuntime.FailureRequested -= OnRuleFailureRequested;
        }
    }

    private void Update()
    {
        if (!enabled || !HasStartedAttempt ||
            attemptFinished || MagneticPuzzleRuntimeUI.IsModalOpen)
        {
            return;
        }

        // Time.deltaTimeを使うため、一時停止・ヘルプ表示中は時間が進みません。
        if (RulesActive)
        {
            stageRuleRuntime.Tick(Time.deltaTime);
        }
        else
        {
            legacyElapsedTime += Time.deltaTime;
        }

        if (!RulesActive && PlayerControler.Playing && 時間切れ判定を有効にする && 制限時間 > 0f &&
            legacyElapsedTime >= 制限時間)
        {
            Fail("時間切れです");
            return;
        }

        if (!PlayerControler.Playing || PlayerControler.CurrentState != PlayerControler.GameState.Playing)
        {
            return;
        }

        IReadOnlyList<GameObject> targets = GetBallObjects();
        if (RulesActive && stageRuleRuntime.Config.requireAllBallsSimultaneously &&
            HasMissingBallTarget())
        {
            Fail(RuleViolationCode.InvalidStageConfiguration,
                "同時ゴールの対象ボールが実行中に消失しました");
            return;
        }
        for (int index = 0; index < targets.Count; index++)
        {
            GameObject target = targets[index];
            if (target == null)
            {
                continue;
            }

            bool useFallFailure = RulesActive ? stageRuleRuntime.Config.useFallFailure : true;
            float fallThreshold = RulesActive ? stageRuleRuntime.Config.fallThresholdY : fall判定Y座標;
            if (useFallFailure && target.transform.position.y < fallThreshold)
            {
                Fail(RuleViolationCode.BallFell, "ボールが落下しました");
                return;
            }
        }

        bool useStoppedFailure = RulesActive ? stageRuleRuntime.Config.useStoppedBallFailure : 停止判定を有効にする;
        float stoppedVelocityThreshold = RulesActive
            ? stageRuleRuntime.Config.stoppedVelocityThreshold : 停止とみなす速度;
        float stoppedDuration = RulesActive
            ? stageRuleRuntime.Config.stoppedDurationSeconds : 停止継続秒数;
        if (useStoppedFailure && IsAllActiveBallsStopped(targets, stoppedVelocityThreshold))
        {
            stoppedTime += Time.deltaTime;
            if (stoppedTime >= stoppedDuration)
            {
                Fail(RuleViolationCode.BallsStopped, "ボールが停止しました");
            }
        }
        else
        {
            stoppedTime = 0f;
        }
    }

    /// <summary>物理演算開始直前のボール・磁石・全Rigidbodyの状態を保存します。</summary>
    public void CaptureBeforeStart()
    {
        startSnapshot.Clear();
        HashSet<GameObject> capturedObjects = new HashSet<GameObject>();
        Rigidbody[] bodies = FindObjectsByType<Rigidbody>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int index = 0; index < bodies.Length; index++)
        {
            Rigidbody body = bodies[index];
            AddSnapshot(body != null ? body.gameObject : null, capturedObjects);
        }

        // Rigidbodyを持たない派生パーツも、既存のボール・磁石スクリプトを目印に保存します。
        balls[] ballParts = FindObjectsByType<balls>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int index = 0; index < ballParts.Length; index++)
        {
            AddSnapshot(ballParts[index] != null ? ballParts[index].gameObject : null, capturedObjects);
        }
        maguneto2[] magnetParts = FindObjectsByType<maguneto2>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int index = 0; index < magnetParts.Length; index++)
        {
            AddSnapshot(magnetParts[index] != null ? magnetParts[index].gameObject : null, capturedObjects);
        }

        snapshotCaptured = true;
        attemptFinished = false;
        // ルール有効時は配置操作中のタイマー・操作数をリセットしません。
        // FirstPlayerOperationなど、設定された開始タイミングを保持するためです。
        if (!RulesActive)
        {
            BeginStage();
        }
    }

    /// <summary>ステージ開始時の計測を準備します。配置前の操作も記録対象にします。</summary>
    public void BeginStage()
    {
        if (HasStartedAttempt && !attemptFinished)
        {
            return;
        }

        HasStartedAttempt = true;
        attemptFinished = false;
        legacyElapsedTime = 0f;
        legacyOperationCount = 0;
        stoppedTime = 0f;
        // ProviderがAwakeで初期化した状態（信号の初期値を含む）を、後から来るStartで消さないようにします。
        if (RulesActive && !runtimeWasInitializedBeforeSession)
        {
            stageRuleRuntime.BeginStage();
        }
        runtimeWasInitializedBeforeSession = false;
    }

    /// <summary>配置・移動・削除など、実際のプレイヤー操作を1回加算します。</summary>
    public void RegisterOperation()
    {
        RegisterOperation(OperationType.PlaceMagnet);
    }

    /// <summary>既存の引数なし入口を残した、ルール判定付きの操作登録です。</summary>
    public void RegisterOperation(OperationType operationType)
    {
        TryRegisterOperation(operationType);
    }

    public bool TryRegisterOperation(OperationType operationType)
    {
        if (!HasStartedAttempt || attemptFinished)
        {
            return false;
        }

        RuleCheckResult result = CanPerformOperation(operationType);
        if (!result.allowed)
        {
            if (result.shouldFail)
            {
                Fail(result.violationCode, result.message);
            }
            else
            {
                MagneticPuzzleRuntimeUI.Instance?.SetPreviewMessage(result.message);
            }
            return false;
        }

        if (RulesActive)
        {
            stageRuleRuntime.NotifyOperation(operationType);
        }
        else
        {
            legacyOperationCount++;
        }
        return true;
    }

    public RuleCheckResult CanPerformOperation(OperationType operationType)
    {
        return RulesActive ? stageRuleRuntime.CanPerformOperation(operationType) : RuleCheckResult.Allowed();
    }

    public bool TryBeginSimulation()
    {
        if (!RulesActive)
        {
            return true;
        }

        stageRuleRuntime.NotifyMagnetCountChanged(FindFirstObjectByType<instantiatemagumeto>()?.UserMagnetCount ?? 0);
        stageRuleRuntime.NotifyWeightChanged(PlayerControler.weights);
        stageRuleRuntime.BeginSimulation();
        return stageRuleRuntime.FailureCode == RuleViolationCode.None;
    }

    public void MarkFinished()
    {
        attemptFinished = true;
        if (RulesActive)
        {
            stageRuleRuntime.MarkFinished();
        }
    }

    /// <summary>開始前の状態へ戻し、次の開始で再びスナップショットを取れるようにします。</summary>
    public void RestoreBeforeStart()
    {
        PlayerControler.ResetSimulationState();
        PlayerControler.electromagnetic = false;
        attemptFinished = false;
        HasStartedAttempt = true;
        legacyElapsedTime = 0f;
        legacyOperationCount = 0;
        stoppedTime = 0f;
        if (RulesActive)
        {
            stageRuleRuntime.ResetAttempt();
        }

        if (!snapshotCaptured)
        {
            Time.timeScale = 1f;
            return;
        }

        for (int index = 0; index < startSnapshot.Count; index++)
        {
            startSnapshot[index].Restore();
        }

        Physics.SyncTransforms();
        Time.timeScale = 1f;
    }

    /// <summary>StageResetManagerが物理状態を復元した後に、Session側の試行状態も初期化します。</summary>
    public void ResetAttemptStateAfterExternalReset()
    {
        attemptFinished = false;
        HasStartedAttempt = true;
        legacyElapsedTime = 0f;
        legacyOperationCount = 0;
        stoppedTime = 0f;
    }

    private void AddSnapshot(GameObject target, HashSet<GameObject> capturedObjects)
    {
        if (target != null && capturedObjects.Add(target))
        {
            startSnapshot.Add(new PartSnapshot(target));
        }
    }

    public void Fail(string reason)
    {
        Fail(RuleViolationCode.None, reason);
    }

    public void Fail(RuleViolationCode code, string reason)
    {
        if (attemptFinished)
        {
            return;
        }

        if (RulesActive && code != RuleViolationCode.None)
        {
            stageRuleRuntime.RequestFailure(code, reason);
            if (attemptFinished)
            {
                return;
            }
        }

        CompleteFailure(reason);
    }

    private void OnRuleFailureRequested(RuleViolationCode code, string message)
    {
        if (!attemptFinished)
        {
            CompleteFailure(message);
        }
    }

    private void CompleteFailure(string reason)
    {
        if (attemptFinished)
        {
            return;
        }

        attemptFinished = true;
        PlayerControler.MarkFailed();
        if (goalController == null)
        {
            goalController = FindFirstObjectByType<Goalcontroll>();
        }

        if (goalController != null)
        {
            goalController.FailStage(reason);
        }
    }

    public static bool IsPlayableStage(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
        {
            return false;
        }

        // 1-7、1-8は既存のテスト用ステージのため、明示的なProviderがあっても自動拡張しません。
        if (string.Equals(sceneName, "1-7", System.StringComparison.Ordinal) ||
            string.Equals(sceneName, "1-8", System.StringComparison.Ordinal))
        {
            return false;
        }

        if (!sceneName.StartsWith("1-"))
        {
            // 新しい命名のステージは、Providerを置いた場合だけルール基盤へ参加します。
            return StageRuleProvider.Active != null;
        }

        if (!int.TryParse(sceneName.Substring(2), out int stageNumber))
        {
            return false;
        }

        return stageNumber >= 1 && stageNumber <= 6;
    }

    private bool IsAllActiveBallsStopped(IReadOnlyList<GameObject> targets, float stoppedVelocityThreshold)
    {
        bool hasActiveBall = false;
        bool allStopped = true;
        for (int index = 0; index < targets.Count; index++)
        {
            GameObject target = targets[index];
            if (target == null || (goalController != null && goalController.IsTargetInGoal(target)))
            {
                continue;
            }

            hasActiveBall = true;
            Rigidbody body = target.GetComponent<Rigidbody>();
            if (body == null)
            {
                if (!missingBallWarningShown)
                {
                    missingBallWarningShown = true;
                    Debug.LogWarning("停止判定の対象ボールにRigidbodyがないため、停止扱いにしません。", target);
                }
                allStopped = false;
                break;
            }
            if (body.linearVelocity.magnitude > stoppedVelocityThreshold)
            {
                allStopped = false;
                break;
            }
        }

        return hasActiveBall && allStopped;
    }

    private IReadOnlyList<GameObject> GetBallObjects()
    {
        return ballTargets;
    }

    private void CacheBallTargets()
    {
        ballTargets.Clear();
        Transform[] sceneTransforms = FindObjectsByType<Transform>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        HashSet<GameObject> uniqueTargets = new HashSet<GameObject>();
        for (int index = 0; index < sceneTransforms.Length; index++)
        {
            GameObject target = sceneTransforms[index].gameObject;
            if (IsBallTarget(target) && uniqueTargets.Add(target))
            {
                ballTargets.Add(target);
            }
        }
        missingBallWarningShown = false;
    }

    private bool HasMissingBallTarget()
    {
        for (int index = 0; index < ballTargets.Count; index++)
        {
            if (ballTargets[index] == null) return true;
        }
        return false;
    }

    private static bool IsBallTarget(GameObject target)
    {
        try
        {
            return target.CompareTag("Fe") || target.CompareTag("beachball") ||
                target.CompareTag("Superball");
        }
        catch (UnityException)
        {
            // タグが未登録の派生ステージでは、登録済みタグの対象だけを扱います。
            return false;
        }
    }

    private readonly struct PartSnapshot
    {
        private readonly GameObject target;
        private readonly Transform targetTransform;
        private readonly Rigidbody body;
        private readonly Vector3 position;
        private readonly Quaternion rotation;
        private readonly Vector3 localScale;
        private readonly bool activeSelf;
        private readonly bool useGravity;
        private readonly bool isKinematic;
        private readonly RigidbodyConstraints constraints;

        public PartSnapshot(GameObject target)
        {
            this.target = target;
            targetTransform = target.transform;
            body = target.GetComponent<Rigidbody>();
            position = targetTransform.position;
            rotation = targetTransform.rotation;
            localScale = targetTransform.localScale;
            activeSelf = target.activeSelf;
            useGravity = body != null && body.useGravity;
            isKinematic = body != null && body.isKinematic;
            constraints = body != null ? body.constraints : RigidbodyConstraints.None;
        }

        public void Restore()
        {
            if (target == null || targetTransform == null)
            {
                return;
            }

            if (!target.activeSelf)
            {
                target.SetActive(true);
            }

            targetTransform.SetPositionAndRotation(position, rotation);
            targetTransform.localScale = localScale;
            if (body != null)
            {
                body.isKinematic = true;
                body.position = position;
                body.rotation = rotation;
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.useGravity = useGravity;
                body.constraints = constraints;
                body.isKinematic = isKinematic;
                body.Sleep();
            }

            target.SetActive(activeSelf);
        }
    }
}
