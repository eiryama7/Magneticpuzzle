using System.Collections;
using UnityEngine;

/// <summary>信号でA-B間を移動する床です。</summary>
public class SignalMovingPlatform : MonoBehaviour, IStageResettable, ISimulationStartResettable, IStageRuleGimmickSource
{
    [Header("床設定")]
    [SerializeField] private string gimmickId;
    [SerializeField] private string displayName;
    [SerializeField] private Transform pointA;
    [SerializeField] private Transform pointB;
    [SerializeField, Min(0f)] private float moveDuration = 2f;
    [SerializeField] private bool loopWhileActive = true;
    [SerializeField] private AnimationCurve movementCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private SignalReceiver receiver;

    private Coroutine moveCoroutine;
    private bool active;
    private bool initialActive;
    private bool simulationStartActive;

    public string GimmickId => gimmickId;
    public string DisplayName => displayName;
    public bool IsActive => active;
    public SignalReceiver Receiver => receiver;

    private void Awake()
    {
        if (receiver == null) receiver = GetComponent<SignalReceiver>();
        initialActive = false;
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
        ApplyActive(receiver != null && receiver.CurrentState, true);
        initialActive = active;
    }

    private void OnReceiverStateChanged(bool state)
    {
        ApplyActive(state, false);
    }

    public void SetActive(bool state)
    {
        ApplyActive(state, false);
    }

    public void CaptureInitialState()
    {
        initialActive = active;
    }

    public void CaptureSimulationStartState()
    {
        simulationStartActive = active;
    }

    public void ResetToInitialState()
    {
        ApplyActive(initialActive, true);
    }

    public void ResetToSimulationStartState()
    {
        if (moveCoroutine != null) StopCoroutine(moveCoroutine);
        moveCoroutine = null;
        active = simulationStartActive;
        StageRuleRuntime.Active?.NotifyGimmickStateChanged(gimmickId, active);
    }

    private void ApplyActive(bool state, bool instant)
    {
        if (moveCoroutine != null) StopCoroutine(moveCoroutine);
        active = state;
        if (instant || moveDuration <= 0f || pointA == null || pointB == null)
        {
            ApplyPosition(state ? pointB : pointA);
        }
        else if (state && loopWhileActive)
        {
            moveCoroutine = StartCoroutine(LoopRoutine());
        }
        else
        {
            moveCoroutine = StartCoroutine(MoveRoutine(state ? pointB : pointA));
        }
        StageRuleRuntime.Active?.NotifyGimmickStateChanged(gimmickId, state);
    }

    private IEnumerator MoveRoutine(Transform target)
    {
        Vector3 start = transform.position;
        float elapsed = 0f;
        while (elapsed < moveDuration)
        {
            elapsed += Time.deltaTime;
            float t = movementCurve == null ? elapsed / moveDuration : movementCurve.Evaluate(elapsed / moveDuration);
            transform.position = Vector3.LerpUnclamped(start, target.position, t);
            yield return null;
        }
        ApplyPosition(target);
        moveCoroutine = null;
    }

    private IEnumerator LoopRoutine()
    {
        float progress = 0f;
        int direction = 1;
        while (active)
        {
            progress += direction * Time.deltaTime / moveDuration;
            if (progress >= 1f) { progress = 1f; direction = -1; }
            if (progress <= 0f) { progress = 0f; direction = 1; }
            float t = movementCurve == null ? progress : movementCurve.Evaluate(progress);
            transform.position = Vector3.LerpUnclamped(pointA.position, pointB.position, t);
            yield return null;
        }
        moveCoroutine = null;
    }

    private void ApplyPosition(Transform target)
    {
        if (target != null) transform.SetPositionAndRotation(target.position, target.rotation);
    }
}
