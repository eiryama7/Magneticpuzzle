using UnityEngine;

/// <summary>
/// ステージごとのクリア記録をPlayerPrefsへ保存する専用クラスです。
/// 既存の星数・重量キーも残し、過去の記録を可能な範囲で読み継ぎます。
/// </summary>
public static class GameProgressStore
{
    private const string KeyPrefix = "MagneticPuzzle.Progress.";
    private const string MaxClearedStageKey = KeyPrefix + "MaxClearedStage";

    public static int MaxClearedStage => PlayerPrefs.GetInt(MaxClearedStageKey, 0);

    public static StageRecord GetRecord(string stageId)
    {
        StageRecord record = new StageRecord
        {
            stageId = stageId,
            cleared = HasClear(stageId),
            bestStars = GetBestStars(stageId)
        };

        record.hasBestWeight = TryGetBestWeight(stageId, out record.bestWeight);
        record.hasBestMagnetCount = TryGetBestMagnetCount(stageId, out record.bestMagnetCount);
        record.hasBestTime = TryGetBestTime(stageId, out record.bestTime);
        record.hasBestOperations = TryGetBestOperations(stageId, out record.bestOperations);
        return record;
    }

    /// <summary>
    /// 旧呼び出しとの互換用です。追加計測値がない場合もクリアと星・重量を保存します。
    /// </summary>
    public static StageRecordUpdate RecordClear(string stageId, int stageNumber, int stars, float weight)
    {
        return RecordClear(stageId, stageNumber, stars, weight, -1, -1f, -1);
    }

    /// <summary>
    /// クリア結果を更新し、どの項目が自己ベストになったかを返します。
    /// </summary>
    public static StageRecordUpdate RecordClear(
        string stageId,
        int stageNumber,
        int stars,
        float weight,
        int magnetCount,
        float clearTime,
        int operations)
    {
        StageRecord before = GetRecord(stageId);
        StageRecordUpdate update = new StageRecordUpdate
        {
            stageId = stageId,
            starsNewRecord = !before.cleared || stars > before.bestStars,
            weightNewRecord = !before.hasBestWeight || weight < before.bestWeight,
            magnetCountNewRecord = magnetCount >= 0 &&
                (!before.hasBestMagnetCount || magnetCount < before.bestMagnetCount),
            timeNewRecord = clearTime >= 0f &&
                (!before.hasBestTime || clearTime < before.bestTime),
            operationsNewRecord = operations >= 0 &&
                (!before.hasBestOperations || operations < before.bestOperations)
        };

        if (string.IsNullOrWhiteSpace(stageId) || float.IsNaN(weight) || float.IsInfinity(weight))
        {
            return update;
        }

        string safeStageId = stageId.Trim();
        int safeStageNumber = Mathf.Max(0, stageNumber);
        int safeStars = Mathf.Clamp(stars, 0, 3);
        float safeWeight = Mathf.Max(0f, weight);

        PlayerPrefs.SetInt(GetStageKey(safeStageId, "Cleared"), 1);
        if (safeStageNumber > MaxClearedStage)
        {
            PlayerPrefs.SetInt(MaxClearedStageKey, safeStageNumber);
        }

        string starsKey = GetStageKey(safeStageId, "Stars");
        // 星0も初回クリアとして保存し、未記録値と混同しません。
        if (!PlayerPrefs.HasKey(starsKey) || safeStars > PlayerPrefs.GetInt(starsKey, 0))
        {
            PlayerPrefs.SetInt(starsKey, safeStars);
        }

        string weightKey = GetStageKey(safeStageId, "BestWeight");
        if (!PlayerPrefs.HasKey(weightKey) || safeWeight < PlayerPrefs.GetFloat(weightKey))
        {
            PlayerPrefs.SetFloat(weightKey, safeWeight);
        }

        if (magnetCount >= 0)
        {
            string magnetCountKey = GetStageKey(safeStageId, "BestMagnetCount");
            if (!PlayerPrefs.HasKey(magnetCountKey) || magnetCount < PlayerPrefs.GetInt(magnetCountKey))
            {
                PlayerPrefs.SetInt(magnetCountKey, Mathf.Max(0, magnetCount));
            }
        }

        if (clearTime >= 0f && !float.IsNaN(clearTime) && !float.IsInfinity(clearTime))
        {
            string timeKey = GetStageKey(safeStageId, "BestTime");
            if (!PlayerPrefs.HasKey(timeKey) || clearTime < PlayerPrefs.GetFloat(timeKey))
            {
                PlayerPrefs.SetFloat(timeKey, Mathf.Max(0f, clearTime));
            }
        }

        if (operations >= 0)
        {
            string operationsKey = GetStageKey(safeStageId, "BestOperations");
            if (!PlayerPrefs.HasKey(operationsKey) || operations < PlayerPrefs.GetInt(operationsKey))
            {
                PlayerPrefs.SetInt(operationsKey, Mathf.Max(0, operations));
            }
        }

        PlayerPrefs.Save();
        return update;
    }

