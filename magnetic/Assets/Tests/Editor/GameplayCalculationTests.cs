#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;

public class GameplayCalculationTests
{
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
        GameProgressStore.RecordClear(stageId, 0, 1, 12f, 4, 20f, 9);
        GameProgressStore.RecordClear(stageId, 0, 3, 7f, 2, 12f, 5);
        GameProgressStore.RecordClear(stageId, 0, 2, 9f, 3, 15f, 6);

        Assert.That(GameProgressStore.HasClear(stageId), Is.True);
        Assert.That(GameProgressStore.GetBestStars(stageId), Is.EqualTo(3));
        Assert.That(GameProgressStore.TryGetBestWeight(stageId, out float bestWeight), Is.True);
        Assert.That(bestWeight, Is.EqualTo(7f).Within(0.0001f));
        Assert.That(GameProgressStore.TryGetBestMagnetCount(stageId, out int bestMagnetCount), Is.True);
        Assert.That(bestMagnetCount, Is.EqualTo(2));
        Assert.That(GameProgressStore.TryGetBestTime(stageId, out float bestTime), Is.True);
        Assert.That(bestTime, Is.EqualTo(12f).Within(0.0001f));
        Assert.That(GameProgressStore.TryGetBestOperations(stageId, out int bestOperations), Is.True);
        Assert.That(bestOperations, Is.EqualTo(5));

        DeleteTestProgress(stageId);
    }

    [Test]
    public void ProgressStore_星0でもクリア済みとして保存する()
    {
        const string stageId = "__codex_zero_star_test__";
        DeleteTestProgress(stageId);

        GameProgressStore.RecordClear(stageId, 0, 0, 18f, 5, 30f, 12);

        Assert.That(GameProgressStore.HasClear(stageId), Is.True);
        Assert.That(GameProgressStore.GetBestStars(stageId), Is.Zero);
        DeleteTestProgress(stageId);
    }

    [Test]
    public void ProgressStore_空のステージIDは保存しない()
    {
        Assert.DoesNotThrow(() => GameProgressStore.RecordClear("  ", 0, 3, 1f, 1, 1f, 1));
        Assert.That(GameProgressStore.HasClear("  "), Is.False);
    }

    [Test]
    public void PlacementComponent_生成時にUnityAPI例外を出さない()
    {
        GameObject objectRoot = new GameObject("placement-construction-test");
        Assert.DoesNotThrow(() => objectRoot.AddComponent<instantiatemagumeto>());
        Object.DestroyImmediate(objectRoot);
    }

    [Test]
    public void PlacementCollision_タグのないステージ物も重なり対象にする()
    {
        GameObject movingMagnet = new GameObject("moving-magnet-test");
        GameObject stageObject = new GameObject("untagged-stage-object-test");
        BoxCollider stageCollider = stageObject.AddComponent<BoxCollider>();

        Assert.That(maguneto2.IsBlockingPlacementCollider(stageCollider, movingMagnet.transform), Is.True);

        Object.DestroyImmediate(stageObject);
        Object.DestroyImmediate(movingMagnet);
    }

    [Test]
    public void PlacementCollision_移動中の磁石自身は重なり対象から除外する()
    {
        GameObject movingMagnet = new GameObject("moving-magnet-test");
        GameObject magnetChild = new GameObject("magnet-child-test");
        magnetChild.transform.SetParent(movingMagnet.transform);
        BoxCollider ownCollider = magnetChild.AddComponent<BoxCollider>();

        Assert.That(maguneto2.IsBlockingPlacementCollider(ownCollider, movingMagnet.transform), Is.False);

        Object.DestroyImmediate(movingMagnet);
    }

    [TestCase("1-1", true)]
    [TestCase("1-6", true)]
    [TestCase("1-7", false)]
    [TestCase("1-8", false)]
    [TestCase("Title", false)]
    public void PlayableStage_テストステージを拡張対象から除外する(string sceneName, bool expected)
    {
        Assert.That(MagneticPuzzleSession.IsPlayableStage(sceneName), Is.EqualTo(expected));
    }

    private static void DeleteTestProgress(string stageId)
    {
        // テスト専用キーだけを削除し、実際のプレイ記録には触れません。
        PlayerPrefs.DeleteKey("MagneticPuzzle.Progress." + stageId + ".Stars");
        PlayerPrefs.DeleteKey("MagneticPuzzle.Progress." + stageId + ".BestWeight");
        PlayerPrefs.DeleteKey("MagneticPuzzle.Progress." + stageId + ".BestMagnetCount");
        PlayerPrefs.DeleteKey("MagneticPuzzle.Progress." + stageId + ".BestTime");
        PlayerPrefs.DeleteKey("MagneticPuzzle.Progress." + stageId + ".BestOperations");
        PlayerPrefs.DeleteKey("MagneticPuzzle.Progress." + stageId + ".Cleared");
    }
}
#endif
