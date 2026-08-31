using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 物理・Collider・信号・共通ギミックを、指定されたリセット種別へ戻します。
/// </summary>
[DefaultExecutionOrder(-900)]
public class StageResetManager : MonoBehaviour
{
    private readonly List<IStageResettable> resettables = new List<IStageResettable>();
    private readonly List<WorldSnapshot> stageStartSnapshots = new List<WorldSnapshot>();
    private readonly List<WorldSnapshot> simulationStartSnapshots = new List<WorldSnapshot>();
    private bool isResetting;

    public static StageResetManager Active { get; private set; }
    public bool IsResetting => isResetting;

    private void Awake()
    {
        if (Active != null && Active != this)
        {
            Debug.LogError("プレイ用シーンにはStageResetManagerを1個だけ配置してください。", this);
            enabled = false;
            return;
        }
        Active = this;
        RegisterAllResettableObjects();
    }

    private IEnumerator Start()
    {
        // 他のギミックのStartで初期信号が反映された後に、シーン初期状態を確定します。
        yield return null;
        CaptureInitialState();
    }

    private void OnDestroy()
    {
        if (Active == this) Active = null;
    }

    public void Register(IStageResettable resettable)
    {
        if (resettable != null && !resettables.Contains(resettable)) resettables.Add(resettable);
    }

    public void CaptureInitialState()
    {
        RegisterAllResettableObjects();
        stageStartSnapshots.Clear();
        CaptureWorldState(stageStartSnapshots);
        for (int index = 0; index < resettables.Count; index++)
        {
            resettables[index]?.CaptureInitialState();
        }
    }

    /// <summary>物理演算開始直前の状態を保存します。配置済み磁石も含みます。</summary>
    public void CaptureSimulationStartState()
    {
        RegisterAllResettableObjects();
        simulationStartSnapshots.Clear();
        CaptureWorldState(simulationStartSnapshots);
        for (int index = 0; index < resettables.Count; index++)
        {
            if (resettables[index] is ISimulationStartResettable resettable)
            {
                resettable.CaptureSimulationStartState();
            }
        }
    }

    public bool Reset(ResetMode mode)
    {
        if (isResetting) return false;
        StageRuleRuntime runtime = StageRuleRuntime.Active;
        RuleCheckResult resetCheck = runtime != null ? runtime.CanReset() : RuleCheckResult.Allowed();
        if (!resetCheck.allowed)
        {
            MagneticPuzzleRuntimeUI.Instance?.SetPreviewMessage(resetCheck.message);
            return false;
        }

        isResetting = true;
        runtime?.BeginReset();
        SignalRegistry.Active?.SuspendDispatch();
        PlayerControler.ResetSimulationState();

        if (mode == ResetMode.StageStart)
        {
            FindFirstObjectByType<instantiatemagumeto>()?.DeleteAllUserMagnetsForReset();
        }

        List<WorldSnapshot> snapshots = mode == ResetMode.StageStart
            ? stageStartSnapshots : simulationStartSnapshots;
        RestoreWorldState(snapshots);
        for (int index = 0; index < resettables.Count; index++)
        {
            if (mode == ResetMode.StageStart)
            {
                resettables[index]?.ResetToInitialState();
            }
            else if (resettables[index] is ISimulationStartResettable resettable)
            {
                resettable.ResetToSimulationStartState();
            }
        }

        runtime?.ResetAttempt();
        MagneticPuzzleSession.Active?.ResetAttemptStateAfterExternalReset();
        SignalRegistry.Active?.ResumeDispatch();
        Physics.SyncTransforms();
        Time.timeScale = 1f;
        isResetting = false;
        runtime?.EndReset();
        NotifyCurrentGimmickStates();
        FindFirstObjectByType<instantiatemagumeto>()?.ForceNotifyRuleMetrics();
        MagneticPuzzleRuntimeUI.Instance?.RefreshRulePanel();
        return true;
    }

