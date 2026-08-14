using UnityEngine;

[CreateAssetMenu(fileName = "SupabaseConfig", menuName = "Magnetic Puzzle/Supabase Config")]
public sealed class SupabaseConfig : ScriptableObject
{
    [Header("Supabase Project Settings")]
    [Tooltip("Example: https://your-project-ref.supabase.co")]
    [SerializeField] private string projectUrl = "";

    [Tooltip("Use only the publishable key. Never put a secret/service_role key in Unity.")]
    [SerializeField] private string publishableKey = "";

    [Header("Request Settings")]
    [SerializeField, Min(5)] private int requestTimeoutSeconds = 15;
    [SerializeField, Range(1, 100)] private int rankingLimit = 10;

    public string ProjectUrl => (projectUrl ?? string.Empty).Trim().TrimEnd('/');
    public string PublishableKey => (publishableKey ?? string.Empty).Trim();
    public int RequestTimeoutSeconds => Mathf.Max(5, requestTimeoutSeconds);
    public int RankingLimit => Mathf.Clamp(rankingLimit, 1, 100);

    public bool IsConfigured(out string errorMessage)
    {
        if (!UriLooksValid(ProjectUrl))
        {
            errorMessage = "SupabaseConfig に正しい Project URL を設定してください。";
            return false;
        }

        if (string.IsNullOrWhiteSpace(PublishableKey))
        {
            errorMessage = "SupabaseConfig に publishable key を設定してください。";
            return false;
        }

        if (PublishableKey.StartsWith("sb_secret_", System.StringComparison.OrdinalIgnoreCase))
        {
            errorMessage = "secret key はUnityに保存できません。publishable keyを設定してください。";
            return false;
        }

        errorMessage = null;
        return true;
    }

    private static bool UriLooksValid(string value)
    {
        return System.Uri.TryCreate(value, System.UriKind.Absolute, out System.Uri uri)
               && uri.Scheme == System.Uri.UriSchemeHttps
               && !string.IsNullOrEmpty(uri.Host);
    }
}
