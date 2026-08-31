using System.Collections.Generic;
using UnityEngine;

public enum TriggerActivationMode
{
    OnEnter,
    OnExit,
    WhileInside,
    ToggleOnEnter
}

/// <summary>対象Rigidbodyまたはルート単位で信号を発生させるトリガーです。</summary>
public class StageTrigger : MonoBehaviour, IStageResettable, ISimulationStartResettable, IStageRuleGimmickSource
{
    [SerializeField] private string gimmickId;
    [SerializeField] private string displayName;
    [SerializeField] private TriggerActivationMode activationMode = TriggerActivationMode.OnEnter;
    [SerializeField] private SignalEmitter emitter;
    [SerializeField] private LayerMask targetLayers = ~0;
    [SerializeField] private bool oneShot;

    private readonly HashSet<GameObject> occupants = new HashSet<GameObject>();
    private bool triggered;
    private bool active;
    private bool simulationStartTriggered;
    private bool simulationStartActive;

    public string GimmickId => gimmickId;
    public string DisplayName => displayName;
    public SignalEmitter Emitter => emitter;
    public bool IsActive => active;

    private void Awake()
    {
        if (emitter == null) emitter = GetComponent<SignalEmitter>();
    }

    private void OnTriggerEnter(Collider other)
    {
        GameObject target = GetTarget(other);
        if (target == null || !occupants.Add(target)) return;
        if (oneShot && triggered) return;
        if (activationMode == TriggerActivationMode.OnEnter) SetActive(true);
        else if (activationMode == TriggerActivationMode.ToggleOnEnter) SetActive(!active);
        else if (activationMode == TriggerActivationMode.WhileInside) SetActive(true);
    }

    private void OnTriggerStay(Collider other)
    {
        if (activationMode == TriggerActivationMode.WhileInside && occupants.Count > 0) SetActive(true);
    }

    private void OnTriggerExit(Collider other)
    {
        GameObject target = GetTarget(other);
        if (target == null) return;
        occupants.Remove(target);
        if (oneShot && triggered) return;
        if (activationMode == TriggerActivationMode.OnExit && occupants.Count == 0) SetActive(true);
        else if (activationMode == TriggerActivationMode.WhileInside && occupants.Count == 0) SetActive(false);
    }

    public void SetActive(bool state)
    {
        if (active == state) return;
        active = state;
        if (state) triggered = true;
        emitter?.SetActive(state);
        StageRuleRuntime.Active?.NotifyGimmickStateChanged(gimmickId, state);
    }

    public void CaptureInitialState() { }

    public void CaptureSimulationStartState()
    {
        simulationStartTriggered = triggered;
        simulationStartActive = active;
    }

    public void ResetToInitialState()
    {
        occupants.Clear();
        triggered = false;
        active = false;
        emitter?.SetActive(false);
        StageRuleRuntime.Active?.NotifyGimmickStateChanged(gimmickId, false);
    }

    public void ResetToSimulationStartState()
    {
        occupants.Clear();
        triggered = simulationStartTriggered;
        active = simulationStartActive;
        emitter?.SetActive(active);
        StageRuleRuntime.Active?.NotifyGimmickStateChanged(gimmickId, active);
    }

    private GameObject GetTarget(Collider other)
    {
        if (other == null || ((1 << other.gameObject.layer) & targetLayers.value) == 0) return null;
        return other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.transform.root.gameObject;
    }
}
