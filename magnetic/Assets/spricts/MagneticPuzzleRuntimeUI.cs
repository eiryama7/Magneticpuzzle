using System;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 既存Canvasへ追加する最小限のゲームUIです。
/// シーンPrefabの参照を壊さず、未設定のUIでも機能を利用できるようにします。
/// </summary>
public class MagneticPuzzleRuntimeUI : MonoBehaviour
{
    private const string HelpShownKey = "MagneticPuzzle.HelpShown.v1";

    private Canvas canvas;
    private TextMeshProUGUI statsText;
    private TextMeshProUGUI previewMessageText;
    private TextMeshProUGUI modalText;
    private TextMeshProUGUI resultTitleText;
    private TextMeshProUGUI resultStarsText;
    private TextMeshProUGUI resultDetailText;
    private TextMeshProUGUI rankingStageText;
    private TextMeshProUGUI rankingListText;
    private TextMeshProUGUI rankingYourScoreText;
    private GameObject modalRoot;
    private GameObject resultRoot;
    private GameObject rankingRoot;
    private GameObject retryChoiceRoot;
    private Button undoButton;
    private Button deleteAllButton;
    private Button resultRetryButton;
    private Button resultTitleButton;
    private Button resultRankingButton;
    private Button resultNextButton;
    private Button rankingSendButton;
    private TextMeshProUGUI rankingSendButtonText;
    private TMP_InputField rankingNameInput;
    private RankingSystem currentRankingSystem;
    private StageRulePanel stageRulePanel;
    private instantiatemagumeto placementController;
    private Goalcontroll goalController;
    private PlayerControler playerController;
    private TMP_FontAsset uiFont;
    private float timeScaleBeforeModal = 1f;
    private bool firstHelpIsOpen;
    private bool built;
    private string lastStatsText;
    private StageRuleRuntime subscribedRuleRuntime;
    private bool statsDirty = true;
    private bool hasStatsSnapshot;
    private int lastStatsElapsedDecisecond = -1;
    private float lastStatsWeight;
    private int lastStatsOperationCount;
    private int lastStatsMagnetCount;
    private bool lastStatsRulesActive;

    public static MagneticPuzzleRuntimeUI Instance { get; private set; }
    public static bool IsModalOpen { get; private set; }

