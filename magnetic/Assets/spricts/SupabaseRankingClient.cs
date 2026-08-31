using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

public sealed class SupabaseRankingClient
{
    public const int MaxDisplayNameLength = 16;

    private const string AccessTokenKey = "supabase.ranking.access_token";
    private const string RefreshTokenKey = "supabase.ranking.refresh_token";
    private const string ExpiresAtKey = "supabase.ranking.expires_at";
    private const long RefreshMarginSeconds = 60;

    private readonly SupabaseConfig config;
    private bool sessionLoaded;
    private bool authenticationInProgress;
    private bool lastAuthenticationSucceeded;
    private string lastAuthenticationError;
    private string accessToken;
    private string refreshToken;
    private long expiresAtUnixSeconds;

    public SupabaseRankingClient(SupabaseConfig config)
    {
        this.config = config;
    }

    [Serializable]
    public sealed class LeaderboardEntry
    {
        public string display_name;
        public int best_score;
        public string updated_at;
    }

    public sealed class Result<T>
    {
        public bool Success { get; private set; }
        public T Value { get; private set; }
        public string ErrorMessage { get; private set; }
        public long ResponseCode { get; private set; }

        public static Result<T> Ok(T value, long responseCode = 200)
        {
            return new Result<T> { Success = true, Value = value, ResponseCode = responseCode };
        }

        public static Result<T> Fail(string message, long responseCode = 0)
        {
            return new Result<T> { Success = false, ErrorMessage = message, ResponseCode = responseCode };
        }
    }

    [Serializable]
    private sealed class AuthResponse
    {
        public string access_token;
        public string refresh_token;
        public int expires_in;
    }

    [Serializable]
    private sealed class RefreshRequest
    {
        public string refresh_token;
    }

    [Serializable]
    private sealed class SubmitScoreRequest
    {
        public string p_stage_id;
        public string p_display_name;
        public int p_score;
    }

    [Serializable]
    private sealed class LeaderboardWrapper
    {
        public LeaderboardEntry[] items;
    }

    [Serializable]
    private sealed class ErrorResponse
    {
        public string message;
        public string msg;
        public string error;
        public string error_description;
        public string hint;
    }

    private sealed class HttpResponse
    {
        public bool Success;
        public long ResponseCode;
        public string Body;
        public string TransportError;
    }

    public IEnumerator SubmitBestScore(
        string stageId,
        string displayName,
        int score,
        Action<Result<int>> completed)
    {
        Result<bool> authResult = null;
        yield return EnsureAuthenticated(result => authResult = result);
        if (authResult == null || !authResult.Success)
        {
            completed?.Invoke(Result<int>.Fail(authResult?.ErrorMessage ?? "認証処理に失敗しました。"));
            yield break;
        }

        SubmitScoreRequest payload = new SubmitScoreRequest
        {
            p_stage_id = stageId,
            p_display_name = displayName,
            p_score = score
        };

        string url = config.ProjectUrl + "/rest/v1/rpc/submit_best_score";
        HttpResponse response = null;
        yield return SendAuthorizedJson(url, "POST", JsonUtility.ToJson(payload), value => response = value);

        if (response != null && response.ResponseCode == 401)
        {
            ExpireAccessToken();
            yield return EnsureAuthenticated(result => authResult = result);
            if (authResult != null && authResult.Success)
            {
                yield return SendAuthorizedJson(url, "POST", JsonUtility.ToJson(payload), value => response = value);
            }
        }

        if (response == null || !response.Success)
        {
            completed?.Invoke(Result<int>.Fail(ToUserMessage(response, "スコアの送信に失敗しました。"), response?.ResponseCode ?? 0));
            yield break;
        }

        if (!int.TryParse(response.Body, NumberStyles.Integer, CultureInfo.InvariantCulture, out int bestScore))
        {
            bestScore = score;
        }

        completed?.Invoke(Result<int>.Ok(bestScore, response.ResponseCode));
    }

