#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class StageRuleValidator
{
    [MenuItem("Magnetic Puzzle/Validate Current Stage")]
    public static void ValidateCurrentStage()
    {
        List<string> errors = new List<string>();
        List<string> warnings = new List<string>();
        Scene scene = SceneManager.GetActiveScene();
        StageRuleProvider[] providers = Object.FindObjectsByType<StageRuleProvider>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (providers.Length == 0)
        {
            warnings.Add("StageRuleProviderがありません。既存仕様で動作します。");
            ShowResult(scene.name, errors, warnings);
            return;
        }
        if (providers.Length > 1)
        {
            for (int index = 0; index < providers.Length; index++)
                AddError(errors, "StageRuleProviderが複数あります。", providers[index]);
        }

        StageRuleProvider provider = providers[0];
        StageRuleConfig config = provider.RuleConfig;
        if (config == null)
        {
            AddError(errors, "StageRuleProviderにStageRuleConfigが設定されていません。", provider);
            ShowResult(scene.name, errors, warnings);
            return;
        }

        List<string> configMessages = config.GetValidationMessages();
        for (int index = 0; index < configMessages.Count; index++)
            AddError(errors, configMessages[index], config);
        if (!string.IsNullOrWhiteSpace(config.stageId) && config.stageId.Trim() != scene.name.Trim())
            AddError(errors, "ConfigのstageIdとシーン名が一致しません。", config);

        StageSwitch[] switches = Object.FindObjectsByType<StageSwitch>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        SignalDoor[] doors = Object.FindObjectsByType<SignalDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        SignalMovingPlatform[] platforms = Object.FindObjectsByType<SignalMovingPlatform>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        SignalIndicator[] indicators = Object.FindObjectsByType<SignalIndicator>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        StageTrigger[] triggers = Object.FindObjectsByType<StageTrigger>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        SignalEmitter[] emitters = Object.FindObjectsByType<SignalEmitter>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        SignalReceiver[] receivers = Object.FindObjectsByType<SignalReceiver>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        HashSet<string> switchIds = new HashSet<string>();
        for (int index = 0; index < switches.Length; index++)
            AddSceneId(errors, switchIds, switches[index].SwitchId, "StageSwitch", "switchId", switches[index]);

        HashSet<string> gimmickIds = new HashSet<string>();
        for (int index = 0; index < doors.Length; index++)
            AddSceneId(errors, gimmickIds, doors[index].GimmickId, "SignalDoor", "gimmickId", doors[index]);
        for (int index = 0; index < platforms.Length; index++)
            AddSceneId(errors, gimmickIds, platforms[index].GimmickId, "SignalMovingPlatform", "gimmickId", platforms[index]);
        for (int index = 0; index < indicators.Length; index++)
            AddSceneId(errors, gimmickIds, indicators[index].GimmickId, "SignalIndicator", "gimmickId", indicators[index]);
        for (int index = 0; index < triggers.Length; index++)
            AddSceneId(errors, gimmickIds, triggers[index].GimmickId, "StageTrigger", "gimmickId", triggers[index]);
        for (int index = 0; index < config.requiredSwitches.Count; index++)
        {
            RequiredSwitchCondition condition = config.requiredSwitches[index];
            if (condition != null && !switchIds.Contains(Normalize(condition.switchId)))
                AddError(errors, "requiredSwitchがシーンに存在しません: " + condition.switchId, config);
        }
        for (int index = 0; index < config.requiredGimmicks.Count; index++)
        {
            RequiredGimmickCondition condition = config.requiredGimmicks[index];
            if (condition != null && !gimmickIds.Contains(Normalize(condition.gimmickId)))
                AddError(errors, "requiredGimmickがシーンに存在しません: " + condition.gimmickId, config);
        }

        HashSet<string> emitterIds = new HashSet<string>();
        for (int index = 0; index < emitters.Length; index++)
        {
            string id = Normalize(emitters[index].SignalId);
            if (string.IsNullOrEmpty(id)) AddError(errors, "SignalEmitterのsignalIdが空です。", emitters[index]);
            else if (!emitterIds.Add(id)) AddError(errors, "SignalEmitterのsignalIdが重複しています: " + id, emitters[index]);
        }
        HashSet<string> receiverIds = new HashSet<string>();
        for (int index = 0; index < receivers.Length; index++)
        {
            IReadOnlyList<string> accepted = receivers[index].AcceptedSignalIds;
            for (int signalIndex = 0; signalIndex < accepted.Count; signalIndex++)
            {
                string id = Normalize(accepted[signalIndex]);
                if (string.IsNullOrEmpty(id)) AddError(errors, "SignalReceiverのacceptedSignalIdが空です。", receivers[index]);
                else
                {
                    receiverIds.Add(id);
                    if (!emitterIds.Contains(id))
                        AddError(errors, "SignalReceiverの参照先SignalEmitterがありません: " + id, receivers[index]);
                }
            }
        }
        for (int index = 0; index < emitters.Length; index++)
        {
            string id = Normalize(emitters[index].SignalId);
            if (!string.IsNullOrEmpty(id) && !receiverIds.Contains(id))
                warnings.Add("SignalEmitterに受信先がありません: " + id + " (" + emitters[index].name + ")");
        }

        ShowResult(scene.name, errors, warnings);
    }

    private static void AddSceneId(List<string> errors, HashSet<string> ids, string rawId,
        string componentName, string fieldName, Object context)
    {
        string id = Normalize(rawId);
        if (string.IsNullOrEmpty(id))
        {
            AddError(errors, componentName + "の" + fieldName + "が空です。", context);
        }
        else if (!ids.Add(id))
        {
            AddError(errors, "シーン内の" + fieldName + "が重複しています: " + id, context);
        }
    }

    private static void AddError(List<string> errors, string message, Object context)
    {
        string targetName = context != null ? context.name : "対象不明";
        errors.Add(message + " [対象: " + targetName + "]");
        Debug.LogError(message, context);
    }

    private static string Normalize(string value) => (value ?? string.Empty).Trim();

    private static void ShowResult(string sceneName, List<string> errors, List<string> warnings)
    {
        if (errors.Count == 0 && warnings.Count == 0)
        {
            Debug.Log("ステージルール検証OK: " + sceneName);
            EditorUtility.DisplayDialog("Magnetic Puzzle", "ステージルール検証OK\n" + sceneName, "閉じる");
            return;
        }

        string summary = "エラー: " + errors.Count + "件\n警告: " + warnings.Count + "件";
        for (int index = 0; index < warnings.Count && index < 5; index++) summary += "\n警告: " + warnings[index];
        Debug.Log(summary);
        EditorUtility.DisplayDialog("Magnetic Puzzle", summary, "閉じる");
    }
}
#endif
