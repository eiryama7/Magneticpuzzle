using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// シーンとStageRuleConfigを結び付けます。既存ステージへ自動追加は行いません。
/// </summary>
[DefaultExecutionOrder(-1000)]
public class StageRuleProvider : MonoBehaviour
{
    [Header("ステージルール")]
    public StageRuleConfig ruleConfig;

    public static StageRuleProvider Active { get; private set; }
    public StageRuleRuntime Runtime { get; private set; }
    public StageRuleConfig RuleConfig => ruleConfig;
    public bool HasConfigurationError { get; private set; }

    private void Awake()
    {
        StageRuleProvider[] providers = FindObjectsByType<StageRuleProvider>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (providers.Length != 1)
        {
            HasConfigurationError = true;
            if (providers.Length > 1)
            {
                Debug.LogError("プレイ用シーンにはStageRuleProviderを1個だけ配置してください。現在: " +
                    providers.Length, this);
            }
            return;
        }

        Active = this;
        Runtime = GetComponent<StageRuleRuntime>();
        if (Runtime == null)
        {
            Runtime = gameObject.AddComponent<StageRuleRuntime>();
        }

        string activeSceneName = SceneManager.GetActiveScene().name;
        Runtime.Initialize(ruleConfig, activeSceneName);
        Runtime.ValidateSceneRequirements();
        HasConfigurationError = Runtime.HasConfigurationError;
        if (ruleConfig == null)
        {
            Debug.LogWarning("StageRuleProviderにStageRuleConfigが設定されていません。既存仕様で動作します。", this);
        }
    }

    private void OnDestroy()
    {
        if (Active == this)
        {
            Active = null;
        }
    }
}
