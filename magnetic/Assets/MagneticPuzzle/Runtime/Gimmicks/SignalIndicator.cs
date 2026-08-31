using UnityEngine;

/// <summary>信号状態をMaterialPropertyBlockで表示するランプです。</summary>
public class SignalIndicator : MonoBehaviour, IStageResettable, ISimulationStartResettable, IStageRuleGimmickSource
{
    [SerializeField] private string gimmickId;
    [SerializeField] private string displayName;
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private Color activeColor = Color.green;
    [SerializeField] private Color inactiveColor = Color.gray;
    [SerializeField] private SignalReceiver receiver;
    private MaterialPropertyBlock propertyBlock;
    private bool initialState;
    private bool simulationStartState;

    public string GimmickId => gimmickId;
    public string DisplayName => displayName;
    public bool IsActive => receiver != null && receiver.CurrentState;
    public SignalReceiver Receiver => receiver;

    private void Awake()
    {
        if (targetRenderer == null) targetRenderer = GetComponent<Renderer>();
        if (receiver == null) receiver = GetComponent<SignalReceiver>();
        propertyBlock = new MaterialPropertyBlock();
    }

    private void OnEnable()
    {
        if (receiver != null) receiver.StateChanged += ApplyActive;
    }

    private void OnDisable()
    {
        if (receiver != null) receiver.StateChanged -= ApplyActive;
    }

    private void Start()
    {
        initialState = receiver != null && receiver.CurrentState;
        ApplyActive(initialState);
    }

    private void ApplyActive(bool active)
    {
        if (targetRenderer != null)
        {
            targetRenderer.GetPropertyBlock(propertyBlock);
            Color color = active ? activeColor : inactiveColor;
            propertyBlock.SetColor("_Color", color);
            propertyBlock.SetColor("_BaseColor", color);
            targetRenderer.SetPropertyBlock(propertyBlock);
        }
        StageRuleRuntime.Active?.NotifyGimmickStateChanged(gimmickId, active);
    }

    public void CaptureInitialState() { initialState = receiver != null && receiver.CurrentState; }
    public void ResetToInitialState() { ApplyActive(initialState); }
    public void CaptureSimulationStartState() { simulationStartState = receiver != null && receiver.CurrentState; }
    public void ResetToSimulationStartState() { ApplyActive(simulationStartState); }
}
