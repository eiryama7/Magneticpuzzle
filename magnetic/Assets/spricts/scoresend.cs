using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class RankingSystem : MonoBehaviour
{
    [Header("UI設定")]
    [SerializeField] private TMP_InputField nameInputField;
    [SerializeField] private TextMeshProUGUI maxScoreText;
    [SerializeField] private Button sendButton;
    [SerializeField] private TextMeshProUGUI sendButtonText;
    [SerializeField] private TextMeshProUGUI yourScoreText;

    private SupabaseRankingClient rankingClient;
    private string stageId;

    private void Start()
    {
        EnsureInitialized();
        StartCoroutine(netscore());
    }

    private void EnsureInitialized()
    {
        if (rankingClient != null)
        {
            return;
        }

        stageId = SceneManager.GetActiveScene().name;
        SupabaseConfig config = Resources.Load<SupabaseConfig>("SupabaseConfig");
        rankingClient = new SupabaseRankingClient(config);
    }

    /// <summary>既存の通信処理を保ったまま、強化版ランキングUIを表示先として接続します。</summary>
    public void AttachRuntimeView(TMP_InputField runtimeNameInput, TextMeshProUGUI runtimeRankingText,
        Button runtimeSendButton, TextMeshProUGUI runtimeSendButtonText, TextMeshProUGUI runtimeScoreText)
    {
        EnsureInitialized();
        nameInputField = runtimeNameInput;
        maxScoreText = runtimeRankingText;
        sendButton = runtimeSendButton;
        sendButtonText = runtimeSendButtonText;
        yourScoreText = runtimeScoreText;
    }

    // スコア送信
    public void SendScore()
    {
        EnsureInitialized();
        if (rankingClient == null)
        {
            ShowError("ランキング機能を初期化できませんでした。");
            return;
        }

        if (!SupabaseRankingClient.IsValidStageId(stageId))
        {
            ShowError("このステージではランキングを利用できません。");
            return;
        }

        if (!Goalcontroll.HasClearedCurrentStage)
        {
            ShowError("ステージをクリアするとスコアを送信できます。");
            return;
        }

        string input = nameInputField == null ? string.Empty : nameInputField.text;
        if (!SupabaseRankingClient.TryValidateDisplayName(input, out string normalizedName, out string validationError))
        {
            ShowError(validationError);
            return;
        }

        int score = Mathf.RoundToInt(PlayerControler.weights * 100f);
        if (score < 0)
        {
            ShowError("スコアが送信可能な範囲外です。");
            return;
        }

        StartCoroutine(PostScore(normalizedName, score));
    }

    // 最高スコア取得
    public void LoadMaxScore()
    {
        EnsureInitialized();
        StartCoroutine(netscore());
        if (yourScoreText != null)
        {
            yourScoreText.text = "あなたのスコア: " + PlayerControler.weights.ToString("F2") + "/" + PlayerControler.MaxWeight + "kg";
        }
    }

    private IEnumerator PostScore(string name, int score)
    {
        SetSendButtonState(false, "送信中...");
        SupabaseRankingClient.Result<int> result = null;
        yield return rankingClient.SubmitBestScore(stageId, name, score, value => result = value);

        if (result != null && result.Success)
        {
            Debug.Log("Supabaseへのスコア送信に成功しました。Score: " + result.Value);
            SetSendButtonState(true, "もう一度送信");
            LoadMaxScore();
            yield break;
        }

        string message = result?.ErrorMessage ?? "スコアの送信に失敗しました。";
        Debug.LogError(message);
        SetSendButtonState(true, "再送信");
        ShowError(message);
    }

    public IEnumerator netscore()
    {
        EnsureInitialized();
        if (rankingClient == null)
        {
            ShowError("ランキング機能を初期化できませんでした。");
            yield break;
        }

        if (!SupabaseRankingClient.IsValidStageId(stageId))
        {
            ShowError("このステージではランキングを利用できません。");
            yield break;
        }

        if (maxScoreText != null)
        {
            maxScoreText.text = "ランキングを読み込み中...";
        }

        SupabaseRankingClient.Result<List<SupabaseRankingClient.LeaderboardEntry>> result = null;
        yield return rankingClient.FetchLeaderboard(stageId, value => result = value);

        if (result == null || !result.Success)
        {
            string message = result?.ErrorMessage ?? "ランキングの取得に失敗しました。";
            Debug.LogError(message);
            ShowError(message);
            yield break;
        }

        RenderLeaderboard(result.Value);
    }

    // Existing scene/prefab event compatibility.
    public IEnumerator getScore()
    {
        yield return netscore();
    }

    private void RenderLeaderboard(List<SupabaseRankingClient.LeaderboardEntry> entries)
    {
        if (maxScoreText == null)
        {
            return;
        }

        if (entries == null || entries.Count == 0)
        {
            maxScoreText.text = "まだランキング記録がありません。";
            return;
        }

        System.Text.StringBuilder builder = new System.Text.StringBuilder();
        for (int index = 0; index < entries.Count; index++)
        {
            SupabaseRankingClient.LeaderboardEntry entry = entries[index];
            builder.Append(index + 1)
                .Append("位　")
                .Append(entry.display_name)
                .Append(" : ")
                .Append(((float)entry.best_score / 100f).ToString("F2"))
                .Append("kg");

            if (index < entries.Count - 1)
            {
                builder.AppendLine();
            }
        }

        maxScoreText.text = builder.ToString();
    }

    private void ShowError(string message)
    {
        Debug.LogWarning(message);
        if (maxScoreText != null)
        {
            maxScoreText.text = message;
        }
    }

    private void SetSendButtonState(bool interactable, string label)
    {
        if (sendButton != null)
        {
            sendButton.interactable = interactable;
        }

        if (sendButtonText != null)
        {
            sendButtonText.text = label;
        }
    }
}
