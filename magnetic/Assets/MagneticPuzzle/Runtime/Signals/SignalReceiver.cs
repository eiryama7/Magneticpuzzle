using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[Serializable]
public class SignalBoolEvent : UnityEvent<bool> { }

/// <summary>signalIdの状態をまとめ、UnityEventへ通知するコンポーネントです。</summary>
public class SignalReceiver : MonoBehaviour
{
    [SerializeField] private List<string> acceptedSignalIds = new List<string>();
    [SerializeField] private SignalCombineMode combineMode = SignalCombineMode.Any;
    [SerializeField] private bool invert;
    [SerializeField] private UnityEvent onActivated = new UnityEvent();
    [SerializeField] private UnityEvent onDeactivated = new UnityEvent();
    [SerializeField] private SignalBoolEvent onStateChanged = new SignalBoolEvent();
    private SignalRegistry registry;
    private bool currentState;
    private bool hasState;

    public IReadOnlyList<string> AcceptedSignalIds => acceptedSignalIds;
    public SignalCombineMode CombineMode => combineMode;
    public bool Invert => invert;
    public bool CurrentState => currentState;
    public UnityEvent OnActivated => onActivated;
    public UnityEvent OnDeactivated => onDeactivated;
    public SignalBoolEvent OnStateChanged => onStateChanged;
    public event Action<bool> StateChanged;

    public void Configure(IList<string> signalIds, SignalCombineMode mode, bool shouldInvert)
    {
        acceptedSignalIds = signalIds == null ? new List<string>() : new List<string>(signalIds);
        combineMode = mode;
        invert = shouldInvert;
        if (registry != null) RefreshFromRegistry(registry, string.Empty);
    }

    private void OnEnable()
    {
        registry = SignalRegistry.GetOrCreate();
        registry.RegisterReceiver(this);
    }

    private void OnDisable()
    {
        if (registry != null) registry.UnregisterReceiver(this);
        registry = null;
        hasState = false;
    }

    internal void AttachRegistry(SignalRegistry source)
    {
        registry = source;
        RefreshFromRegistry(source, string.Empty);
    }

    internal void DetachRegistry(SignalRegistry source)
    {
        if (registry != source) return;
        registry = null;
        hasState = false;
    }

    internal void RefreshFromRegistry(SignalRegistry source, string changedSignalId)
    {
        if (source == null || source != registry) return;
        bool rawState = false;
        bool found = false;
        if (acceptedSignalIds != null)
        {
            if (combineMode == SignalCombineMode.Latest)
            {
                found = source.TryGetLatestState(acceptedSignalIds, out rawState);
            }
            else if (combineMode == SignalCombineMode.Any)
            {
                for (int index = 0; index < acceptedSignalIds.Count; index++)
                {
                    if (source.TryGetState(acceptedSignalIds[index], out bool state))
                    {
                        found = true;
                        rawState |= state;
                    }
                }
            }
            else
            {
                found = acceptedSignalIds.Count > 0;
                rawState = found;
                for (int index = 0; index < acceptedSignalIds.Count; index++)
                {
                    if (!source.TryGetState(acceptedSignalIds[index], out bool state))
                    {
                        found = false;
                        rawState = false;
                        break;
                    }
                    rawState &= state;
                }
            }
        }

        bool nextState = invert ? !rawState : rawState;
        if (!found && !invert) nextState = false;
        if (hasState && currentState == nextState) return;
        hasState = true;
        currentState = nextState;
        if (currentState) onActivated?.Invoke();
        else onDeactivated?.Invoke();
        onStateChanged?.Invoke(currentState);
        StateChanged?.Invoke(currentState);
    }
}

public enum SignalCombineMode
{
    Any,
    All,
    Latest
}
