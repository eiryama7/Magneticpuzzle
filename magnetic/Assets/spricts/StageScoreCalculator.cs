using UnityEngine;

/// <summary>
/// ステージの星評価を計算します。
/// 最大重量以上でも1.5倍まではクリア可能ですが、評価は星0です。
/// </summary>
public static class StageScoreCalculator
{
    public static int CalculateStars(float weight, float maxWeight)
    {
        float safeMaxWeight = Mathf.Max(0.01f, maxWeight);

        if (weight < safeMaxWeight * 0.5f)
        {
            return 3;
        }

        if (weight < safeMaxWeight * 0.75f)
        {
            return 2;
        }

        if (weight < safeMaxWeight)
        {
            return 1;
        }

        return 0;
    }
}
