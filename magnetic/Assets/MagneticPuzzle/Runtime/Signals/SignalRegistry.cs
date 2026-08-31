using System.Collections.Generic;
using UnityEngine;

/// <summary>シーン単位で信号の送受信先を管理します。</summary>
public class SignalRegistry : MonoBehaviour
{
    private struct SignalValue
    {
        public bool state;
        public long sequence;
    }

    private static SignalRegistry active;
    private readonly HashSet<SignalEmitter> emitters = new HashSet<SignalEmitter>();
    private readonly HashSet<SignalReceiver> receivers = new HashSet<SignalReceiver>();
    private readonly Dictionary<string, SignalValue> values = new Dictionary<string, SignalValue>();
    private long sequence;
    private int dispatchDepth;
    private bool dispatchSuspended;

    public static SignalRegistry Active => active;
    public bool IsDispatchSuspended => dispatchSuspended;

    public static SignalRegistry GetOrCreate()
    {
        if (active != null) return active;
        SignalRegistry existing = FindFirstObjectByType<SignalRegistry>();
        if (existing != null)
        {
            active = existing;
            return existing;
        }

        GameObject root = new GameObject("SignalRegistry");
        return root.AddComponent<SignalRegistry>();
    }

    private void Awake()
    {
        if (active != null && active != this)
        {
            Debug.LogError("シーン内のSignalRegistryは1個だけにしてください。", this);
            enabled = false;
            return;
        }
        active = this;
    }

    private void OnDestroy()
    {
        if (active == this) active = null;
        emitters.Clear();
        receivers.Clear();
        values.Clear();
    }

    public void RegisterEmitter(SignalEmitter emitter)
    {
        if (emitter == null || !emitters.Add(emitter)) return;
        string id = Normalize(emitter.SignalId);
        if (string.IsNullOrEmpty(id)) return;
        values[id] = new SignalValue { state = emitter.CurrentState, sequence = ++sequence };
        Dispatch(id);
    }

    public void UnregisterEmitter(SignalEmitter emitter)
    {
        if (emitter == null || !emitters.Remove(emitter)) return;
        string id = Normalize(emitter.SignalId);
        if (string.IsNullOrEmpty(id)) return;

        SignalEmitter replacement = null;
        foreach (SignalEmitter candidate in emitters)
        {
            if (candidate != null && Normalize(candidate.SignalId) == id)
            {
                replacement = candidate;
                break;
            }
        }

        if (replacement != null)
        {
            values[id] = new SignalValue { state = replacement.CurrentState, sequence = ++sequence };
        }
        else
        {
            values.Remove(id);
        }
        Dispatch(id);
    }

    public void RegisterReceiver(SignalReceiver receiver)
    {
        if (receiver == null || !receivers.Add(receiver)) return;
        receiver.AttachRegistry(this);
    }

    public void UnregisterReceiver(SignalReceiver receiver)
    {
        if (receiver == null || !receivers.Remove(receiver)) return;
        receiver.DetachRegistry(this);
    }

    public void NotifyEmitterStateChanged(SignalEmitter emitter)
    {
        if (emitter == null) return;
        string id = Normalize(emitter.SignalId);
        if (string.IsNullOrEmpty(id)) return;
        values[id] = new SignalValue { state = emitter.CurrentState, sequence = ++sequence };
        if (dispatchSuspended) return;
        Dispatch(id);
    }

    public void SuspendDispatch()
    {
        dispatchSuspended = true;
    }

    public void ResumeDispatch()
    {
        dispatchSuspended = false;
        SignalReceiver[] receiverSnapshot = new SignalReceiver[receivers.Count];
        receivers.CopyTo(receiverSnapshot);
        for (int index = 0; index < receiverSnapshot.Length; index++)
        {
            if (receiverSnapshot[index] != null && receiverSnapshot[index].isActiveAndEnabled)
            {
                receiverSnapshot[index].RefreshFromRegistry(this, string.Empty);
            }
        }
    }

    public bool TryGetState(string signalId, out bool state)
    {
        if (values.TryGetValue(Normalize(signalId), out SignalValue value))
        {
            state = value.state;
            return true;
        }
        state = false;
        return false;
    }

    public bool TryGetLatestState(IReadOnlyList<string> signalIds, out bool state)
    {
        bool found = false;
        long latestSequence = long.MinValue;
        state = false;
        if (signalIds == null) return false;
        for (int index = 0; index < signalIds.Count; index++)
        {
            string id = Normalize(signalIds[index]);
            if (!values.TryGetValue(id, out SignalValue value) || value.sequence <= latestSequence) continue;
            found = true;
            latestSequence = value.sequence;
            state = value.state;
        }
        return found;
    }

    private void Dispatch(string changedSignalId)
    {
        if (dispatchSuspended) return;
        if (dispatchDepth >= 32)
        {
            Debug.LogError("信号の循環を検出したため、ディスパッチを停止しました。signalId=" + changedSignalId);
            return;
        }

        dispatchDepth++;
        SignalReceiver[] receiverSnapshot = new SignalReceiver[receivers.Count];
        receivers.CopyTo(receiverSnapshot);
        for (int index = 0; index < receiverSnapshot.Length; index++)
        {
            SignalReceiver receiver = receiverSnapshot[index];
            if (receiver != null && receiver.isActiveAndEnabled)
            {
                receiver.RefreshFromRegistry(this, changedSignalId);
            }
        }
        dispatchDepth--;
    }

    internal static string Normalize(string signalId)
    {
        return (signalId ?? string.Empty).Trim();
    }
}
