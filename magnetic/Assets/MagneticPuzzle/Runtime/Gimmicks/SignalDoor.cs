using System.Collections;
using UnityEngine;

/// <summary>信号で開閉する扉です。</summary>
public class SignalDoor : MonoBehaviour, IStageResettable, ISimulationStartResettable, IStageRuleGimmickSource
{
    [Header("扉設定")]
    [SerializeField] private string gimmickId;
    [SerializeField] private string displayName;
    [SerializeField] private Transform closedTransform;
    [SerializeField] private Transform openTransform;
    [SerializeField, Min(0f)] private float moveDuration = 0.5f;
    [SerializeField] private AnimationCurve movementCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private SignalReceiver receiver;

    private Coroutine moveCoroutine;
    private bool isOpen;
    private bool initialOpen;
    private bool simulationStartOpen;

    public string GimmickId => gimmickId;
    public string DisplayName => displayName;
    public bool IsOpen => isOpen;
    public SignalReceiver Receiver => receiver;

    private void Awake()
    {
        if (receiver == null) receiver = GetComponent<SignalReceiver>();
        initialOpen = false;
    }

    private void OnEnable()
    {
        if (receiver != null) receiver.StateChanged += OnReceiverStateChanged;
    }

    private void OnDisable()
    {
        if (receiver != null) receiver.StateChanged -= OnReceiverStateChanged;
    }

    private void Start()
    {
        bool active = receiver != null && receiver.CurrentState;
        ApplyOpen(active, true);
        initialOpen = active;
    }

    private void OnReceiverStateChanged(bool active)
    {
        ApplyOpen(active, false);
    }

    public void SetOpen(bool open)
    {
        ApplyOpen(open, false);
    }

    public void CaptureInitialState()
    {
        initialOpen = isOpen;
    }

    public void CaptureSimulationStartState()
    {
        simulationStartOpen = isOpen;
    }

    public void ResetToInitialState()
    {
        ApplyOpen(initialOpen, true);
    }

    public void ResetToSimulationStartState()
    {
        if (moveCoroutine != null) StopCoroutine(moveCoroutine);
        moveCoroutine = null;
        isOpen = simulationStartOpen;
        StageRuleRuntime.Active?.NotifyGimmickStateChanged(gimmickId, isOpen);
    }

    private void ApplyOpen(bool open, bool instant)
    {
        if (moveCoroutine != null) StopCoroutine(moveCoroutine);
        isOpen = open;
        if (instant || moveDuration <= 0f || closedTransform == null || openTransform == null)
        {
            ApplyTransform(open ? openTransform : closedTransform);
        }
        else
        {
            moveCoroutine = StartCoroutine(MoveRoutine(open ? openTransform : closedTransform));
        }
        StageRuleRuntime.Active?.NotifyGimmickStateChanged(gimmickId, open);
    }

    private IEnumerator MoveRoutine(Transform target)
    {
        Vector3 startPosition = transform.position;
        Quaternion startRotation = transform.rotation;
        Vector3 startScale = transform.localScale;
        float elapsed = 0f;
        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;
            float t = movementCurve == null ? elapsed / moveDuration : movementCurve.Evaluate(elapsed / moveDuration);
            transform.SetPositionAndRotation(Vector3.LerpUnclamped(startPosition, target.position, t),
                Quaternion.SlerpUnclamped(startRotation, target.rotation, t));
            transform.localScale = Vector3.LerpUnclamped(startScale, target.localScale, t);
            yield return null;
        }
        ApplyTransform(target);
        moveCoroutine = null;
    }

    private void ApplyTransform(Transform target)
    {
        if (target == null) return;
        transform.SetPositionAndRotation(target.position, target.rotation);
        transform.localScale = target.localScale;
    }
}
