#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;

public class ChallengeProgressStoreTests
{
    [Test]
    public void ChallengeProgress_最小値とConfigVersionを保存する()
    {
        const string stageId = "__codex_challenge_stage__";
        const string challengeId = "weight";
        DeleteKeys(stageId, challengeId);

        GameProgressStore.RecordChallengeCompletion(stageId, challengeId, 2, 10f, 20f, 8, 3, true, true, true, true, true);
        GameProgressStore.RecordChallengeCompletion(stageId, challengeId, 3, 12f, 30f, 9, 4, true, true, true, true, true);
        GameProgressStore.RecordChallengeCompletion(stageId, challengeId, 3, 7f, 15f, 5, 2, true, true, true, true, true);

        ChallengeRecord record = GameProgressStore.GetChallengeRecord(stageId, challengeId, 3);
        Assert.That(record.completed, Is.True);
        Assert.That(record.completedInCurrentVersion, Is.True);
        Assert.That(record.savedConfigVersion, Is.EqualTo(3));
        Assert.That(record.bestWeight, Is.EqualTo(7f).Within(0.0001f));
        Assert.That(record.bestTime, Is.EqualTo(15f).Within(0.0001f));
        Assert.That(record.bestOperations, Is.EqualTo(5));
        Assert.That(record.bestMagnetCount, Is.EqualTo(2));

        ChallengeRecord oldVersion = GameProgressStore.GetChallengeRecord(stageId, challengeId, 2);
        Assert.That(oldVersion.completed, Is.True);
        Assert.That(oldVersion.completedInCurrentVersion, Is.False);
        DeleteKeys(stageId, challengeId);
    }

    [Test]
    public void ChallengeProgress_空IDと不正値を保存しない()
    {
        const string stageId = "__codex_invalid_challenge__";
        const string challengeId = "invalid";
        DeleteKeys(stageId, challengeId);

        GameProgressStore.RecordChallengeCompletion(" ", challengeId, 1, 1f, 1f, 1, 1, true, true, true, true, true);
        GameProgressStore.RecordChallengeCompletion(stageId, challengeId, 1, float.NaN, float.PositiveInfinity,
            -1, -1, false, true, true, true, true);

        ChallengeRecord record = GameProgressStore.GetChallengeRecord(stageId, challengeId, 1);
        Assert.That(record.completed, Is.False);
        Assert.That(record.hasBestWeight, Is.False);
        Assert.That(record.hasBestTime, Is.False);
        Assert.That(record.hasBestOperations, Is.False);
        Assert.That(record.hasBestMagnetCount, Is.False);
        DeleteKeys(stageId, challengeId);
    }

    private static void DeleteKeys(string stageId, string challengeId)
    {
        string prefix = "MagneticPuzzle.Challenge." + stageId + "." + challengeId + ".";
        PlayerPrefs.DeleteKey(prefix + "Completed");
        PlayerPrefs.DeleteKey(prefix + "CompletedAt");
        PlayerPrefs.DeleteKey(prefix + "BestWeight");
        PlayerPrefs.DeleteKey(prefix + "BestTime");
        PlayerPrefs.DeleteKey(prefix + "BestOperations");
        PlayerPrefs.DeleteKey(prefix + "BestMagnetCount");
        PlayerPrefs.DeleteKey(prefix + "ConfigVersion");
        PlayerPrefs.Save();
    }
}
#endif