    private void RegisterAllResettableObjects()
    {
        MonoBehaviour[] components = FindObjectsByType<MonoBehaviour>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int index = 0; index < components.Length; index++)
        {
            if (components[index] is IStageResettable resettable) Register(resettable);
        }
    }

    private void NotifyCurrentGimmickStates()
    {
        StageRuleRuntime runtime = StageRuleRuntime.Active;
        if (runtime == null || !runtime.IsInitialized) return;

        StageSwitch[] switches = FindObjectsByType<StageSwitch>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int index = 0; index < switches.Length; index++)
        {
            runtime.NotifySwitchStateChanged(switches[index].SwitchId, switches[index].CurrentState);
        }
        SignalDoor[] doors = FindObjectsByType<SignalDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int index = 0; index < doors.Length; index++)
        {
            runtime.NotifyGimmickStateChanged(doors[index].GimmickId, doors[index].IsOpen);
        }
        SignalMovingPlatform[] platforms = FindObjectsByType<SignalMovingPlatform>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        SignalIndicator[] indicators = FindObjectsByType<SignalIndicator>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int index = 0; index < platforms.Length; index++)
        {
            runtime.NotifyGimmickStateChanged(platforms[index].GimmickId, platforms[index].IsActive);
        }
        for (int index = 0; index < indicators.Length; index++)
        {
            runtime.NotifyGimmickStateChanged(indicators[index].GimmickId, indicators[index].IsActive);
        }
        StageTrigger[] triggers = FindObjectsByType<StageTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int index = 0; index < triggers.Length; index++)
        {
            runtime.NotifyGimmickStateChanged(triggers[index].GimmickId, triggers[index].IsActive);
        }
    }

    private static void CaptureWorldState(List<WorldSnapshot> destination)
    {
        HashSet<GameObject> captured = new HashSet<GameObject>();
        Rigidbody[] bodies = FindObjectsByType<Rigidbody>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int index = 0; index < bodies.Length; index++)
        {
            if (bodies[index] != null && captured.Add(bodies[index].gameObject))
                destination.Add(new WorldSnapshot(bodies[index].gameObject));
        }
        Collider[] colliders = FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int index = 0; index < colliders.Length; index++)
        {
            if (colliders[index] != null && captured.Add(colliders[index].gameObject))
                destination.Add(new WorldSnapshot(colliders[index].gameObject));
        }
    }

    private static void RestoreWorldState(List<WorldSnapshot> snapshots)
    {
        for (int index = 0; index < snapshots.Count; index++) snapshots[index].Restore();
    }

    private readonly struct WorldSnapshot
    {
        private readonly GameObject target;
        private readonly Transform targetTransform;
        private readonly Rigidbody body;
        private readonly Vector3 position;
        private readonly Quaternion rotation;
        private readonly Vector3 localScale;
        private readonly bool activeSelf;
        private readonly bool bodyIsKinematic;
        private readonly bool useGravity;
        private readonly RigidbodyConstraints constraints;
        private readonly Vector3 linearVelocity;
        private readonly Vector3 angularVelocity;
        private readonly ColliderSnapshot[] colliders;

        public WorldSnapshot(GameObject target)
        {
            this.target = target;
            targetTransform = target.transform;
            body = target.GetComponent<Rigidbody>();
            position = targetTransform.position;
            rotation = targetTransform.rotation;
            localScale = targetTransform.localScale;
            activeSelf = target.activeSelf;
            bodyIsKinematic = body != null && body.isKinematic;
            useGravity = body != null && body.useGravity;
            constraints = body != null ? body.constraints : RigidbodyConstraints.None;
            linearVelocity = body != null ? body.linearVelocity : Vector3.zero;
            angularVelocity = body != null ? body.angularVelocity : Vector3.zero;
            Collider[] sourceColliders = target.GetComponents<Collider>();
            colliders = new ColliderSnapshot[sourceColliders.Length];
            for (int index = 0; index < sourceColliders.Length; index++)
                colliders[index] = new ColliderSnapshot(sourceColliders[index]);
        }

        public void Restore()
        {
            if (target == null || targetTransform == null) return;
            if (!target.activeSelf) target.SetActive(true);
            targetTransform.SetPositionAndRotation(position, rotation);
            targetTransform.localScale = localScale;
            if (body != null)
            {
                body.isKinematic = true;
                body.position = position;
                body.rotation = rotation;
                body.linearVelocity = linearVelocity;
                body.angularVelocity = angularVelocity;
                body.useGravity = useGravity;
                body.constraints = constraints;
                body.isKinematic = bodyIsKinematic;
                if (bodyIsKinematic) body.Sleep();
            }
            for (int index = 0; index < colliders.Length; index++) colliders[index].Restore();
            target.SetActive(activeSelf);
        }
    }

    private readonly struct ColliderSnapshot
    {
        private readonly Collider collider;
        private readonly bool enabled;
        private readonly bool isTrigger;

        public ColliderSnapshot(Collider collider)
        {
            this.collider = collider;
            enabled = collider != null && collider.enabled;
            isTrigger = collider != null && collider.isTrigger;
        }

        public void Restore()
        {
            if (collider == null) return;
            collider.enabled = enabled;
            collider.isTrigger = isTrigger;
        }
    }
}
