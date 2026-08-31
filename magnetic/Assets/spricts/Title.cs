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
    [Tooltip("未設定でも動作します。設定すると最高星数と最小重量を表示します。")]
    [SerializeField] private TextMeshProUGUI[] StageRecordTexts;

    // 既存コードからの参照を保ちつつ、起動時にPlayerPrefsの保存値と同期します。
    public static int ClearCount = 0;

    void Start()
    {
        ClearCount = Mathf.Max(ClearCount, GameProgressStore.MaxClearedStage);
        UpdateStageButtons();
        UpdateStageRecords();
    }

    private void UpdateStageButtons()
    {
        if (StageButtons == null || StageButtons.Length == 0)
        {
            return;
        }

        int lastUnlockedIndex = Mathf.Clamp(ClearCount, 0, StageButtons.Length - 1);
        for (int index = 0; index < StageButtons.Length; index++)
        {
            if (StageButtons[index] != null && StageButtons[index].TryGetComponent(out Button button))
            {
                button.interactable = index <= lastUnlockedIndex;
            }
        }
    }

    private void UpdateStageRecords()
    {
        if (StageRecordTexts == null || StageNames == null)
        {
            return;
        }

        int recordCount = Mathf.Min(StageRecordTexts.Length, StageNames.Length);
        for (int index = 0; index < recordCount; index++)
        {
            TextMeshProUGUI recordText = StageRecordTexts[index];
            if (recordText == null)
            {
                continue;
            }

            string stageId = StageNames[index];
            int stars = GameProgressStore.GetBestStars(stageId);
            if (GameProgressStore.IsCleared(stageId) &&
                GameProgressStore.TryGetBestWeight(stageId, out float bestWeight))
            {
                recordText.text = "★" + stars + "  " + bestWeight.ToString("F2") + "kg";
            }
            else
            {
                recordText.text = "未クリア";
            }
        }
    }

    public void Gamestart()
    {
        SceneManager.LoadScene("1-1");
    }

    public void Stageselect()
    {
        if (MainMenu != null)
        {
            MainMenu.SetActive(false);
        }
        if (StageSelect != null)
        {
            StageSelect.SetActive(true);
        }
        UpdateStageRecords();
    }

    public void ToMainMenu()
    {
        if (MainMenu != null)
        {
            MainMenu.SetActive(true);
        }
        if (StageSelect != null)
        {
            StageSelect.SetActive(false);
        }
    }

    public void StageSelectButton(GameObject clickedButton)
    {
        GameObject selectedButton = clickedButton;
        if (selectedButton == null && eventSystem != null)
        {
            selectedButton = eventSystem.currentSelectedGameObject;
        }

        if (selectedButton == null || StageNames == null || StageNames.Length == 0)
        {
            return;
        }

        // ボタン名が不正でも配列範囲外へアクセスしないようにします。
        if (!Int32.TryParse(selectedButton.name, out int stageIndex))
        {
            stageIndex = 0;
        }
        stageIndex = Mathf.Clamp(stageIndex, 0, StageNames.Length - 1);

        if (!string.IsNullOrWhiteSpace(StageNames[stageIndex]))
        {
            SceneManager.LoadScene(StageNames[stageIndex]);
        }
    }
}
