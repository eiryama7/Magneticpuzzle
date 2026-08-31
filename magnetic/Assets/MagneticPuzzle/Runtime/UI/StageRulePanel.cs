using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>StageRuleRuntimeのスナップショットを表示する、ステージ制作向けのルールUIです。</summary>
public class StageRulePanel : MonoBehaviour
{
    private StageRuleRuntime runtime;
    private StageRuleConfig config;
    private TextMeshProUGUI ruleText;
    private GameObject panelRoot;
    private string lastRenderedText;
    private bool initialized;

    public void Initialize(RectTransform parent, StageRuleRuntime ruleRuntime)
    {
        if (initialized)
        {
            return;
        }
        runtime = ruleRuntime;
        config = runtime != null ? runtime.Config : null;
        if (runtime == null || config == null || !config.rulesEnabled)
        {
            return;
        }

        RectTransform root = CreateRect("StageRulePanel", parent, new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(24f, -200f), new Vector2(390f, 500f));
        panelRoot = root.gameObject;
        Image background = root.gameObject.AddComponent<Image>();
        background.color = new Color(0.04f, 0.07f, 0.12f, 0.88f);
        ruleText = CreateText(root, 20f);
        runtime.StateChanged += Refresh;
        initialized = true;
        Refresh();
    }

    private void Start()
    {
        if (initialized) return;
        StageRuleRuntime ruleRuntime = StageRuleRuntime.Active;
        Canvas ownCanvas = GetComponent<Canvas>();
        if (ownCanvas != null && ruleRuntime != null)
        {
            Initialize(ownCanvas.GetComponent<RectTransform>(), ruleRuntime);
        }
    }

    private void OnDestroy()
    {
        if (runtime != null) runtime.StateChanged -= Refresh;
    }

    public void RefreshRulePanel()
    {
        Refresh();
    }

    private void Refresh()
    {
        if (!initialized || runtime == null || ruleText == null) return;
        StageRuleSnapshot snapshot = runtime.GetSnapshot();
        bool showPanel = config.showRulePanelDuringPlay ||
            (config.showRulesAtStageStart && PlayerControler.CurrentState != PlayerControler.GameState.Playing);
        if (panelRoot != null) panelRoot.SetActive(showPanel);
        string text = BuildText(snapshot);
        if (text == lastRenderedText) return;
        lastRenderedText = text;
        ruleText.text = text;
    }

    private string BuildText(StageRuleSnapshot snapshot)
    {
        StringBuilder builder = new StringBuilder();
        builder.AppendLine(string.IsNullOrWhiteSpace(config.displayName) ? "ステージルール" : config.displayName);
        if (!string.IsNullOrWhiteSpace(config.challengeId))
            builder.AppendLine("チャレンジ: " + config.challengeId);
        builder.AppendLine();

        if (config.useMaximumMagnetCount && config.showMagnetCount)
            builder.AppendLine("磁石数　" + snapshot.magnetCount + "/" + snapshot.maximumMagnetCount);
        if (config.requireExactMagnetCountOnClear && config.showMagnetCount)
            builder.AppendLine("必要磁石数　" + snapshot.magnetCount + "/" + config.requiredMagnetCountOnClear);
        if (config.useWeightLimit && config.showWeight)
            builder.AppendLine("重量　" + snapshot.currentWeight.ToString("F2") + "/" +
                snapshot.maximumWeight.ToString("F2") + " kg");
        if (config.useTimeLimit && config.showRemainingTime)
            builder.AppendLine("残り時間　" + Mathf.Max(0f, snapshot.remainingTime).ToString("F1") + " 秒");
        if (config.useOperationLimit && config.showRemainingOperations)
            builder.AppendLine("操作　" + snapshot.operationCount + "/" + config.maximumOperationCount +
                " (残り " + snapshot.remainingOperations + ")");
        if (config.prohibitReset) builder.AppendLine("リセット禁止");
        if (config.requireAllBallsSimultaneously)
            builder.AppendLine("全ボール同時ゴール　" + GetProgressStatus(snapshot, "all-balls"));

        for (int index = 0; index < snapshot.ruleProgress.Count; index++)
        {
            RuleProgressItem item = snapshot.ruleProgress[index];
            if (item.id == "magnet-limit" || item.id == "magnet-required" || item.id == "weight" ||
                item.id == "time" || item.id == "operations" || item.id == "all-balls") continue;
            if (item.kind == RuleProgressKind.Switch && !config.showSwitchProgress) continue;
            if (item.kind == RuleProgressKind.Gimmick && !config.showGimmickProgress) continue;
            builder.AppendLine(StatusMark(item.status) + " " + item.displayName);
        }
        return builder.ToString().TrimEnd();
    }

    private static string GetProgressStatus(StageRuleSnapshot snapshot, string id)
    {
        for (int index = 0; index < snapshot.ruleProgress.Count; index++)
        {
            if (snapshot.ruleProgress[index].id == id)
                return StatusMark(snapshot.ruleProgress[index].status);
        }
        return "[未達]";
    }

    private static string StatusMark(RuleProgressStatus status)
    {
        switch (status)
        {
            case RuleProgressStatus.Completed: return "[達成]";
            case RuleProgressStatus.Violated: return "[違反]";
            case RuleProgressStatus.Invalid: return "[無効]";
            case RuleProgressStatus.InProgress: return "[進行中]";
            default: return "[未達]";
        }
    }

    private static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        GameObject root = new GameObject(name, typeof(RectTransform));
        RectTransform rect = root.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = anchorMin;
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;
        return rect;
    }

    private static TextMeshProUGUI CreateText(RectTransform parent, float fontSize)
    {
        GameObject textObject = new GameObject("RuleText", typeof(RectTransform));
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(18f, 16f);
        rect.offsetMax = new Vector2(-18f, -16f);
        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.textWrappingMode = TextWrappingModes.Normal;
        return text;
    }
}
