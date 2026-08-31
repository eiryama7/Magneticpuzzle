using System;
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

    /// <summary>チャレンジの現在バージョン記録を読み込みます。過去バージョンの記録も保持します。</summary>
    public static ChallengeRecord GetChallengeRecord(string stageId, string challengeId, int configVersion)
    {
        ChallengeRecord record = new ChallengeRecord
        {
            stageId = stageId,
            challengeId = challengeId,
            configVersion = configVersion,
            savedConfigVersion = -1
        };
        if (!TryGetChallengeIds(stageId, challengeId, out string safeStageId, out string safeChallengeId))
        {
            return record;
        }

        string prefix = GetChallengeKeyPrefix(safeStageId, safeChallengeId);
        record.completed = PlayerPrefs.GetInt(prefix + "Completed", 0) == 1;
        record.savedConfigVersion = PlayerPrefs.GetInt(prefix + "ConfigVersion", -1);
        record.completedInCurrentVersion = record.completed && record.savedConfigVersion == configVersion;
        record.completedAtUtcTicks = TryParseTicks(PlayerPrefs.GetString(prefix + "CompletedAt", string.Empty));
        record.hasBestWeight = TryGetChallengeFloat(prefix + "BestWeight", out record.bestWeight);
        record.hasBestTime = TryGetChallengeFloat(prefix + "BestTime", out record.bestTime);
        record.hasBestOperations = TryGetChallengeInt(prefix + "BestOperations", out record.bestOperations);
        record.hasBestMagnetCount = TryGetChallengeInt(prefix + "BestMagnetCount", out record.bestMagnetCount);
        return record;
    }

    /// <summary>
    /// クリア確定時だけ呼び出し、設定された記録項目を最小値基準で更新します。
    /// </summary>
    public static ChallengeRecord RecordChallengeCompletion(
        string stageId, string challengeId, int configVersion, float weight, float clearTime,
        int operations, int magnetCount, bool saveChallengeCompletion, bool saveBestWeight,
        bool saveBestTime, bool saveBestOperations, bool saveBestMagnetCount)
    {
        ChallengeRecord empty = GetChallengeRecord(stageId, challengeId, configVersion);
        if (!TryGetChallengeIds(stageId, challengeId, out string safeStageId, out string safeChallengeId))
        {
            return empty;
        }

        string prefix = GetChallengeKeyPrefix(safeStageId, safeChallengeId);
        bool wrote = false;
        if (saveChallengeCompletion)
        {
            PlayerPrefs.SetInt(prefix + "Completed", 1);
            PlayerPrefs.SetString(prefix + "CompletedAt", DateTime.UtcNow.Ticks.ToString());
            PlayerPrefs.SetInt(prefix + "ConfigVersion", Mathf.Max(0, configVersion));
            wrote = true;
        }
        if (saveBestWeight && IsValidNonNegative(weight) &&
            (!PlayerPrefs.HasKey(prefix + "BestWeight") || weight < PlayerPrefs.GetFloat(prefix + "BestWeight")))
        {
            PlayerPrefs.SetFloat(prefix + "BestWeight", weight);
            wrote = true;
        }
        if (saveBestTime && IsValidNonNegative(clearTime) &&
            (!PlayerPrefs.HasKey(prefix + "BestTime") || clearTime < PlayerPrefs.GetFloat(prefix + "BestTime")))
        {
            PlayerPrefs.SetFloat(prefix + "BestTime", clearTime);
            wrote = true;
        }
        if (saveBestOperations && operations >= 0 &&
            (!PlayerPrefs.HasKey(prefix + "BestOperations") || operations < PlayerPrefs.GetInt(prefix + "BestOperations")))
        {
            PlayerPrefs.SetInt(prefix + "BestOperations", operations);
            wrote = true;
        }
        if (saveBestMagnetCount && magnetCount >= 0 &&
            (!PlayerPrefs.HasKey(prefix + "BestMagnetCount") || magnetCount < PlayerPrefs.GetInt(prefix + "BestMagnetCount")))
        {
            PlayerPrefs.SetInt(prefix + "BestMagnetCount", magnetCount);
            wrote = true;
        }

        if (wrote)
        {
            // 完了フラグを保存しない設定でも、更新したベスト記録がどのConfig版かを残します。
            if (!saveChallengeCompletion)
            {
                PlayerPrefs.SetInt(prefix + "ConfigVersion", Mathf.Max(0, configVersion));
            }
            PlayerPrefs.Save();
        }
        return GetChallengeRecord(safeStageId, safeChallengeId, configVersion);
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

    private static bool TryGetChallengeIds(string stageId, string challengeId, out string safeStageId, out string safeChallengeId)
    {
        safeStageId = (stageId ?? string.Empty).Trim();
        safeChallengeId = (challengeId ?? string.Empty).Trim();
        return !string.IsNullOrWhiteSpace(safeStageId) && !string.IsNullOrWhiteSpace(safeChallengeId);
    }

    private static string GetChallengeKeyPrefix(string stageId, string challengeId)
    {
        return KeyPrefix.Replace("Progress.", "Challenge.") + stageId + "." + challengeId + ".";
    }

    private static bool TryGetChallengeFloat(string key, out float value)
    {
        if (!PlayerPrefs.HasKey(key)) { value = 0f; return false; }
        value = PlayerPrefs.GetFloat(key);
        return IsValidNonNegative(value);
    }

    private static bool TryGetChallengeInt(string key, out int value)
    {
        if (!PlayerPrefs.HasKey(key)) { value = 0; return false; }
        value = PlayerPrefs.GetInt(key);
        return value >= 0;
    }

    private static long TryParseTicks(string value)
    {
        return long.TryParse(value, out long ticks) && ticks >= 0 ? ticks : 0L;
    }

    private static bool IsValidNonNegative(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0f;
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

public struct ChallengeRecord
{
    public string stageId;
    public string challengeId;
    public int configVersion;
    public int savedConfigVersion;
    public bool completed;
    public bool completedInCurrentVersion;
    public long completedAtUtcTicks;
    public bool hasBestWeight;
    public float bestWeight;
    public bool hasBestTime;
    public float bestTime;
    public bool hasBestOperations;
    public int bestOperations;
    public bool hasBestMagnetCount;
    public int bestMagnetCount;
}
