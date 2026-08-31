# Magnetic Puzzle ステージルール基盤

## できること

`StageRuleConfig` にステージごとのルールを設定し、`StageRuleProvider` を対象シーンへ1個配置すると、磁石数・重量・時間・操作回数・ゴール条件・スイッチ条件・ギミック条件・失敗条件をコード変更なしで設定できます。

磁石の物理計算、既存磁石Prefab、既存重量計算式はこの基盤から変更しません。Configがない既存ステージは従来仕様で動作します。

## 新しいステージへの導入

1. `Assets/MagneticPuzzle/Settings/StageRules/` で `Create > Magnetic Puzzle > Stage Rule Config` を選びます。
2. `stageId` をシーン名と同じ文字列に、`challengeId` を安定したチャレンジIDにします。
3. Inspectorで必要なルールだけ有効化します。
4. シーンへ空のGameObjectを作り、`StageRuleProvider`を追加します。
5. `ruleConfig`へConfigを割り当てます。
6. リセット対象には`IStageResettable`を実装し、物理開始直前にも論理状態を戻す対象には`ISimulationStartResettable`も実装します。シーンには`StageResetManager`を1個配置します。
7. Unityメニューの`Magnetic Puzzle/Validate Current Stage`を実行します。

`1-7`と`1-8`には自動追加しません。`1-1`〜`1-6`、または`StageRuleProvider`を置いた新しい命名のステージでは、既存のPlayer/Session/UI連携が有効になります。

## 信号とギミックの接続

- 送信側へ`SignalEmitter`を追加し、`signalId`を設定します。
- 受信側へ`SignalReceiver`を追加し、`acceptedSignalIds`へ同じIDを設定します。
- `Any`はどれか1つ、`All`はすべて、`Latest`は最後に変化した信号を使用します。
- `StageSwitch`、`SignalDoor`、`SignalMovingPlatform`、`SignalIndicator`、`StageTrigger`は同じ信号システムを利用します。
- `GameObject.name`はルール判定に使わず、`switchId`と`gimmickId`を明示的に設定します。

## リセット

- 通常のリトライは`SimulationStart`として、物理開始直前の状態へ戻します。
- 配置を消して組み直すリトライは`StageStart`として、シーン初期状態へ戻します。
- `SimulationStart`では配置済み磁石、スイッチ、信号、ギミックの状態を保持し、時間・操作回数・達成履歴を新しい試行として初期化します。
- `prohibitReset`が有効なConfigでは、Rキー、既存リセット入口、StageResetManagerのいずれも状態を変更しません。

## 保存キー

チャレンジ記録は次の形式で保存します。

`MagneticPuzzle.Challenge.{stageId}.{challengeId}.Completed`

`CompletedAt`、`BestWeight`、`BestTime`、`BestOperations`、`BestMagnetCount`、`ConfigVersion`も同じ接頭辞を使用します。ConfigVersionが変わっても過去記録は削除せず、現在バージョンでの達成状況を別途判定できます。

## テスト

`Assets/Scenes/StageRuleSystemTest.unity`は専用の検証シーンです。製品のステージ遷移へ混ざらないようBuild Settingsには追加されません。テストアセットを再生成する場合は、Unityメニューの`Magnetic Puzzle/Create Stage Rule Test Assets`を実行します。

既存の`Assets/Tests/Editor/`にあるテストと、`Assets/MagneticPuzzle/Tests/`のルールテストをUnity Test Runnerから実行してください。

## 既知の制約

- `StageRuleSystemTest`は基盤確認用で、既存1-1〜1-8のレベルデザインは変更していません。
- ギミックの見た目はテストPrefabのプリミティブ形状です。製品用モデルやアニメーションは差し替え可能です。
- Unityのヘッドレス環境ではPackage ManagerまたはライセンスIPCの状態により、Test Runnerが結果ファイルを生成しない場合があります。その場合でもUnityコンパイルは別途確認してください。
