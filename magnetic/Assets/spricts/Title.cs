using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Title : MonoBehaviour
{
    [SerializeField] private GameObject MainMenu;
    [SerializeField] private GameObject StageSelect;
    [SerializeField] private string[] StageNames;
    [SerializeField] private EventSystem eventSystem;
    [SerializeField] private GameObject[] StageButtons;

    [Header("任意: ステージ別記録表示")]
    [Tooltip("未設定でも、各ステージボタンへ記録表示を自動追加します。")]
    [SerializeField] private TextMeshProUGUI[] StageRecordTexts;

    // 既存コードからの参照を保ちつつ、PlayerPrefsの進行状況と同期します。
    public static int ClearCount = 0;

    private void Start()
    {
        ClearCount = Mathf.Max(ClearCount, GameProgressStore.MaxClearedStage);
        UpdateStageButtons();
        UpdateStageRecords();
    }

    private void UpdateStageButtons()
    {
        if (StageButtons == null || StageButtons.Length == 0) return;

        int lastUnlockedIndex = Mathf.Clamp(ClearCount, 0, StageButtons.Length - 1);
        for (int index = 0; index < StageButtons.Length; index++)
        {
            if (StageButtons[index] == null || !StageButtons[index].TryGetComponent(out Button button)) continue;
            button.interactable = index <= lastUnlockedIndex && IsStageInBuildSettings(index);
            // 1-7、1-8はテスト用ステージなので、新しい記録UIを追加しません。
            if (IsEnhancedStage(index))
            {
                TextMeshProUGUI runtimeLabel = EnsureRuntimeRecordLabel(button);
                if (runtimeLabel != null) runtimeLabel.text = BuildRecordText(index);
            }
        }
    }

    private void UpdateStageRecords()
    {
        if (StageNames == null) return;
        int recordCount = Mathf.Min(StageRecordTexts?.Length ?? 0, StageNames.Length);
        for (int index = 0; index < recordCount; index++)
        {
            if (StageRecordTexts[index] != null && IsEnhancedStage(index))
            {
                StageRecordTexts[index].text = BuildRecordText(index);
            }
        }
    }

    public void Gamestart()
    {
        if (IsSceneInBuildSettings("1-1")) SceneManager.LoadScene("1-1");
    }

    public void Stageselect()
    {
        if (MainMenu != null) MainMenu.SetActive(false);
        if (StageSelect != null) StageSelect.SetActive(true);
        UpdateStageButtons();
    }

    public void ToMainMenu()
    {
        if (MainMenu != null) MainMenu.SetActive(true);
        if (StageSelect != null) StageSelect.SetActive(false);
    }

    public void StageSelectButton(GameObject clickedButton)
    {
        GameObject selectedButton = clickedButton;
        if (selectedButton == null && eventSystem != null) selectedButton = eventSystem.currentSelectedGameObject;
        if (selectedButton == null || StageNames == null || StageNames.Length == 0) return;

        // ボタン名が不正でも配列範囲外へアクセスしないようにします。
        if (!Int32.TryParse(selectedButton.name, out int stageIndex)) stageIndex = 0;
        stageIndex = Mathf.Clamp(stageIndex, 0, StageNames.Length - 1);
        string sceneName = StageNames[stageIndex];
        if (!string.IsNullOrWhiteSpace(sceneName) && IsSceneInBuildSettings(sceneName))
        {
            SceneManager.LoadScene(sceneName);
        }
    }

    private string BuildRecordText(int index)
    {
        if (StageNames == null || index < 0 || index >= StageNames.Length) return string.Empty;
        string sceneName = StageNames[index];
        if (!IsSceneInBuildSettings(sceneName)) return "ステージ " + (index + 1) + "\n利用不可";

        StageRecord record = GameProgressStore.GetRecord(sceneName);
        string status = record.cleared ? "クリア済み" : "未クリア";
        string lockText = index > ClearCount ? "\n🔒 ロック中" : "";
        string weight = record.hasBestWeight ? record.bestWeight.ToString("F2") + "kg" : "--";
        string magnets = record.hasBestMagnetCount ? record.bestMagnetCount + "本" : "--";
        string time = record.hasBestTime ? record.bestTime.ToString("F1") + "秒" : "--";
        string operations = record.hasBestOperations ? record.bestOperations + "回" : "--";
        return "ステージ " + (index + 1) + "\n" + status + lockText +
            "\n★ " + record.bestStars + "　重量 " + weight +
            "\n磁石 " + magnets + "　時間 " + time + "　操作 " + operations;
    }

    private static TextMeshProUGUI EnsureRuntimeRecordLabel(Button button)
    {
        Transform existing = button.transform.Find("MagneticPuzzleStageRecord");
        if (existing != null) return existing.GetComponent<TextMeshProUGUI>();

        TextMeshProUGUI sourceLabel = button.GetComponentInChildren<TextMeshProUGUI>(true);
        GameObject labelObject = new GameObject("MagneticPuzzleStageRecord", typeof(RectTransform));
        labelObject.transform.SetParent(button.transform, false);
        RectTransform rect = labelObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0.52f);
        rect.offsetMin = new Vector2(8f, 8f);
        rect.offsetMax = new Vector2(-8f, -4f);
        TextMeshProUGUI label = labelObject.AddComponent<TextMeshProUGUI>();
        label.fontSize = 17f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.raycastTarget = false;
        if (sourceLabel != null && sourceLabel.font != null)
        {
            label.font = sourceLabel.font;
        }
        else if (TMP_Settings.defaultFontAsset != null)
        {
            label.font = TMP_Settings.defaultFontAsset;
        }
        return label;
    }

    private bool IsStageInBuildSettings(int index)
    {
        return StageNames != null && index >= 0 && index < StageNames.Length && IsSceneInBuildSettings(StageNames[index]);
    }

    private bool IsEnhancedStage(int index)
    {
        return StageNames != null && index >= 0 && index < StageNames.Length &&
            MagneticPuzzleSession.IsPlayableStage(StageNames[index]);
    }

    private static bool IsSceneInBuildSettings(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName)) return false;
        string path = "Assets/Scenes/" + sceneName.Trim() + ".unity";
        return SceneUtility.GetBuildIndexByScenePath(path) >= 0;
    }
}
