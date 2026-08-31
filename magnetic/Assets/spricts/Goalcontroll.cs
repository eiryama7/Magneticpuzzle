using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Unityシーンとの互換性を守るため、既存のクラス名「Goalcontroll」は変更していません。
public class Goalcontroll : MonoBehaviour
{
    public List<GameObject> goalList = new List<GameObject>();
    [SerializeField] private TextMeshProUGUI goalCountText;
    private int goalCount;
    private int MaxBalls;
    [SerializeField] private GameObject balls;

    private const float GoalHoldSeconds = 3f;
    private float countdown = GoalHoldSeconds;
    [SerializeField] private TextMeshProUGUI countdownText;

    [SerializeField] private GameObject resultUI;
    [SerializeField] private GameObject camerafilm;
    [SerializeField] public Sprite hosiImage;
    [SerializeField] public Sprite hoshiImageiitro;
    [SerializeField] private GameObject[] hosiImages;
    [SerializeField] private int stagenunber;
    [SerializeField] private TextMeshProUGUI stagenunberText;
    [SerializeField] private GameObject rankingUI;

    [Header("クリア演出音（任意）")]
    [SerializeField] private AudioClip starLightSound;
    [SerializeField] private AudioClip clearSound;
    [SerializeField] private AudioClip newRecordSound;
    private AudioSource audioSource;
    private AudioClip generatedStarSound;
    private AudioClip generatedClearSound;
    private AudioClip generatedRecordSound;
    private bool isgoal;
    private bool isfailed;
    private bool enhancedStage;
    private StageRuleRuntime stageRuleRuntime;
    private readonly Dictionary<GameObject, HashSet<Collider>> goalOccupancy =
        new Dictionary<GameObject, HashSet<Collider>>();

    public static Goalcontroll Instance { get; private set; }
    public static bool HasClearedCurrentStage { get; private set; }
    public bool HasRankingUI => rankingUI != null;

    private void Awake()
    {
        Instance = this;
        HasClearedCurrentStage = false;
        enhancedStage = MagneticPuzzleSession.IsPlayableStage(SceneManager.GetActiveScene().name);
        stageRuleRuntime = StageRuleProvider.Active != null ? StageRuleProvider.Active.Runtime : null;
    }

