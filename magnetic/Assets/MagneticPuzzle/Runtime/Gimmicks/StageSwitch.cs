using System.Collections.Generic;
using UnityEngine;

/// <summary>プレイヤー操作または接触で信号を送るステージスイッチです。</summary>
public class StageSwitch : MonoBehaviour, IStageResettable, ISimulationStartResettable, IStageRuleSwitchSource
{
    [Header("スイッチ設定")]
    [SerializeField] private string switchId;
    [SerializeField] private string displayName;
    [SerializeField] private bool initialState;
    [SerializeField] private bool playerInteractable = true;
    [SerializeField] private bool oneShot;
    [SerializeField] private SignalEmitter emitter;

    private readonly HashSet<GameObject> occupants = new HashSet<GameObject>();
    private bool currentState;
    private bool wasEverActivated;
    private bool simulationStartState;
    private bool simulationStartWasEverActivated;

    public string SwitchId => switchId;
    public string DisplayName => displayName;
    public bool CurrentState => currentState;
    public bool WasEverActivated => wasEverActivated;
    public SignalEmitter Emitter => emitter;

    private void Awake()
    {
        currentState = initialState;
        if (emitter == null) emitter = GetComponent<SignalEmitter>();
        emitter?.SetActive(initialState);
    }

    private void Start()
    {
        NotifyRuleState();
    }

    private void OnMouseDown()
    {
        if (playerInteractable && !PlayerControler.Playing && !UIInteractionGuard.IsPointerOverInteractiveUI())
        {
            TryPlayerInteract();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (playerInteractable || other == null) return;
        GameObject root = GetRootObject(other);
        if (root == null || !occupants.Add(root)) return;
        if (oneShot && wasEverActivated) return;
        SetState(true);
    }

    private void OnTriggerExit(Collider other)
    {
        if (playerInteractable || other == null) return;
        GameObject root = GetRootObject(other);
        if (root == null) return;
        occupants.Remove(root);
        if (!oneShot && occupants.Count == 0) SetState(false);
    }

    public bool TryPlayerInteract()
    {
        if (!playerInteractable || (oneShot && wasEverActivated)) return false;
        bool nextState = !currentState;
        MagneticPuzzleSession session = MagneticPuzzleSession.Active;
        RuleCheckResult check = session != null
            ? session.CanPerformOperation(OperationType.InteractSwitch) : RuleCheckResult.Allowed();
        if (!check.allowed)
        {
            MagneticPuzzleRuntimeUI.Instance?.SetPreviewMessage(check.message);
            if (check.shouldFail)
            {
                session?.TryRegisterOperation(OperationType.InteractSwitch);
            }
            return false;
        }
        SetState(nextState);
        session?.RegisterOperation(OperationType.InteractSwitch);
        return true;
    }

    public void Activate() => SetState(true);
    public void Deactivate() => SetState(false);
    public void Toggle() => SetState(!currentState);

    public void SetState(bool active)
    {
        if (oneShot && wasEverActivated && !active) return;
        if (currentState == active) return;
        currentState = active;
        if (active) wasEverActivated = true;
        emitter?.SetActive(active);
        NotifyRuleState();
    }

    public void CaptureInitialState()
    {
        // 設定されたinitialStateを、ステージ初期状態として使用します。
    }

    public void CaptureSimulationStartState()
    {
        simulationStartState = currentState;
        simulationStartWasEverActivated = wasEverActivated;
    }

    public void ResetToInitialState()
    {
        occupants.Clear();
        wasEverActivated = false;
        currentState = initialState;
        emitter?.SetActive(initialState);
        NotifyRuleState();
    }

    public void ResetToSimulationStartState()
    {
        occupants.Clear();
        currentState = simulationStartState;
        wasEverActivated = simulationStartWasEverActivated;
        emitter?.SetActive(currentState);
        NotifyRuleState();
    }

    private void NotifyRuleState()
    {
        StageRuleRuntime.Active?.NotifySwitchStateChanged(switchId, currentState);
    }

    private static GameObject GetRootObject(Collider other)
    {
        return other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.transform.root.gameObject;
    }
}
