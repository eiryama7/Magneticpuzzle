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
        EnsureStageSelectHeader();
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
                ApplyStageButtonLayout(button, index);
                ApplyRecordPanelColor(button, index);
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
        if (!IsSceneInBuildSettings(sceneName)) return "<b>利用不可</b>\nステージデータがありません";

        StageRecord record = GameProgressStore.GetRecord(sceneName);
        if (index > ClearCount)
        {
            return "<color=#F6D365><b>ロック中</b></color>\n前のステージをクリアすると\nプレイできます";
        }
        if (!record.cleared)
        {
            return "<color=#9CCBFF><b>未クリア</b></color>\n記録はまだありません";
        }

        string weight = record.hasBestWeight ? record.bestWeight.ToString("F2") + "kg" : "--";
        string magnets = record.hasBestMagnetCount ? record.bestMagnetCount + "本" : "--";
        string time = record.hasBestTime ? record.bestTime.ToString("F1") + "秒" : "--";
        string operations = record.hasBestOperations ? record.bestOperations + "回" : "--";
        return "<color=#82E6A0><b>クリア済み　" + BuildStars(record.bestStars) + "</b></color>" +
            "\n重量  " + weight +
            "\n磁石 " + magnets + "　時間 " + time +
            "\n操作 " + operations;
    }

    private static TextMeshProUGUI EnsureRuntimeRecordLabel(Button button)
    {
        Transform existing = button.transform.Find("MagneticPuzzleRecordPanel/MagneticPuzzleStageRecord") ??
            button.transform.Find("MagneticPuzzleStageRecord");
        if (existing != null) return existing.GetComponent<TextMeshProUGUI>();

        TextMeshProUGUI sourceLabel = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (sourceLabel != null)
        {
            // 既存の「1-1」表示は上半分だけに置き、記録表示と重ならないようにします。
            RectTransform sourceRect = sourceLabel.rectTransform;
            sourceRect.anchorMin = new Vector2(0.06f, 0.51f);
            sourceRect.anchorMax = new Vector2(0.94f, 0.94f);
            sourceRect.offsetMin = Vector2.zero;
            sourceRect.offsetMax = Vector2.zero;
            sourceLabel.alignment = TextAlignmentOptions.Center;
            sourceLabel.enableAutoSizing = true;
            sourceLabel.fontSizeMin = 36f;
            sourceLabel.fontSizeMax = 72f;
            sourceLabel.color = new Color(0.035f, 0.055f, 0.08f, 1f);
            sourceLabel.raycastTarget = false;
        }

        GameObject panelObject = new GameObject("MagneticPuzzleRecordPanel", typeof(RectTransform), typeof(Image));
        panelObject.transform.SetParent(button.transform, false);
        RectTransform panelRect = panelObject.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.055f, 0.055f);
        panelRect.anchorMax = new Vector2(0.945f, 0.51f);
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = Vector2.zero;
        Image panelImage = panelObject.GetComponent<Image>();
        panelImage.color = new Color(0.045f, 0.09f, 0.16f, 0.94f);
        panelImage.raycastTarget = false;

        GameObject labelObject = new GameObject("MagneticPuzzleStageRecord", typeof(RectTransform));
        labelObject.transform.SetParent(panelObject.transform, false);
        RectTransform rect = labelObject.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(10f, 8f);
        rect.offsetMax = new Vector2(-10f, -6f);
        TextMeshProUGUI label = labelObject.AddComponent<TextMeshProUGUI>();
        label.fontSize = 22f;
        label.enableAutoSizing = true;
        label.fontSizeMin = 15f;
        label.fontSizeMax = 22f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.overflowMode = TextOverflowModes.Truncate;
        label.lineSpacing = 4f;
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

    private static void ApplyStageButtonLayout(Button button, int index)
    {
        RectTransform rect = button.GetComponent<RectTransform>();
        if (rect == null) return;

        int column = index % 3;
        int row = index / 3;
        rect.anchoredPosition = new Vector2((column - 1) * 330f, row == 0 ? 255f : -75f);
        rect.sizeDelta = new Vector2(300f, 300f);
    }

    private static void ApplyRecordPanelColor(Button button, int index)
    {
        Transform panelTransform = button.transform.Find("MagneticPuzzleRecordPanel");
        if (panelTransform == null || !panelTransform.TryGetComponent(out Image panelImage)) return;

        if (index > ClearCount)
        {
            panelImage.color = new Color(0.13f, 0.14f, 0.17f, 0.96f);
            return;
        }

        string stageId = "1-" + (index + 1);
        panelImage.color = GameProgressStore.HasClear(stageId)
            ? new Color(0.035f, 0.12f, 0.15f, 0.96f)
            : new Color(0.045f, 0.09f, 0.16f, 0.95f);
    }

    private void EnsureStageSelectHeader()
    {
        if (StageSelect == null || StageSelect.transform.Find("MagneticPuzzleStageSelectHeader") != null)
        {
            return;
        }

        TextMeshProUGUI sourceLabel = StageButtons != null && StageButtons.Length > 0 && StageButtons[0] != null
            ? StageButtons[0].GetComponentInChildren<TextMeshProUGUI>(true)
            : null;
        GameObject headerObject = new GameObject("MagneticPuzzleStageSelectHeader", typeof(RectTransform));
        headerObject.transform.SetParent(StageSelect.transform, false);
        RectTransform headerRect = headerObject.GetComponent<RectTransform>();
        headerRect.anchorMin = new Vector2(0.5f, 0.5f);
        headerRect.anchorMax = new Vector2(0.5f, 0.5f);
        headerRect.anchoredPosition = new Vector2(0f, 485f);
        headerRect.sizeDelta = new Vector2(900f, 80f);
        TextMeshProUGUI header = headerObject.AddComponent<TextMeshProUGUI>();
        header.text = "ステージ選択";
        header.fontSize = 44f;
        header.alignment = TextAlignmentOptions.Center;
        header.color = new Color(0.035f, 0.055f, 0.08f, 1f);
        header.raycastTarget = false;
        if (sourceLabel != null && sourceLabel.font != null) header.font = sourceLabel.font;
    }

    private static string BuildStars(int stars)
    {
        int safeStars = Mathf.Clamp(stars, 0, 3);
        return new string('★', safeStars) + new string('☆', 3 - safeStars);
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
