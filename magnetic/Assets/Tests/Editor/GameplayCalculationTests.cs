#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;

public class GameplayCalculationTests
{
    [Test]
    public void PlacementController_コンポーネント追加時に例外を出さない()
    {
        GameObject testObject = new GameObject("__placement_controller_test__");

        Assert.DoesNotThrow(() => testObject.AddComponent<instantiatemagumeto>());
        Assert.That(instantiatemagumeto.magunets, Is.Null);

        Object.DestroyImmediate(testObject);
    }

    [Test]
    public void MagnetWeight_通常磁石は体積に比例する()
    {
        float weight = MagnetWeightCalculator.Calculate(new Vector3(2f, 0.3f, 1f), 47.75f);

        Assert.That(weight, Is.EqualTo(3f).Within(0.0001f));
    }

    [Test]
    public void MagnetWeight_二倍磁力は重量も二倍になる()
    {
        Vector3 scale = new Vector3(2f, 0.3f, 1f);

        float normalWeight = MagnetWeightCalculator.Calculate(scale, 47.75f);
        float doubleWeight = MagnetWeightCalculator.Calculate(scale, 95.5f);

        Assert.That(doubleWeight, Is.EqualTo(normalWeight * 2f).Within(0.0001f));
    }

    [TestCase(7.49f, 15f, 3)]
    [TestCase(7.50f, 15f, 2)]
    [TestCase(11.24f, 15f, 2)]
    [TestCase(11.25f, 15f, 1)]
    [TestCase(14.99f, 15f, 1)]
    [TestCase(15.00f, 15f, 0)]
    [TestCase(22.50f, 15f, 0)]
    public void StageScore_重量境界どおりの星数になる(float weight, float maxWeight, int expectedStars)
    {
        Assert.That(StageScoreCalculator.CalculateStars(weight, maxWeight), Is.EqualTo(expectedStars));
    }

    [Test]
    public void ProgressStore_最高星と最小重量を保持する()
    {
        const string stageId = "__codex_progress_test__";
        DeleteTestProgress(stageId);

        // stageNumber=0にして、実際のステージ解放状況をテストから変更しません。
        GameProgressStore.RecordClear(stageId, 0, 1, 12f);
        GameProgressStore.RecordClear(stageId, 0, 3, 7f);
        GameProgressStore.RecordClear(stageId, 0, 2, 9f);

        Assert.That(GameProgressStore.GetBestStars(stageId), Is.EqualTo(3));
        Assert.That(GameProgressStore.IsCleared(stageId), Is.True);
        Assert.That(GameProgressStore.TryGetBestWeight(stageId, out float bestWeight), Is.True);
        Assert.That(bestWeight, Is.EqualTo(7f).Within(0.0001f));

        DeleteTestProgress(stageId);
    }

    [Test]
    public void ProgressStore_星0クリアもクリア済みとして保持する()
    {
        const string stageId = "__codex_zero_star_progress_test__";
        DeleteTestProgress(stageId);

        GameProgressStore.RecordClear(stageId, 0, 0, 15f);

        Assert.That(GameProgressStore.IsCleared(stageId), Is.True);
        Assert.That(GameProgressStore.GetBestStars(stageId), Is.EqualTo(0));

        DeleteTestProgress(stageId);
    }

    [Test]
    public void ProgressStore_空のステージ名を安全に扱う()
    {
        Assert.That(GameProgressStore.IsCleared(null), Is.False);
        Assert.That(GameProgressStore.GetBestStars(string.Empty), Is.EqualTo(0));
        Assert.That(GameProgressStore.TryGetBestWeight(" ", out _), Is.False);
    }

    private static void DeleteTestProgress(string stageId)
    {
        // テスト専用キーだけを削除し、実際のプレイ記録には触れません。
        PlayerPrefs.DeleteKey("MagneticPuzzle.Progress." + stageId + ".Stars");
        PlayerPrefs.DeleteKey("MagneticPuzzle.Progress." + stageId + ".BestWeight");
        PlayerPrefs.DeleteKey("MagneticPuzzle.Progress." + stageId + ".Cleared");
    }
}
#endif
