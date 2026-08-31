using UnityEngine;

/// <summary>
/// クリア状況・最高星数・最小重量をPlayerPrefsへ保存します。
/// オンラインランキングとは独立しているため、オフラインでも進行状況を保持できます。
/// </summary>
public static class GameProgressStore
{
    private const string KeyPrefix = "MagneticPuzzle.Progress.";
    private const string MaxClearedStageKey = KeyPrefix + "MaxClearedStage";

    public static int MaxClearedStage => PlayerPrefs.GetInt(MaxClearedStageKey, 0);

    public static void RecordClear(string stageId, int stageNumber, int stars, float weight)
    {
        if (string.IsNullOrWhiteSpace(stageId) || float.IsNaN(weight) || float.IsInfinity(weight))
        {
            return;
        }

        int safeStageNumber = Mathf.Max(0, stageNumber);
        int safeStars = Mathf.Clamp(stars, 0, 3);
        float safeWeight = Mathf.Max(0f, weight);

        if (safeStageNumber > MaxClearedStage)
        {
            PlayerPrefs.SetInt(MaxClearedStageKey, safeStageNumber);
        }

        string starsKey = GetStageKey(stageId, "Stars");
        if (safeStars > PlayerPrefs.GetInt(starsKey, 0))
        {
            PlayerPrefs.SetInt(starsKey, safeStars);
        }

        string weightKey = GetStageKey(stageId, "BestWeight");
        if (!PlayerPrefs.HasKey(weightKey) || safeWeight < PlayerPrefs.GetFloat(weightKey))
        {
            PlayerPrefs.SetFloat(weightKey, safeWeight);
        }

        // 星0クリアでも「未クリア」と区別できる専用フラグを保存します。
        PlayerPrefs.SetInt(GetStageKey(stageId, "Cleared"), 1);

        PlayerPrefs.Save();
    }

    public static int GetBestStars(string stageId)
    {
        if (string.IsNullOrWhiteSpace(stageId))
        {
            return 0;
        }

        return PlayerPrefs.GetInt(GetStageKey(stageId, "Stars"), 0);
    }

    public static bool IsCleared(string stageId)
    {
        if (string.IsNullOrWhiteSpace(stageId))
        {
            return false;
        }

        // 旧保存データは最小重量があればクリア済みとして引き継ぎます。
        return PlayerPrefs.GetInt(GetStageKey(stageId, "Cleared"), 0) == 1 ||
               PlayerPrefs.HasKey(GetStageKey(stageId, "BestWeight"));
    }

    public static bool TryGetBestWeight(string stageId, out float bestWeight)
    {
        if (string.IsNullOrWhiteSpace(stageId))
        {
            bestWeight = 0f;
            return false;
        }

        string key = GetStageKey(stageId, "BestWeight");
        if (!PlayerPrefs.HasKey(key))
        {
            bestWeight = 0f;
            return false;
        }

        bestWeight = PlayerPrefs.GetFloat(key);
        return true;
    }

    private static string GetStageKey(string stageId, string valueName)
    {
        return KeyPrefix + stageId.Trim() + "." + valueName;
    }
}