    public static bool HasClear(string stageId)
    {
        if (string.IsNullOrWhiteSpace(stageId))
        {
            return false;
        }

        // 旧版は重量キーだけを持つ場合があるため、互換フォールバックを用意します。
        return PlayerPrefs.GetInt(GetStageKey(stageId, "Cleared"), 0) == 1 ||
            PlayerPrefs.HasKey(GetStageKey(stageId, "BestWeight"));
    }

    /// <summary>以前の公開メソッド名を残し、既存コードやシーン拡張との互換性を保ちます。</summary>
    public static bool IsCleared(string stageId)
    {
        return HasClear(stageId);
    }

    public static int GetBestStars(string stageId)
    {
        return PlayerPrefs.GetInt(GetStageKey(stageId, "Stars"), 0);
    }

    public static bool TryGetBestWeight(string stageId, out float bestWeight)
    {
        return TryGetFloat(stageId, "BestWeight", out bestWeight);
    }

    public static bool TryGetBestMagnetCount(string stageId, out int bestMagnetCount)
    {
        return TryGetInt(stageId, "BestMagnetCount", out bestMagnetCount);
    }

    public static bool TryGetBestTime(string stageId, out float bestTime)
    {
        return TryGetFloat(stageId, "BestTime", out bestTime);
    }

    public static bool TryGetBestOperations(string stageId, out int bestOperations)
    {
        return TryGetInt(stageId, "BestOperations", out bestOperations);
    }

    private static bool TryGetFloat(string stageId, string valueName, out float value)
    {
        string key = GetStageKey(stageId, valueName);
        if (!PlayerPrefs.HasKey(key))
        {
            value = 0f;
            return false;
        }

        value = PlayerPrefs.GetFloat(key);
        return true;
    }

    private static bool TryGetInt(string stageId, string valueName, out int value)
    {
        string key = GetStageKey(stageId, valueName);
        if (!PlayerPrefs.HasKey(key))
        {
            value = 0;
            return false;
        }

        value = PlayerPrefs.GetInt(key);
        return true;
    }

    private static string GetStageKey(string stageId, string valueName)
    {
        return KeyPrefix + (stageId ?? string.Empty).Trim() + "." + valueName;
    }
}

/// <summary>ステージ選択・結果画面で使う保存済み記録です。</summary>
public struct StageRecord
{
    public string stageId;
    public bool cleared;
    public int bestStars;
    public bool hasBestWeight;
    public float bestWeight;
    public bool hasBestMagnetCount;
    public int bestMagnetCount;
    public bool hasBestTime;
    public float bestTime;
    public bool hasBestOperations;
    public int bestOperations;
}

/// <summary>今回のクリアで自己ベストを更新した項目を表します。</summary>
public struct StageRecordUpdate
{
    public string stageId;
    public bool starsNewRecord;
    public bool weightNewRecord;
    public bool magnetCountNewRecord;
    public bool timeNewRecord;
    public bool operationsNewRecord;
}
