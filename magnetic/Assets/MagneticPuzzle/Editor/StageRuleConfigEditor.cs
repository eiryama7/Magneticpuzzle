#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(StageRuleConfig))]
public class StageRuleConfigEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawProperties("基本情報", "stageId", "displayName", "challengeId", "configVersion", "rulesEnabled");

        DrawProperties("磁石数", "useMaximumMagnetCount");
        if (Find("useMaximumMagnetCount").boolValue)
            DrawPropertiesIndented("maximumMagnetCount");
        DrawProperties("", "requireExactMagnetCountOnClear");
        if (Find("requireExactMagnetCountOnClear").boolValue)
            DrawPropertiesIndented("requiredMagnetCountOnClear");

        DrawProperties("重量", "useWeightLimit");
        if (Find("useWeightLimit").boolValue)
            DrawPropertiesIndented("maximumWeight", "weightLimitBehavior");

        DrawProperties("時間", "useTimeLimit");
        if (Find("useTimeLimit").boolValue)
            DrawPropertiesIndented("timeLimitSeconds", "timerStartTiming");

        DrawProperties("操作回数", "useOperationLimit");
        if (Find("useOperationLimit").boolValue)
            DrawPropertiesIndented("maximumOperationCount", "operationLimitBehavior");

        DrawProperties("禁止操作", "prohibitReset");
        DrawProperties("ゴール", "requireAllBallsSimultaneously");
        if (Find("requireAllBallsSimultaneously").boolValue)
            DrawPropertiesIndented("simultaneousGoalHoldSeconds");

        DrawProperties("スイッチ", "requireSwitchNeverReleased", "requiredSwitches");
        DrawProperties("ギミック", "requiredGimmicks");

        DrawProperties("失敗条件", "useFallFailure");
        if (Find("useFallFailure").boolValue) DrawPropertiesIndented("fallThresholdY");
        DrawProperties("", "useStoppedBallFailure");
        if (Find("useStoppedBallFailure").boolValue)
            DrawPropertiesIndented("stoppedVelocityThreshold", "stoppedDurationSeconds");

        DrawProperties("UI", "showRulesAtStageStart", "showRulePanelDuringPlay", "showRemainingTime",
            "showRemainingOperations", "showMagnetCount", "showWeight", "showSwitchProgress",
            "showGimmickProgress", "showTemporaryConditionMessages");
        DrawProperties("保存", "saveChallengeCompletion", "saveBestWeight", "saveBestTime",
            "saveBestOperations", "saveBestMagnetCount");

        serializedObject.ApplyModifiedProperties();
    }

    private SerializedProperty Find(string propertyName) => serializedObject.FindProperty(propertyName);

    private void DrawProperties(string header, params string[] propertyNames)
    {
        if (!string.IsNullOrEmpty(header)) EditorGUILayout.LabelField(header, EditorStyles.boldLabel);
        for (int index = 0; index < propertyNames.Length; index++)
        {
            SerializedProperty property = Find(propertyNames[index]);
            if (property != null) EditorGUILayout.PropertyField(property, true);
        }
    }

    private void DrawPropertiesIndented(params string[] propertyNames)
    {
        EditorGUI.indentLevel++;
        DrawProperties("", propertyNames);
        EditorGUI.indentLevel--;
    }
}
#endif
