using UnityEngine;

/// <summary>
/// 磁石の重量計算を一か所にまとめる補助クラスです。
/// プレビュー・配置判定・実重量・削除時に同じ計算式を使います。
/// </summary>
public static class MagnetWeightCalculator
{
    public const float BasePower = 47.75f;
    private const float Density = 5f;

    public static float Calculate(Vector3 scale, float power)
    {
        float volume = Mathf.Abs(scale.x * scale.y * scale.z);
        float powerRate = Mathf.Max(0f, power) / BasePower;
        return volume * Density * powerRate;
    }
}
