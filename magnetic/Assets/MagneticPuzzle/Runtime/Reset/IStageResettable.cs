public enum ResetMode
{
    SimulationStart,
    StageStart
}

/// <summary>ステージリセット対象が初期状態を保存・復元するための契約です。</summary>
public interface IStageResettable
{
    void CaptureInitialState();
    void ResetToInitialState();
}

/// <summary>物理演算開始直前の論理状態を保存・復元する対象の契約です。</summary>
public interface ISimulationStartResettable
{
    void CaptureSimulationStartState();
    void ResetToSimulationStartState();
}