    private void Start()
    {
        MaxBalls = balls != null ? balls.transform.childCount : 0;
        if (enhancedStage)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;
            }
            PrepareFallbackSounds();
        }
        ResetGoalState();

        if (stagenunberText != null)
        {
            stagenunberText.text = SceneManager.GetActiveScene().name;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }

        if (generatedStarSound != null) Destroy(generatedStarSound);
        if (generatedClearSound != null) Destroy(generatedClearSound);
        if (generatedRecordSound != null) Destroy(generatedRecordSound);
    }

    private void Update()
    {
        // 破棄済みオブジェクトを除外し、複数Colliderでも1個のボールとして数えます。
        goalList.RemoveAll(goalObject => goalObject == null);
        UpdateGoalCount();

        bool allBallsInGoal = MaxBalls > 0 && goalCount == MaxBalls;
        if (stageRuleRuntime != null && stageRuleRuntime.IsRulesEnabled)
        {
            stageRuleRuntime.NotifyAllBallsInGoal(allBallsInGoal);
        }
        if (PlayerControler.Playing && PlayerControler.CurrentState == PlayerControler.GameState.Playing &&
            allBallsInGoal && !isgoal && !isfailed)
        {
            if (stageRuleRuntime != null && stageRuleRuntime.IsRulesEnabled &&
                stageRuleRuntime.Config.requireAllBallsSimultaneously)
            {
                stageRuleRuntime.TickGoalHold(Time.deltaTime);
                countdown = Mathf.Max(0f, stageRuleRuntime.Config.simultaneousGoalHoldSeconds -
                    stageRuleRuntime.SimultaneousGoalHoldElapsed);
            }
            else
            {
                countdown -= Time.deltaTime;
            }
            if (countdownText != null)
            {
                countdownText.text = Mathf.Max(0f, countdown).ToString("F1");
            }

            if (countdown <= 0f)
            {
                CompleteStage();
            }
        }
        else if (!isgoal && !isfailed)
        {
            ResetCountdown();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        GameObject goalObject = GetGoalObject(other);
        if (goalObject == null || !IsGoalTarget(goalObject) || other == null)
        {
            return;
        }

        if (!goalOccupancy.TryGetValue(goalObject, out HashSet<Collider> colliders))
        {
            colliders = new HashSet<Collider>();
            goalOccupancy.Add(goalObject, colliders);
        }
        if (colliders.Add(other) && !goalList.Contains(goalObject))
        {
            goalList.Add(goalObject);
            UpdateGoalCount();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        GameObject goalObject = GetGoalObject(other);
        if (goalObject == null || other == null ||
            !goalOccupancy.TryGetValue(goalObject, out HashSet<Collider> colliders))
        {
            return;
        }

        colliders.Remove(other);
        if (colliders.Count == 0)
        {
            goalOccupancy.Remove(goalObject);
            if (goalList.Remove(goalObject)) UpdateGoalCount();
        }
    }

    private static GameObject GetGoalObject(Collider other)
    {
        if (other == null) return null;
        return other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
    }

    private static bool IsGoalTarget(GameObject target)
    {
        return target.CompareTag("Fe") || target.CompareTag("beachball") || target.CompareTag("Superball");
    }

    public bool IsTargetInGoal(GameObject target)
    {
        return target != null && goalList.Contains(target);
    }

    private void UpdateGoalCount()
    {
        goalCount = goalList.Count;
        if (goalCountText != null)
        {
            goalCountText.text = goalCount + "/" + MaxBalls;
        }
    }

    private void CompleteStage()
    {
        if (isgoal || isfailed)
        {
            return;
        }

        if (stageRuleRuntime != null && stageRuleRuntime.IsRulesEnabled)
        {
            FindFirstObjectByType<instantiatemagumeto>()?.NotifyRuleMetrics();
            GoalValidationResult validation = stageRuleRuntime.ValidateGoal();
            if (!validation.canClear)
            {
                ResetCountdown();
                stageRuleRuntime.ResetGoalHold();
                if (validation.shouldFail)
                {
                    stageRuleRuntime.RequestFailure(validation.violationCode, validation.message);
                    if (!isfailed)
                    {
                        FailStage(validation.message);
                    }
                }
                else if (stageRuleRuntime.Config.showTemporaryConditionMessages)
                {
                    MagneticPuzzleRuntimeUI.Instance?.SetPreviewMessage(validation.message);
                }
                return;
            }
            stageRuleRuntime.MarkCompleted();
        }

        isgoal = true;
        HasClearedCurrentStage = true;
        MagneticPuzzleSession.Active?.MarkFinished();
        PlayerControler.MarkCleared();

        float weight = PlayerControler.weights;
        float maxWeight = PlayerControler.MaxWeight;
        int stars = StageScoreCalculator.CalculateStars(weight, maxWeight);

        // 1-7、1-8はテスト用なので、従来の即時リザルトだけを使います。
        if (!enhancedStage)
        {
            ApplyStarImages(stars);
            GameProgressStore.RecordClear(SceneManager.GetActiveScene().name, stagenunber, stars, weight);
            Title.ClearCount = Mathf.Max(Title.ClearCount, stagenunber);
            if (resultUI != null) resultUI.SetActive(true);
            if (camerafilm != null) camerafilm.SetActive(true);
            if (countdownText != null) countdownText.text = null;
            Time.timeScale = 0f;
            return;
        }

        ApplyStarImages(0);

        MagneticPuzzleSession session = MagneticPuzzleSession.Active;
        int magnetCount = FindFirstObjectByType<instantiatemagumeto>()?.UserMagnetCount ?? 0;
        float clearTime = session != null ? session.ElapsedTime : 0f;
        int operations = session != null ? session.OperationCount : 0;
        StageRecordUpdate recordUpdate = GameProgressStore.RecordClear(
            SceneManager.GetActiveScene().name, stagenunber, stars, weight, magnetCount, clearTime, operations);
        if (stageRuleRuntime != null && stageRuleRuntime.IsRulesEnabled)
        {
            StageRuleConfig config = stageRuleRuntime.Config;
            GameProgressStore.RecordChallengeCompletion(
                config.stageId, config.challengeId, config.configVersion, weight, clearTime, operations,
                magnetCount, config.saveChallengeCompletion, config.saveBestWeight, config.saveBestTime,
                config.saveBestOperations, config.saveBestMagnetCount);
        }
        Title.ClearCount = Mathf.Max(Title.ClearCount, stagenunber);

        // 強化リザルトを使うステージでは旧リザルトを背面に表示しません。
        if (resultUI != null) resultUI.SetActive(false);
        if (camerafilm != null) camerafilm.SetActive(true);
        if (countdownText != null) countdownText.text = null;
        PlayClip(clearSound);
        MagneticPuzzleRuntimeUI.Instance?.ShowResult(stars, weight, maxWeight, magnetCount, clearTime, operations, recordUpdate);
        Time.timeScale = 0f;
        StartCoroutine(PlayClearSequence(stars, recordUpdate));
    }

    private IEnumerator PlayClearSequence(int stars, StageRecordUpdate recordUpdate)
    {
        ApplyStarImages(0);
        MagneticPuzzleRuntimeUI.Instance?.SetDisplayedStars(0);
        if (stars > 0)
        {
            for (int index = 1; index <= stars; index++)
            {
                yield return new WaitForSecondsRealtime(0.35f);
                ApplyStarImages(index);
                MagneticPuzzleRuntimeUI.Instance?.SetDisplayedStars(index);
                PlayClip(starLightSound);
            }
        }
        else
        {
            yield return new WaitForSecondsRealtime(0.35f);
        }

        if (recordUpdate.starsNewRecord || recordUpdate.weightNewRecord ||
            recordUpdate.magnetCountNewRecord || recordUpdate.timeNewRecord || recordUpdate.operationsNewRecord)
        {
            PlayClip(newRecordSound);
        }
        MagneticPuzzleRuntimeUI.Instance?.SetResultButtonsInteractable(true);
    }

    private void ApplyStarImages(int stars)
    {
        if (hosiImages == null) return;
        int safeStars = Mathf.Clamp(stars, 0, 3);
        for (int index = 0; index < hosiImages.Length; index++)
        {
            if (hosiImages[index] != null && hosiImages[index].TryGetComponent(out UnityEngine.UI.Image image))
            {
                image.sprite = index < safeStars ? hoshiImageiitro : hosiImage;
            }
        }
    }

    private void PlayClip(AudioClip clip)
    {
        if (clip == null) return;
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (audioSource != null) audioSource.PlayOneShot(clip);
    }

    /// <summary>
    /// シーンに音素材が未設定でも演出が完全に無音にならないよう、短い通知音を用意します。
    /// InspectorでAudioClipを設定した場合は、その素材を優先して使います。
    /// </summary>
    private void PrepareFallbackSounds()
    {
        if (starLightSound == null)
        {
            generatedStarSound = CreateTone("StarLightFallback", 880f, 0.12f, 0.12f);
            starLightSound = generatedStarSound;
        }
        if (clearSound == null)
        {
            generatedClearSound = CreateTone("ClearFallback", 660f, 0.24f, 0.14f);
            clearSound = generatedClearSound;
        }
        if (newRecordSound == null)
        {
            generatedRecordSound = CreateTone("NewRecordFallback", 1040f, 0.18f, 0.12f);
            newRecordSound = generatedRecordSound;
        }
    }

    private static AudioClip CreateTone(string clipName, float frequency, float duration, float volume)
    {
        const int sampleRate = 44100;
        int sampleCount = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
        float[] samples = new float[sampleCount];
        int fadeSamples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * 0.02f));
        for (int index = 0; index < sampleCount; index++)
        {
            float fadeIn = Mathf.Clamp01(index / (float)fadeSamples);
            float fadeOut = Mathf.Clamp01((sampleCount - index - 1) / (float)fadeSamples);
            float envelope = Mathf.Min(fadeIn, fadeOut);
            samples[index] = Mathf.Sin(2f * Mathf.PI * frequency * index / sampleRate) * volume * envelope;
        }

        AudioClip clip = AudioClip.Create(clipName, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void ResetCountdown()
    {
        countdown = GoalHoldSeconds;
        if (countdownText != null) countdownText.text = null;
    }

    private void ResetGoalState()
    {
        StopAllCoroutines();
        Time.timeScale = 1f;
        goalList.Clear();
        goalOccupancy.Clear();
        goalCount = 0;
        isgoal = false;
        isfailed = false;
        HasClearedCurrentStage = false;
        PlayerControler.ResetSimulationState();
        ResetCountdown();
        ApplyStarImages(0);
        UpdateGoalCount();

        if (resultUI != null) resultUI.SetActive(false);
        if (camerafilm != null) camerafilm.SetActive(false);
        if (rankingUI != null) rankingUI.SetActive(false);
        MagneticPuzzleRuntimeUI.Instance?.HideResult();
    }

    /// <summary>セッション管理から呼ばれる失敗画面です。クリア記録は保存しません。</summary>
    public void FailStage(string reason)
    {
        if (isgoal || isfailed) return;
        isfailed = true;
        HasClearedCurrentStage = false;
        PlayerControler.MarkFailed();
        if (resultUI != null) resultUI.SetActive(false);
        if (camerafilm != null) camerafilm.SetActive(false);
        MagneticPuzzleRuntimeUI.Instance?.ShowFailure(reason);
        Time.timeScale = 0f;
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void Gotitle()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("Title");
    }

    // 既存のRキー用リセット処理とボタン参照を統合します。
    public void restart()
    {
        if (PlayerControler.Instance != null && !PlayerControler.Instance.TryRestartAttempt())
        {
            return;
        }
        if (PlayerControler.Instance == null && stageRuleRuntime != null && !stageRuleRuntime.CanReset().allowed)
        {
            MagneticPuzzleRuntimeUI.Instance?.SetPreviewMessage("このステージではリセットできません");
            return;
        }
        if (PlayerControler.Instance == null && StageResetManager.Active != null &&
            !StageResetManager.Active.Reset(ResetMode.SimulationStart))
        {
            return;
        }
        ResetGoalState();
    }

    /// <summary>開始直前へ戻したあと、プレイヤーが配置した磁石だけを全削除して組み直します。</summary>
    public void restartWithoutUserMagnets()
    {
        if (PlayerControler.Instance != null && !PlayerControler.Instance.TryRestartStage())
        {
            return;
        }
        if (PlayerControler.Instance == null && stageRuleRuntime != null && !stageRuleRuntime.CanReset().allowed)
        {
            MagneticPuzzleRuntimeUI.Instance?.SetPreviewMessage("このステージではリセットできません");
            return;
        }
        if (PlayerControler.Instance == null && StageResetManager.Active != null &&
            !StageResetManager.Active.Reset(ResetMode.StageStart))
        {
            return;
        }
        ResetGoalState();
    }

    public void nextstage()
    {
        Time.timeScale = 1f;
        Scene activeScene = SceneManager.GetActiveScene();
        int nextBuildIndex = activeScene.buildIndex + 1;
        // Build Settingsの範囲外を参照せず、最終ステージ後はタイトルへ戻します。
        if (activeScene.buildIndex >= 0 && nextBuildIndex < SceneManager.sceneCountInBuildSettings)
        {
            SceneManager.LoadScene(nextBuildIndex);
        }
        else
        {
            Gotitle();
        }
    }

    public void ranking()
    {
        if (rankingUI != null) rankingUI.SetActive(true);
        if (resultUI != null) resultUI.SetActive(false);

        RankingSystem rankingSystem = rankingUI != null ? rankingUI.GetComponent<RankingSystem>() : null;
        if (enhancedStage && MagneticPuzzleRuntimeUI.Instance != null &&
            MagneticPuzzleRuntimeUI.Instance.ShowRanking(rankingSystem))
        {
            return;
        }

        MagneticPuzzleRuntimeUI.Instance?.HideResult();

        // 旧ランキングボタンに設定されていた読込処理も、新しい入口から実行します。
        if (rankingSystem != null)
        {
            rankingSystem.LoadMaxScore();
        }
    }

    public void result()
    {
        if (rankingUI != null) rankingUI.SetActive(false);
        if (enhancedStage && MagneticPuzzleRuntimeUI.Instance != null)
        {
            if (resultUI != null) resultUI.SetActive(false);
            MagneticPuzzleRuntimeUI.Instance.ShowCachedResult();
            return;
        }

        if (resultUI != null) resultUI.SetActive(true);
    }
}