    public IEnumerator FetchLeaderboard(string stageId, Action<Result<List<LeaderboardEntry>>> completed)
    {
        Result<bool> authResult = null;
        yield return EnsureAuthenticated(result => authResult = result);
        if (authResult == null || !authResult.Success)
        {
            completed?.Invoke(Result<List<LeaderboardEntry>>.Fail(authResult?.ErrorMessage ?? "認証処理に失敗しました。"));
            yield break;
        }

        string query = "?select=display_name,best_score,updated_at"
                       + "&stage_id=eq." + UnityWebRequest.EscapeURL(stageId)
                       + "&order=best_score.asc,updated_at.asc"
                       + "&limit=" + config.RankingLimit.ToString(CultureInfo.InvariantCulture);
        string url = config.ProjectUrl + "/rest/v1/leaderboard_scores" + query;

        HttpResponse response = null;
        yield return SendAuthorizedJson(url, "GET", null, value => response = value);

        if (response != null && response.ResponseCode == 401)
        {
            ExpireAccessToken();
            yield return EnsureAuthenticated(result => authResult = result);
            if (authResult != null && authResult.Success)
            {
                yield return SendAuthorizedJson(url, "GET", null, value => response = value);
            }
        }

        if (response == null || !response.Success)
        {
            completed?.Invoke(Result<List<LeaderboardEntry>>.Fail(
                ToUserMessage(response, "ランキングの取得に失敗しました。"),
                response?.ResponseCode ?? 0));
            yield break;
        }

        try
        {
            string wrappedJson = "{\"items\":" + response.Body + "}";
            LeaderboardWrapper wrapper = JsonUtility.FromJson<LeaderboardWrapper>(wrappedJson);
            List<LeaderboardEntry> entries = wrapper?.items == null
                ? new List<LeaderboardEntry>()
                : new List<LeaderboardEntry>(wrapper.items);
            completed?.Invoke(Result<List<LeaderboardEntry>>.Ok(entries, response.ResponseCode));
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);
            completed?.Invoke(Result<List<LeaderboardEntry>>.Fail("ランキングデータの解析に失敗しました。", response.ResponseCode));
        }
    }

    public static bool TryValidateDisplayName(string input, out string normalizedName, out string errorMessage)
    {
        normalizedName = (input ?? string.Empty).Trim();
        if (normalizedName.Length == 0)
        {
            errorMessage = "名前を入力してください。";
            return false;
        }

        if (normalizedName.Length > MaxDisplayNameLength)
        {
            errorMessage = "名前は16文字以内で入力してください。";
            return false;
        }

        foreach (char character in normalizedName)
        {
            if (character == '<' || character == '>' || char.IsControl(character))
            {
                errorMessage = "名前に使用できない文字が含まれています。";
                return false;
            }
        }

        errorMessage = null;
        return true;
    }

    public static bool IsValidStageId(string stageId)
    {
        switch (stageId)
        {
            case "1-1":
            case "1-2":
            case "1-3":
            case "1-4":
            case "1-5":
            case "1-6":
            case "1-7":
            case "2-1":
                
                return true;
            default:
                return false;
        }
    }

    private IEnumerator EnsureAuthenticated(Action<Result<bool>> completed)
    {
        if (config == null)
        {
            completed?.Invoke(Result<bool>.Fail("SupabaseConfig が見つかりません。"));
            yield break;
        }

        if (!config.IsConfigured(out string configError))
        {
            completed?.Invoke(Result<bool>.Fail(configError));
            yield break;
        }

        LoadSessionOnce();
        if (HasUsableAccessToken())
        {
            completed?.Invoke(Result<bool>.Ok(true));
            yield break;
        }

        if (authenticationInProgress)
        {
            while (authenticationInProgress)
            {
                yield return null;
            }

            completed?.Invoke(lastAuthenticationSucceeded
                ? Result<bool>.Ok(true)
                : Result<bool>.Fail(lastAuthenticationError ?? "認証処理に失敗しました。"));
            yield break;
        }

        authenticationInProgress = true;
        lastAuthenticationSucceeded = false;
        lastAuthenticationError = null;

        Result<AuthResponse> authResponse = null;
        if (!string.IsNullOrEmpty(refreshToken))
        {
            yield return RefreshSession(result => authResponse = result);
            if (authResponse != null && !authResponse.Success
                && authResponse.ResponseCode != 400
                && authResponse.ResponseCode != 401
                && authResponse.ResponseCode != 403)
            {
                FinishAuthentication(false, authResponse.ErrorMessage);
                completed?.Invoke(Result<bool>.Fail(lastAuthenticationError));
                yield break;
            }

            if (authResponse == null || !authResponse.Success)
            {
                ClearSession();
            }
        }

        if (authResponse == null || !authResponse.Success)
        {
            yield return SignInAnonymously(result => authResponse = result);
        }

        if (authResponse != null && authResponse.Success && SaveSession(authResponse.Value))
        {
            FinishAuthentication(true, null);
            completed?.Invoke(Result<bool>.Ok(true, authResponse.ResponseCode));
            yield break;
        }

        string error = authResponse?.ErrorMessage ?? "匿名認証に失敗しました。";
        FinishAuthentication(false, error);
        completed?.Invoke(Result<bool>.Fail(error, authResponse?.ResponseCode ?? 0));
    }

    private IEnumerator SignInAnonymously(Action<Result<AuthResponse>> completed)
    {
        string url = config.ProjectUrl + "/auth/v1/signup";
        HttpResponse response = null;
        yield return SendJson(url, "POST", "{}", null, value => response = value);
        completed?.Invoke(ParseAuthResponse(response, "匿名認証に失敗しました。"));
    }

    private IEnumerator RefreshSession(Action<Result<AuthResponse>> completed)
    {
        string url = config.ProjectUrl + "/auth/v1/token?grant_type=refresh_token";
        RefreshRequest payload = new RefreshRequest { refresh_token = refreshToken };
        HttpResponse response = null;
        yield return SendJson(url, "POST", JsonUtility.ToJson(payload), null, value => response = value);
        completed?.Invoke(ParseAuthResponse(response, "認証セッションの更新に失敗しました。"));
    }

    private Result<AuthResponse> ParseAuthResponse(HttpResponse response, string fallbackMessage)
    {
        if (response == null || !response.Success)
        {
            return Result<AuthResponse>.Fail(ToUserMessage(response, fallbackMessage), response?.ResponseCode ?? 0);
        }

        AuthResponse authResponse = JsonUtility.FromJson<AuthResponse>(response.Body);
        if (authResponse == null
            || string.IsNullOrEmpty(authResponse.access_token)
            || string.IsNullOrEmpty(authResponse.refresh_token))
        {
            return Result<AuthResponse>.Fail("認証サーバーから不正な応答を受け取りました。", response.ResponseCode);
        }

        return Result<AuthResponse>.Ok(authResponse, response.ResponseCode);
    }

    private IEnumerator SendAuthorizedJson(string url, string method, string json, Action<HttpResponse> completed)
    {
        yield return SendJson(url, method, json, accessToken, completed);
    }

    private IEnumerator SendJson(
        string url,
        string method,
        string json,
        string bearerToken,
        Action<HttpResponse> completed)
    {
        using (UnityWebRequest request = new UnityWebRequest(url, method))
        {
            request.downloadHandler = new DownloadHandlerBuffer();
            request.timeout = config.RequestTimeoutSeconds;
            request.SetRequestHeader("apikey", config.PublishableKey);
            request.SetRequestHeader("Accept", "application/json");

            if (!string.IsNullOrEmpty(bearerToken))
            {
                request.SetRequestHeader("Authorization", "Bearer " + bearerToken);
            }

            if (json != null)
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                request.SetRequestHeader("Content-Type", "application/json");
            }

            yield return request.SendWebRequest();

            completed?.Invoke(new HttpResponse
            {
                Success = request.result == UnityWebRequest.Result.Success,
                ResponseCode = request.responseCode,
                Body = request.downloadHandler?.text ?? string.Empty,
                TransportError = request.error
            });
        }
    }

    private void LoadSessionOnce()
    {
        if (sessionLoaded)
        {
            return;
        }

        sessionLoaded = true;
        accessToken = PlayerPrefs.GetString(AccessTokenKey, string.Empty);
        refreshToken = PlayerPrefs.GetString(RefreshTokenKey, string.Empty);
        string expiresAtText = PlayerPrefs.GetString(ExpiresAtKey, "0");
        long.TryParse(expiresAtText, NumberStyles.Integer, CultureInfo.InvariantCulture, out expiresAtUnixSeconds);
    }

    private bool SaveSession(AuthResponse response)
    {
        if (response == null || string.IsNullOrEmpty(response.access_token) || string.IsNullOrEmpty(response.refresh_token))
        {
            return false;
        }

        accessToken = response.access_token;
        refreshToken = response.refresh_token;
        expiresAtUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + Math.Max(response.expires_in, 300);

        PlayerPrefs.SetString(AccessTokenKey, accessToken);
        PlayerPrefs.SetString(RefreshTokenKey, refreshToken);
        PlayerPrefs.SetString(ExpiresAtKey, expiresAtUnixSeconds.ToString(CultureInfo.InvariantCulture));
        PlayerPrefs.Save();
        return true;
    }

    private void ClearSession()
    {
        accessToken = string.Empty;
        refreshToken = string.Empty;
        expiresAtUnixSeconds = 0;
        PlayerPrefs.DeleteKey(AccessTokenKey);
        PlayerPrefs.DeleteKey(RefreshTokenKey);
        PlayerPrefs.DeleteKey(ExpiresAtKey);
        PlayerPrefs.Save();
    }

    private void ExpireAccessToken()
    {
        accessToken = string.Empty;
        expiresAtUnixSeconds = 0;
        PlayerPrefs.DeleteKey(AccessTokenKey);
        PlayerPrefs.SetString(ExpiresAtKey, "0");
        PlayerPrefs.Save();
    }

    private bool HasUsableAccessToken()
    {
        return !string.IsNullOrEmpty(accessToken)
               && DateTimeOffset.UtcNow.ToUnixTimeSeconds() < expiresAtUnixSeconds - RefreshMarginSeconds;
    }

    private void FinishAuthentication(bool succeeded, string error)
    {
        lastAuthenticationSucceeded = succeeded;
        lastAuthenticationError = error;
        authenticationInProgress = false;
    }

    private static string ToUserMessage(HttpResponse response, string fallbackMessage)
    {
        if (response == null)
        {
            return fallbackMessage;
        }

        if (response.ResponseCode == 429)
        {
            return "送信回数が多すぎます。しばらく待ってから再試行してください。";
        }

        if (!string.IsNullOrEmpty(response.Body)
            && response.Body.IndexOf("Please wait 5 seconds", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return "連続して送信できません。5秒待ってから再試行してください。";
        }

        if (response.ResponseCode == 401 || response.ResponseCode == 403)
        {
            return "認証に失敗しました。もう一度お試しください。";
        }

        if (response.ResponseCode == 0)
        {
            return "サーバーに接続できません。通信環境を確認してください。";
        }

        if (!string.IsNullOrEmpty(response.Body))
        {
            try
            {
                ErrorResponse error = JsonUtility.FromJson<ErrorResponse>(response.Body);
                string detail = FirstNonEmpty(error?.message, error?.msg, error?.error_description, error?.error, error?.hint);
                if (!string.IsNullOrEmpty(detail))
                {
                    return fallbackMessage + " " + detail;
                }
            }
            catch (Exception)
            {
                // 下の日本語フォールバックを返す。
            }
        }

        return fallbackMessage + " (HTTP " + response.ResponseCode.ToString(CultureInfo.InvariantCulture) + ")";
    }

    private static string FirstNonEmpty(params string[] values)
    {
        foreach (string value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return null;
    }
}