    private void Awake()
    {
        if (!MagneticPuzzleSession.IsPlayableStage(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name))
        {
            enabled = false;
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        Build();
        placementController = FindFirstObjectByType<instantiatemagumeto>();
        goalController = FindFirstObjectByType<Goalcontroll>();
        playerController = FindFirstObjectByType<PlayerControler>();
        subscribedRuleRuntime = StageRuleRuntime.Active;
        if (subscribedRuleRuntime != null)
        {
            subscribedRuleRuntime.StateChanged += OnRuleStateChanged;
        }
        RefreshStatsIfNeeded(true);
        if (built && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "1-1" &&
            PlayerPrefs.GetInt(HelpShownKey, 0) == 0)
        {
            OpenHelp(true);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            IsModalOpen = false;
        }
        if (subscribedRuleRuntime != null)
        {
            subscribedRuleRuntime.StateChanged -= OnRuleStateChanged;
        }
    }

    private void Update()
    {
        if (!built)
        {
            return;
        }

        MagneticPuzzleSession session = MagneticPuzzleSession.Active;
        if (session != null)
        {
            RefreshStatsIfNeeded(false);
        }

        bool canEdit = !PlayerControler.Playing && !IsModalOpen;
        if (undoButton != null)
        {
            undoButton.interactable = canEdit && placementController != null && placementController.CanUndo;
        }
        if (deleteAllButton != null)
        {
            deleteAllButton.interactable = canEdit && placementController != null && placementController.UserMagnetCount > 0;
        }
    }

    private void OnRuleStateChanged()
    {
        statsDirty = true;
        RefreshStatsIfNeeded(false);
    }

    private void RefreshStatsIfNeeded(bool force)
    {
        MagneticPuzzleSession session = MagneticPuzzleSession.Active;
        if (session == null || statsText == null)
        {
            return;
        }

        StageRuleRuntime runtime = StageRuleRuntime.Active;
        bool rulesActive = runtime != null && runtime.IsRulesEnabled;
        int magnetCount = placementController != null ? placementController.UserMagnetCount : 0;
        int elapsedDecisecond = Mathf.FloorToInt(session.ElapsedTime * 10f);
        bool changed = force || statsDirty || !hasStatsSnapshot ||
            lastStatsElapsedDecisecond != elapsedDecisecond ||
            !Mathf.Approximately(lastStatsWeight, PlayerControler.weights) ||
            lastStatsOperationCount != session.OperationCount ||
            lastStatsMagnetCount != magnetCount ||
            lastStatsRulesActive != rulesActive;
        if (!changed)
        {
            return;
        }

        string stats = BuildStatsText(session);
        if (stats != lastStatsText)
        {
            lastStatsText = stats;
            statsText.text = stats;
        }
        lastStatsElapsedDecisecond = elapsedDecisecond;
        lastStatsWeight = PlayerControler.weights;
        lastStatsOperationCount = session.OperationCount;
        lastStatsMagnetCount = magnetCount;
        lastStatsRulesActive = rulesActive;
        hasStatsSnapshot = true;
        statsDirty = false;
    }

    private void Build()
    {
        if (built)
        {
            return;
        }

        // 既存の日本語表示に使われているフォントを継承し、実行時UIの文字化けを防ぎます。
        uiFont = FindSceneFont();

        // 既存Canvasの描画順・RenderModeを変更すると従来UIが隠れるため、専用Canvasを作ります。
        GameObject canvasObject = new GameObject("MagneticPuzzleRuntimeCanvas");
        canvasObject.transform.SetParent(transform, false);
        canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();
        RectTransform root = CreateRect("MagneticPuzzleRuntimeUI", canvas.transform,
            new Vector2(0f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
        root.SetAsLastSibling();

        stageRulePanel = FindFirstObjectByType<StageRulePanel>();
        if (stageRulePanel == null)
        {
            stageRulePanel = gameObject.AddComponent<StageRulePanel>();
        }
        stageRulePanel.Initialize(root, StageRuleRuntime.Active);

        GameObject toolbar = CreatePanel("ActionToolbar", root, new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(24f, -104f), new Vector2(680f, 80f),
            new Color(0.04f, 0.07f, 0.12f, 0.82f), false);
        undoButton = CreateButton("Undo", toolbar.transform, "Undo", new Vector2(10f, -10f),
            new Vector2(130f, 58f), () => placementController?.UndoLastMagnet());
        deleteAllButton = CreateButton("DeleteAll", toolbar.transform, "全削除", new Vector2(150f, -10f),
            new Vector2(130f, 58f), () => placementController?.DeleteAllUserMagnets());
        previewMessageText = CreateText("PlacementMessage", toolbar.transform, "", 20,
            TextAnchor.MiddleLeft, Color.white, new Vector2(294f, -10f), new Vector2(370f, 58f));

        statsText = CreateText("Stats", root, "", 24, TextAnchor.UpperRight, Color.white,
            new Vector2(-230f, -120f), new Vector2(360f, 150f), new Vector2(1f, 1f), new Vector2(1f, 1f));
        CreateButton("HelpButton", root, "？ ヘルプ", new Vector2(-230f, -290f), new Vector2(160f, 58f),
            () => OpenHelp(false), new Vector2(1f, 1f), new Vector2(1f, 1f));

        BuildHelpPanel(root);
        BuildResultPanel(root);
        BuildRankingPanel(root);
        BuildRetryChoicePanel(root);
        built = true;
    }

    private void BuildHelpPanel(RectTransform root)
    {
        modalRoot = CreatePanel("HelpModal", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
            new Color(0f, 0f, 0f, 0.72f), true);
        GameObject card = CreatePanel("HelpCard", modalRoot.transform, new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(940f, 640f),
            new Color(0.08f, 0.12f, 0.2f, 0.98f), true);
        CreateText("HelpTitle", card.transform, "操作方法", 36, TextAnchor.UpperCenter, Color.white,
            new Vector2(0f, -28f), new Vector2(840f, 70f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        modalText = CreateText("HelpText", card.transform, HelpMessage(), 24, TextAnchor.UpperLeft,
            Color.white, new Vector2(54f, -120f), new Vector2(832f, 390f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        CreateButton("HelpClose", card.transform, "閉じる", new Vector2(54f, 28f), new Vector2(250f, 64f),
            CloseHelp, Vector2.zero, Vector2.zero);
        CreateButton("HelpStart", card.transform, "配置を始める", new Vector2(330f, 28f), new Vector2(350f, 64f),
            StartGameFromHelp, Vector2.zero, Vector2.zero);
        modalRoot.SetActive(false);
    }

    private void BuildResultPanel(RectTransform root)
    {
        resultRoot = CreatePanel("ResultModal", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
            new Color(0f, 0f, 0f, 0.78f), true);
        GameObject card = CreatePanel("ResultCard", resultRoot.transform, new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 760f),
            new Color(0.08f, 0.12f, 0.2f, 0.98f), true);
        resultTitleText = CreateText("ResultTitle", card.transform, "RESULT", 40, TextAnchor.UpperCenter,
            Color.white, new Vector2(0f, -24f), new Vector2(900f, 65f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        resultStarsText = CreateText("ResultStars", card.transform, "☆☆☆", 58, TextAnchor.MiddleCenter,
            new Color(1f, 0.82f, 0.18f, 1f), new Vector2(0f, -96f), new Vector2(900f, 100f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        resultDetailText = CreateText("ResultDetails", card.transform, "", 22, TextAnchor.UpperLeft,
            Color.white, new Vector2(76f, -196f), new Vector2(848f, 390f), new Vector2(0f, 1f), new Vector2(0f, 1f));
        // NEW RECORDの数が多い場合もボタン領域へはみ出さないよう、範囲内で自動縮小します。
        resultDetailText.enableAutoSizing = true;
        resultDetailText.fontSizeMin = 16f;
        resultDetailText.fontSizeMax = 22f;
        resultDetailText.overflowMode = TextOverflowModes.Truncate;
        resultRetryButton = CreateButton("ResultRetry", card.transform, "リトライ", new Vector2(40f, 24f),
            new Vector2(180f, 64f), OpenRetryChoice, Vector2.zero, Vector2.zero);
        resultTitleButton = CreateButton("ResultTitleButton", card.transform, "タイトルへ", new Vector2(235f, 24f),
            new Vector2(180f, 64f), () => goalController?.Gotitle(), Vector2.zero, Vector2.zero);
        resultRankingButton = CreateButton("ResultRanking", card.transform, "ランキング", new Vector2(430f, 24f),
            new Vector2(180f, 64f), () => goalController?.ranking(), Vector2.zero, Vector2.zero);
        resultNextButton = CreateButton("ResultNext", card.transform, "次のステージ", new Vector2(625f, 24f),
            new Vector2(335f, 64f), () => goalController?.nextstage(), Vector2.zero, Vector2.zero);
        resultRoot.SetActive(false);
    }

    private void BuildRankingPanel(RectTransform root)
    {
        rankingRoot = CreatePanel("RankingModal", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
            new Color(0f, 0f, 0f, 0.78f), true);
        GameObject card = CreatePanel("RankingCard", rankingRoot.transform, new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000f, 760f),
            new Color(0.08f, 0.12f, 0.2f, 0.98f), true);

        CreateText("RankingTitle", card.transform, "RANKING", 40, TextAnchor.UpperCenter,
            Color.white, new Vector2(0f, -24f), new Vector2(900f, 65f),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        rankingStageText = CreateText("RankingStage", card.transform, "", 22, TextAnchor.UpperCenter,
            new Color(1f, 0.82f, 0.18f, 1f), new Vector2(0f, -84f), new Vector2(900f, 45f),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));

        GameObject listPanel = CreatePanel("RankingListPanel", card.transform, new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(54f, -142f), new Vector2(570f, 500f),
            new Color(0.035f, 0.06f, 0.11f, 0.88f), false);
        CreateText("RankingListHeader", listPanel.transform, "順位　プレイヤー　　　　　　　　重量", 20,
            TextAnchor.UpperLeft, new Color(0.65f, 0.78f, 0.94f, 1f),
            new Vector2(24f, -18f), new Vector2(522f, 42f));
        rankingListText = CreateText("RankingList", listPanel.transform, "ランキングを読み込み中...", 23,
            TextAnchor.UpperLeft, Color.white, new Vector2(24f, -68f), new Vector2(522f, 404f));
        rankingListText.enableAutoSizing = true;
        rankingListText.fontSizeMin = 16f;
        rankingListText.fontSizeMax = 23f;
        rankingListText.overflowMode = TextOverflowModes.Truncate;

        GameObject entryPanel = CreatePanel("RankingEntryPanel", card.transform, new Vector2(0f, 1f),
            new Vector2(0f, 1f), new Vector2(650f, -142f), new Vector2(296f, 500f),
            new Color(0.035f, 0.06f, 0.11f, 0.88f), false);
        CreateText("RankingEntryTitle", entryPanel.transform, "あなたの記録", 25, TextAnchor.UpperCenter,
            Color.white, new Vector2(0f, -22f), new Vector2(296f, 45f),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        rankingYourScoreText = CreateText("RankingYourScore", entryPanel.transform, "", 20,
            TextAnchor.UpperCenter, new Color(1f, 0.82f, 0.18f, 1f), new Vector2(0f, -80f),
            new Vector2(264f, 70f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        CreateText("RankingNameLabel", entryPanel.transform, "プレイヤー名", 18, TextAnchor.UpperLeft,
            new Color(0.78f, 0.84f, 0.94f, 1f), new Vector2(18f, -168f), new Vector2(260f, 32f));
        rankingNameInput = CreateInputField("RankingNameInput", entryPanel.transform, "名前を入力",
            new Vector2(18f, -205f), new Vector2(260f, 58f));
        rankingSendButton = CreateButton("RankingSend", entryPanel.transform, "ランキングへ送信",
            new Vector2(18f, -282f), new Vector2(260f, 62f), () => currentRankingSystem?.SendScore());
        rankingSendButtonText = rankingSendButton.GetComponentInChildren<TextMeshProUGUI>();
        CreateButton("RankingRefresh", entryPanel.transform, "ランキングを更新",
            new Vector2(18f, -362f), new Vector2(260f, 62f), () => currentRankingSystem?.LoadMaxScore());

        CreateButton("RankingBack", card.transform, "リザルトへ戻る", new Vector2(40f, 24f),
            new Vector2(300f, 64f), () => goalController?.result(), Vector2.zero, Vector2.zero);
        CreateButton("RankingTitleButton", card.transform, "タイトルへ", new Vector2(360f, 24f),
            new Vector2(250f, 64f), () => goalController?.Gotitle(), Vector2.zero, Vector2.zero);
        CreateButton("RankingRetry", card.transform, "リトライ", new Vector2(630f, 24f),
            new Vector2(330f, 64f), OpenRetryChoice, Vector2.zero, Vector2.zero);
        rankingRoot.SetActive(false);
    }

    private void BuildRetryChoicePanel(RectTransform root)
    {
        // クリア後だけ表示し、作った配置を試し直すか最初から組み直すかを選べるようにします。
        retryChoiceRoot = CreatePanel("RetryChoiceModal", root, Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.84f), true);
        GameObject card = CreatePanel("RetryChoiceCard", retryChoiceRoot.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
            new Vector2(820f, 470f), new Color(0.08f, 0.12f, 0.2f, 0.99f), true);
        CreateText("RetryChoiceTitle", card.transform, "リトライ方法を選択", 36,
            TextAnchor.UpperCenter, Color.white, new Vector2(0f, -34f), new Vector2(740f, 60f),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        CreateText("RetryChoiceDescription", card.transform,
            "クリアしたときの磁石配置を残して試し直すか、\n配置した磁石をすべて消して最初から組み直すか選べます。",
            23, TextAnchor.UpperCenter, new Color(0.82f, 0.87f, 0.96f, 1f),
            new Vector2(0f, -112f), new Vector2(720f, 90f),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
        CreateButton("RetryKeepPlacement", card.transform, "配置を残してリトライ",
            new Vector2(54f, 142f), new Vector2(340f, 76f), RetryKeepingPlacement,
            Vector2.zero, Vector2.zero);
        CreateButton("RetryClearPlacement", card.transform, "配置を消してリトライ",
            new Vector2(426f, 142f), new Vector2(340f, 76f), RetryClearingPlacement,
            Vector2.zero, Vector2.zero);
        CreateButton("RetryChoiceCancel", card.transform, "キャンセル",
            new Vector2(235f, 42f), new Vector2(350f, 64f), CloseRetryChoice,
            Vector2.zero, Vector2.zero);
        retryChoiceRoot.SetActive(false);
    }

    private void OpenRetryChoice()
    {
        if (goalController == null)
        {
            return;
        }

        // 失敗時は配置を失わない従来のリトライを維持し、クリア後だけ選択を表示します。
        if (!Goalcontroll.HasClearedCurrentStage || retryChoiceRoot == null)
        {
            goalController.restart();
            return;
        }

        retryChoiceRoot.SetActive(true);
        retryChoiceRoot.transform.SetAsLastSibling();
        IsModalOpen = true;
    }

    private void RetryKeepingPlacement()
    {
        CloseRetryChoice();
        goalController?.restart();
    }

    private void RetryClearingPlacement()
    {
        CloseRetryChoice();
        goalController?.restartWithoutUserMagnets();
    }

    private void CloseRetryChoice()
    {
        if (retryChoiceRoot != null)
        {
            retryChoiceRoot.SetActive(false);
        }

        IsModalOpen = (resultRoot != null && resultRoot.activeSelf) ||
            (rankingRoot != null && rankingRoot.activeSelf) ||
            (modalRoot != null && modalRoot.activeSelf);
    }

    public void SetPreviewMessage(string message)
    {
        if (previewMessageText != null)
        {
            previewMessageText.text = message ?? string.Empty;
            previewMessageText.color = Color.white;
        }
    }

    // StageRulePanelを追加した後に実表示を更新する拡張入口です。
    public void RefreshRulePanel()
    {
        stageRulePanel?.RefreshRulePanel();
    }

    private string BuildStatsText(MagneticPuzzleSession session)
    {
        StageRuleRuntime runtime = StageRuleRuntime.Active;
        if (runtime == null || !runtime.IsRulesEnabled)
        {
            float maxWeight = Mathf.Max(0.01f, PlayerControler.MaxWeight);
            int magnetCount = placementController != null ? placementController.UserMagnetCount : 0;
            return "重量 " + PlayerControler.weights.ToString("F2") + "/" + maxWeight.ToString("F2") +
                " kg\n磁石 " + magnetCount + "本\n時間 " + session.ElapsedTime.ToString("F1") +
                " 秒\n操作 " + session.OperationCount + " 回";
        }

        StageRuleSnapshot snapshot = runtime.GetSnapshot();
        StageRuleConfig config = runtime.Config;
        StringBuilder builder = new StringBuilder();
        if (config.showWeight && config.useWeightLimit)
            builder.Append("重量 ").Append(snapshot.currentWeight.ToString("F2")).Append('/').Append(snapshot.maximumWeight.ToString("F2")).AppendLine(" kg");
        if (config.showMagnetCount && config.useMaximumMagnetCount)
            builder.Append("磁石 ").Append(snapshot.magnetCount).Append('/').Append(snapshot.maximumMagnetCount).AppendLine("本");
        if (config.showRemainingTime && config.useTimeLimit)
            builder.Append("残り時間 ").Append(Mathf.Max(0f, snapshot.remainingTime).ToString("F1")).AppendLine(" 秒");
        if (config.showRemainingOperations && config.useOperationLimit)
            builder.Append("残り操作 ").Append(snapshot.remainingOperations).AppendLine(" 回");
        return builder.ToString().TrimEnd();
    }

    public void OpenHelp(bool firstDisplay)
    {
        if (!built || resultRoot == null || resultRoot.activeSelf)
        {
            return;
        }

        firstHelpIsOpen = firstDisplay;
        timeScaleBeforeModal = Time.timeScale;
        Time.timeScale = 0f;
        IsModalOpen = true;
        modalRoot.SetActive(true);
    }

    public void CloseHelp()
    {
        if (modalRoot != null)
        {
            modalRoot.SetActive(false);
        }

        if (firstHelpIsOpen)
        {
            PlayerPrefs.SetInt(HelpShownKey, 1);
            PlayerPrefs.Save();
        }

        firstHelpIsOpen = false;
        IsModalOpen = resultRoot != null && resultRoot.activeSelf;
        Time.timeScale = timeScaleBeforeModal;
    }

    private void StartGameFromHelp()
    {
        // 初回説明を閉じただけで物理演算を開始すると、磁石を置けなくなるため配置状態を維持します。
        CloseHelp();
        playerController?.FocusGameFromUI();
    }

    public void ShowResult(int stars, float weight, float maxWeight, int magnetCount, float clearTime,
        int operations, StageRecordUpdate recordUpdate)
    {
        if (!built)
        {
            return;
        }

        resultTitleText.text = "STAGE CLEAR";
        resultStarsText.text = "☆☆☆";
        resultDetailText.text = BuildResultText(stars, weight, maxWeight, magnetCount, clearTime, operations, recordUpdate);
        resultRetryButton.interactable = false;
        resultTitleButton.interactable = false;
        resultRankingButton.interactable = false;
        resultNextButton.interactable = false;
        resultRoot.SetActive(true);
        IsModalOpen = true;
        SetDisplayedStars(0);
    }

    public void ShowFailure(string reason)
    {
        if (!built)
        {
            return;
        }

        resultTitleText.text = "FAILED";
        resultStarsText.text = "";
        StageRuleRuntime runtime = StageRuleRuntime.Active;
        bool resetAllowed = runtime == null || !runtime.IsRulesEnabled || !runtime.Config.prohibitReset;
        string resetMessage = resetAllowed
            ? "\n\nRキーまたはリトライで開始前の状態へ戻せます。"
            : "\n\nこのステージではリセットできません。タイトルへ戻ることはできます。";
        resultDetailText.text = (string.IsNullOrWhiteSpace(reason) ? "挑戦に失敗しました" : reason) + resetMessage;
        resultRetryButton.interactable = resetAllowed;
        resultTitleButton.interactable = true;
        resultRankingButton.interactable = false;
        resultNextButton.interactable = false;
        resultRoot.SetActive(true);
        IsModalOpen = true;
    }

    public void SetDisplayedStars(int stars)
    {
        if (resultStarsText == null)
        {
            return;
        }

        int safeStars = Mathf.Clamp(stars, 0, 3);
        resultStarsText.text = "";
        for (int index = 0; index < 3; index++)
        {
            resultStarsText.text += index < safeStars ? "★" : "☆";
        }
    }

    public void SetResultButtonsInteractable(bool interactable)
    {
        if (resultRetryButton != null) resultRetryButton.interactable = interactable;
        if (resultTitleButton != null) resultTitleButton.interactable = interactable;
        if (resultRankingButton != null)
        {
            resultRankingButton.interactable = interactable && goalController != null && goalController.HasRankingUI;
        }
        if (resultNextButton != null) resultNextButton.interactable = interactable;
    }

    public void HideResult()
    {
        if (resultRoot != null)
        {
            resultRoot.SetActive(false);
        }
        if (rankingRoot != null)
        {
            rankingRoot.SetActive(false);
        }
        if (retryChoiceRoot != null)
        {
            retryChoiceRoot.SetActive(false);
        }
        IsModalOpen = modalRoot != null && modalRoot.activeSelf;
    }

    /// <summary>既存のランキング通信処理を使い、リザルトと統一したカードUIを表示します。</summary>
    public bool ShowRanking(RankingSystem rankingSystem)
    {
        if (!built || rankingRoot == null || rankingSystem == null)
        {
            return false;
        }

        currentRankingSystem = rankingSystem;
        if (resultRoot != null) resultRoot.SetActive(false);
        rankingStageText.text = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + "  重量ランキング";
        rankingRoot.SetActive(true);
        IsModalOpen = true;

        // 通信・入力検証は既存RankingSystemへ任せ、表示先だけ新しいUIへ差し替えます。
        currentRankingSystem.AttachRuntimeView(rankingNameInput, rankingListText, rankingSendButton,
            rankingSendButtonText, rankingYourScoreText);
        currentRankingSystem.LoadMaxScore();
        return true;
    }

    /// <summary>ランキング画面の戻るボタンから、保持している最新リザルトを再表示します。</summary>
    public void ShowCachedResult()
    {
        if (!built || resultRoot == null)
        {
            return;
        }

        if (rankingRoot != null) rankingRoot.SetActive(false);
        if (retryChoiceRoot != null) retryChoiceRoot.SetActive(false);
        resultRoot.SetActive(true);
        IsModalOpen = true;
        SetResultButtonsInteractable(true);
    }

    private static string BuildResultText(int stars, float weight, float maxWeight, int magnetCount, float clearTime,
        int operations, StageRecordUpdate update)
    {
        StageRecord best = GameProgressStore.GetRecord(update.stageId);
        string newStars = update.starsNewRecord ? "  NEW RECORD" : "";
        string newWeight = update.weightNewRecord ? "  NEW RECORD" : "";
        string newMagnets = update.magnetCountNewRecord ? "  NEW RECORD" : "";
        string newTime = update.timeNewRecord ? "  NEW RECORD" : "";
        string newOperations = update.operationsNewRecord ? "  NEW RECORD" : "";
        string bestWeight = best.hasBestWeight ? best.bestWeight.ToString("F2") + " kg" : "未記録";
        string bestMagnets = best.hasBestMagnetCount ? best.bestMagnetCount + "本" : "未記録";
        string bestTime = best.hasBestTime ? best.bestTime.ToString("F1") + " 秒" : "未記録";
        string bestOperations = best.hasBestOperations ? best.bestOperations + " 回" : "未記録";
        return "獲得スター　" + stars + "個" + newStars +
            "\n使用重量　" + weight.ToString("F2") + "/" + maxWeight.ToString("F2") + " kg" + newWeight +
            "\n配置磁石　" + magnetCount + "本" + newMagnets +
            "\nクリア時間　" + clearTime.ToString("F1") + " 秒" + newTime +
            "\n操作回数　" + operations + " 回" + newOperations +
            "\n\n自己ベスト\n星 " + best.bestStars + "個" +
            "\n重量 " + bestWeight +
            "\n磁石 " + bestMagnets +
            "\n時間 " + bestTime +
            "\n操作 " + bestOperations;
    }

    private static string HelpMessage()
    {
        return "磁石ボタンを選び、ホワイトボード上を2回クリックして配置\n" +
            "右クリックを押しながらドラッグ：画面移動\n" +
            "マウスホイール：拡大・縮小\n" +
            "Spaceまたは開始ボタン：物理演算開始\n" +
            "Rまたはリセットボタン：やり直し\n" +
            "Backspace：選択中の磁石を削除\n" +
            "Esc：選択や配置をキャンセル\n" +
            "Undo：直前の配置を取り消す\n" +
            "全削除：配置した磁石をすべて削除";
    }

    private static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 anchoredPosition, Vector2 sizeDelta)
    {
        GameObject objectRoot = new GameObject(name, typeof(RectTransform));
        RectTransform rect = objectRoot.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        // 固定アンカーではアンカーと同じpivotにすると、左上・右上・左下基準の座標が直感どおりになります。
        if (anchorMin == anchorMax)
        {
            rect.pivot = anchorMin;
        }
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = sizeDelta;
        return rect;
    }

    private static GameObject CreatePanel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 anchoredPosition, Vector2 sizeDelta, Color color, bool raycastTarget)
    {
        RectTransform rect = CreateRect(name, parent, anchorMin, anchorMax, anchoredPosition, sizeDelta);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = raycastTarget;
        return rect.gameObject;
    }

    private TextMeshProUGUI CreateText(string name, Transform parent, string text, float fontSize,
        TextAnchor alignment, Color color, Vector2 position, Vector2 size, Vector2? anchorMin = null,
        Vector2? anchorMax = null)
    {
        RectTransform rect = CreateRect(name, parent, anchorMin ?? new Vector2(0f, 1f), anchorMax ?? new Vector2(0f, 1f), position, size);
        TextMeshProUGUI label = rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = fontSize;
        label.alignment = ConvertAlignment(alignment);
        label.color = color;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.raycastTarget = false;
        if (uiFont != null)
        {
            label.font = uiFont;
        }
        else if (TMP_Settings.defaultFontAsset != null)
        {
            label.font = TMP_Settings.defaultFontAsset;
        }
        return label;
    }

    private static TMP_FontAsset FindSceneFont()
    {
        TextMeshProUGUI[] labels = FindObjectsByType<TextMeshProUGUI>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        TMP_FontAsset fallback = null;
        for (int index = 0; index < labels.Length; index++)
        {
            TextMeshProUGUI label = labels[index];
            if (label == null || label.font == null)
            {
                continue;
            }

            fallback ??= label.font;
            string currentText = label.text ?? string.Empty;
            for (int characterIndex = 0; characterIndex < currentText.Length; characterIndex++)
            {
                if (currentText[characterIndex] > 127)
                {
                    return label.font;
                }
            }
        }
        return fallback ?? TMP_Settings.defaultFontAsset;
    }

    private static TextAlignmentOptions ConvertAlignment(TextAnchor alignment)
    {
        switch (alignment)
        {
            case TextAnchor.UpperCenter: return TextAlignmentOptions.Top;
            case TextAnchor.UpperRight: return TextAlignmentOptions.TopRight;
            case TextAnchor.MiddleCenter: return TextAlignmentOptions.Center;
            case TextAnchor.MiddleRight: return TextAlignmentOptions.MidlineRight;
            case TextAnchor.LowerCenter: return TextAlignmentOptions.Bottom;
            case TextAnchor.LowerRight: return TextAlignmentOptions.BottomRight;
            case TextAnchor.LowerLeft: return TextAlignmentOptions.BottomLeft;
            case TextAnchor.MiddleLeft: return TextAlignmentOptions.MidlineLeft;
            default: return TextAlignmentOptions.TopLeft;
        }
    }

    private Button CreateButton(string name, Transform parent, string label, Vector2 position, Vector2 size,
        Action onClick, Vector2? anchorMin = null, Vector2? anchorMax = null)
    {
        RectTransform rect = CreateRect(name, parent, anchorMin ?? new Vector2(0f, 1f), anchorMax ?? new Vector2(0f, 1f), position, size);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = new Color(0.12f, 0.32f, 0.55f, 0.98f);
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        if (onClick != null)
        {
            button.onClick.AddListener(() => onClick());
        }

        CreateText(name + "Label", rect, label, 22f, TextAnchor.MiddleCenter, Color.white,
            Vector2.zero, Vector2.zero, Vector2.zero, Vector2.one);
        return button;
    }

    private TMP_InputField CreateInputField(string name, Transform parent, string placeholderText,
        Vector2 position, Vector2 size)
    {
        RectTransform rect = CreateRect(name, parent, new Vector2(0f, 1f), new Vector2(0f, 1f), position, size);
        Image background = rect.gameObject.AddComponent<Image>();
        background.color = new Color(0.92f, 0.95f, 1f, 1f);

        TMP_InputField input = rect.gameObject.AddComponent<TMP_InputField>();
        input.targetGraphic = background;
        input.characterLimit = SupabaseRankingClient.MaxDisplayNameLength;
        input.lineType = TMP_InputField.LineType.SingleLine;

        RectTransform textArea = CreateRect("TextArea", rect, Vector2.zero, Vector2.one,
            Vector2.zero, new Vector2(-28f, -12f));
        TextMeshProUGUI placeholder = CreateText("Placeholder", textArea, placeholderText, 20,
            TextAnchor.MiddleLeft, new Color(0.35f, 0.4f, 0.5f, 0.7f), Vector2.zero, Vector2.zero,
            Vector2.zero, Vector2.one);
        TextMeshProUGUI valueText = CreateText("Text", textArea, "", 20, TextAnchor.MiddleLeft,
            new Color(0.08f, 0.12f, 0.2f, 1f), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.one);
        valueText.textWrappingMode = TextWrappingModes.NoWrap;
        input.textViewport = textArea;
        input.placeholder = placeholder;
        input.textComponent = valueText;
        return input;
    }
}
