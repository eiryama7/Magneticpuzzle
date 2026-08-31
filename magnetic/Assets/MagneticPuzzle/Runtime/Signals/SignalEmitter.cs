using System.Collections;
using UnityEngine;

/// <summary>安定したsignalIdで状態を送信するコンポーネントです。</summary>
public class SignalEmitter : MonoBehaviour, IStageResettable, ISimulationStartResettable
{
    [SerializeField] private string signalId;
    [SerializeField] private bool initialState;
    [SerializeField] private bool currentState;
    private Coroutine pulseCoroutine;
    private SignalRegistry registry;
    private bool simulationStartState;

    public string SignalId => signalId;
    public bool InitialState => initialState;
    public bool CurrentState => currentState;

    public void Configure(string id, bool initial)
    {
        if (registry != null) registry.UnregisterEmitter(this);
        signalId = id ?? string.Empty;
        initialState = initial;
        currentState = initial;
        registry?.RegisterEmitter(this);
    }

    private void Awake()
    {
        currentState = initialState;
    }

    private void OnEnable()
    {
        registry = SignalRegistry.GetOrCreate();
        registry.RegisterEmitter(this);
    }

    private void OnDisable()
    {
        if (registry != null) registry.UnregisterEmitter(this);
        registry = null;
    }

    public void SetActive(bool active)
    {
        if (currentState == active) return;
        currentState = active;
        if (registry == null && isActiveAndEnabled)
        {
            registry = SignalRegistry.GetOrCreate();
            registry.RegisterEmitter(this);
        }
        registry?.NotifyEmitterStateChanged(this);
    }

    public void Activate() => SetActive(true);
    public void Deactivate() => SetActive(false);
    public void Toggle() => SetActive(!currentState);

    public void Pulse(float duration)
    {
        if (pulseCoroutine != null) StopCoroutine(pulseCoroutine);
        pulseCoroutine = StartCoroutine(PulseRoutine(Mathf.Max(0f, duration)));
    }

    public void CaptureInitialState() { }

    public void CaptureSimulationStartState()
    {
        simulationStartState = currentState;
    }

    public void ResetToInitialState()
    {
        if (pulseCoroutine != null) StopCoroutine(pulseCoroutine);
        pulseCoroutine = null;
        currentState = initialState;
        if (registry == null && isActiveAndEnabled)
        {
            registry = SignalRegistry.GetOrCreate();
            registry.RegisterEmitter(this);
        }
        registry?.NotifyEmitterStateChanged(this);
    }

    public void ResetToSimulationStartState()
    {
        if (pulseCoroutine != null) StopCoroutine(pulseCoroutine);
        pulseCoroutine = null;
        currentState = simulationStartState;
        if (registry == null && isActiveAndEnabled)
        {
            registry = SignalRegistry.GetOrCreate();
            registry.RegisterEmitter(this);
        }
        registry?.NotifyEmitterStateChanged(this);
    }

    private IEnumerator PulseRoutine(float duration)
    {
        SetActive(true);
        if (duration > 0f) yield return new WaitForSeconds(duration);
        SetActive(false);
        pulseCoroutine = null;
    }
}
