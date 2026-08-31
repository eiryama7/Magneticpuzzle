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
    private Goalcontroll goalController;
    private bool snapshotCaptured;
    private bool attemptFinished;
    private float elapsedTime;
    private float stoppedTime;

    public static MagneticPuzzleSession Active { get; private set; }
    public float ElapsedTime => elapsedTime;
    public int OperationCount { get; private set; }
    public bool HasStartedAttempt { get; private set; }
    public bool IsFinished => attemptFinished;

    private void Awake()
    {
        if (!IsPlayableStage(SceneManager.GetActiveScene().name))
        {
            enabled = false;
            return;
        }

        Active = this;
        goalController = FindFirstObjectByType<Goalcontroll>();
    }

    private void Start()
    {
        BeginStage();
    }

    private void OnDestroy()
    {
        if (Active == this)
        {
            Active = null;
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
        elapsedTime += Time.deltaTime;

        if (PlayerControler.Playing && 時間切れ判定を有効にする && 制限時間 > 0f && elapsedTime >= 制限時間)
        {
            Fail("時間切れです");
            return;
        }

        if (!PlayerControler.Playing || PlayerControler.CurrentState != PlayerControler.GameState.Playing)
        {
            return;
        }

        GameObject[] targets = GetBallObjects();
        for (int index = 0; index < targets.Length; index++)
        {
            GameObject target = targets[index];
            if (target == null)
            {
                continue;
            }

            if (target.transform.position.y < fall判定Y座標)
            {
                Fail("ボールが落下しました");
                return;
            }
        }

        if (停止判定を有効にする && IsAllActiveBallsStopped(targets))
        {
            stoppedTime += Time.deltaTime;
            if (stoppedTime >= 停止継続秒数)
            {
                Fail("ボールが停止しました");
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
        BeginStage();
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
        elapsedTime = 0f;
        OperationCount = 0;
        stoppedTime = 0f;
    }

    /// <summary>配置・移動・削除など、実際のプレイヤー操作を1回加算します。</summary>
    public void RegisterOperation()
    {
        if (HasStartedAttempt && !attemptFinished)
        {
            OperationCount++;
        }
    }

    public void MarkFinished()
    {
        attemptFinished = true;
    }

    /// <summary>開始前の状態へ戻し、次の開始で再びスナップショットを取れるようにします。</summary>
    public void RestoreBeforeStart()
    {
        PlayerControler.ResetSimulationState();
        PlayerControler.electromagnetic = false;
        attemptFinished = false;
        HasStartedAttempt = true;
        elapsedTime = 0f;
        OperationCount = 0;
        stoppedTime = 0f;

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

    private void AddSnapshot(GameObject target, HashSet<GameObject> capturedObjects)
    {
        if (target != null && capturedObjects.Add(target))
        {
            startSnapshot.Add(new PartSnapshot(target));
        }
    }

    public void Fail(string reason)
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
        if (string.IsNullOrWhiteSpace(sceneName) || !sceneName.StartsWith("1-"))
        {
            return false;
        }

        if (!int.TryParse(sceneName.Substring(2), out int stageNumber))
        {
            return false;
        }

        // 1-7、1-8はテスト用のため新機能を自動追加しません。
        return stageNumber >= 1 && stageNumber <= 6;
    }

    private bool IsAllActiveBallsStopped(GameObject[] targets)
    {
        bool hasActiveBall = false;
        bool allStopped = true;
        for (int index = 0; index < targets.Length; index++)
        {
            GameObject target = targets[index];
            if (target == null || (goalController != null && goalController.IsTargetInGoal(target)))
            {
                continue;
            }

            hasActiveBall = true;
            Rigidbody body = target.GetComponent<Rigidbody>();
            if (body == null || body.linearVelocity.magnitude > 停止とみなす速度)
            {
                allStopped = false;
                break;
            }
        }

        return hasActiveBall && allStopped;
    }

    private static GameObject[] GetBallObjects()
    {
        List<GameObject> targets = new List<GameObject>();
        AddTargetsWithTag(targets, "Fe");
        AddTargetsWithTag(targets, "beachball");
        AddTargetsWithTag(targets, "Superball");
        return targets.ToArray();
    }

    private static void AddTargetsWithTag(List<GameObject> targets, string tag)
    {
        try
        {
            GameObject[] taggedObjects = GameObject.FindGameObjectsWithTag(tag);
            for (int index = 0; index < taggedObjects.Length; index++)
            {
                if (!targets.Contains(taggedObjects[index]))
                {
                    targets.Add(taggedObjects[index]);
                }
            }
        }
        catch (UnityException)
        {
            // タグが未登録の派生ステージでも、他の判定は継続します。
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
