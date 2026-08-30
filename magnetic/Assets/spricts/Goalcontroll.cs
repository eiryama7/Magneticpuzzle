using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Unityシーンとの互換性を守るため、既存のクラス名「Goalcontroll」は変更していません。
public class Goalcontroll : MonoBehaviour
{
    public List<GameObject> goalList = new List<GameObject>();
    [SerializeField] TextMeshProUGUI goalCountText;
    private int goalCount;
    private int MaxBalls;

    [SerializeField] private GameObject balls;

    private const float GoalHoldSeconds = 3f;
    private float countdown = GoalHoldSeconds;
    [SerializeField] TextMeshProUGUI countdownText;

    [SerializeField] private GameObject resultUI;
    [SerializeField] private GameObject camerafilm;
    [SerializeField] public Sprite hosiImage;
    [SerializeField] public Sprite hoshiImageiitro;
    [SerializeField] private GameObject[] hosiImages;

    [SerializeField] int stagenunber;
    [SerializeField] TextMeshProUGUI stagenunberText;
    [SerializeField] GameObject rankingUI;
    bool isgoal = false;

    public static bool HasClearedCurrentStage { get; private set; }

    private void Awake()
    {
        HasClearedCurrentStage = false;
    }

    void Start()
    {
        MaxBalls = balls != null ? balls.transform.childCount : 0;
        ResetGoalState();

        if (stagenunberText != null)
        {
            stagenunberText.text = SceneManager.GetActiveScene().name;
        }
    }

    void Update()
    {
        // 破棄済みオブジェクトがリストへ残ってもカウントしないよう整理します。
        goalList.RemoveAll(goalObject => goalObject == null);
        UpdateGoalCount();

        bool allBallsInGoal = MaxBalls > 0 && goalCount == MaxBalls;
        if (PlayerControler.Playing && allBallsInGoal)
        {
            countdown -= Time.deltaTime;
            if (countdownText != null)
            {
                countdownText.text = Mathf.Max(0f, countdown).ToString("F1");
            }

            if (countdown <= 0f && !isgoal)
            {
                CompleteStage();
            }
        }
        else if (!isgoal)
        {
            ResetCountdown();
        }

        if (!UIInputFocusGuard.IsTextInputFocused && Input.GetKeyDown(KeyCode.R))
        {
            restart();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        GameObject goalObject = GetGoalObject(other);
        if (goalObject != null && IsGoalTarget(goalObject) && !goalList.Contains(goalObject))
        {
            goalList.Add(goalObject);
            UpdateGoalCount();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        GameObject goalObject = GetGoalObject(other);
        if (goalObject != null && goalList.Remove(goalObject))
        {
            UpdateGoalCount();
        }
    }

    private static GameObject GetGoalObject(Collider other)
    {
        if (other == null)
        {
            return null;
        }

        return other.attachedRigidbody != null ? other.attachedRigidbody.gameObject : other.gameObject;
    }

    private static bool IsGoalTarget(GameObject target)
    {
        return target.CompareTag("Fe") || target.CompareTag("beachball") || target.CompareTag("Superball");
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
        isgoal = true;
        HasClearedCurrentStage = true;
        PlayerControler.MarkCleared();

        float weight = PlayerControler.weights;
        int stars = StageScoreCalculator.CalculateStars(weight, PlayerControler.MaxWeight);
        ApplyStarImages(stars);

        string stageId = SceneManager.GetActiveScene().name;
        GameProgressStore.RecordClear(stageId, stagenunber, stars, weight);
        Title.ClearCount = Mathf.Max(Title.ClearCount, stagenunber);

        if (resultUI != null)
        {
            resultUI.SetActive(true);
        }
        if (camerafilm != null)
        {
            camerafilm.SetActive(true);
        }
        if (countdownText != null)
        {
            countdownText.text = null;
        }

        Time.timeScale = 0f;
    }

    private void ApplyStarImages(int stars)
    {
        if (hosiImages == null)
        {
            return;
        }

        for (int index = 0; index < hosiImages.Length; index++)
        {
            if (hosiImages[index] == null || !hosiImages[index].TryGetComponent(out UnityEngine.UI.Image image))
            {
                continue;
            }

            image.sprite = index < stars ? hoshiImageiitro : hosiImage;
        }
    }

    private void ResetCountdown()
    {
        countdown = GoalHoldSeconds;
        if (countdownText != null)
        {
            countdownText.text = null;
        }
    }

    private void ResetGoalState()
    {
        Time.timeScale = 1f;
        goalList.Clear();
        goalCount = 0;
        isgoal = false;
        HasClearedCurrentStage = false;
        PlayerControler.ResetSimulationState();
        ResetCountdown();
        ApplyStarImages(0);
        UpdateGoalCount();

        if (resultUI != null)
        {
            resultUI.SetActive(false);
        }
        if (camerafilm != null)
        {
            camerafilm.SetActive(false);
        }
        if (rankingUI != null)
        {
            rankingUI.SetActive(false);
        }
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

    // 既存のRキー用リセット処理です。各ボール・磁石の既存リセット処理と共存します。
    public void restart()
    {
        ResetGoalState();
    }

    public void nextstage()
    {
        Time.timeScale = 1f;
        Scene activeScene = SceneManager.GetActiveScene();
        int nextBuildIndex = activeScene.buildIndex + 1;

        // Build Settingsの次のシーンを使い、最終ステージ番号「6」への直書きをなくします。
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
        if (rankingUI != null)
        {
            rankingUI.SetActive(true);
        }
        if (resultUI != null)
        {
            resultUI.SetActive(false);
        }
    }

    public void result()
    {
        if (rankingUI != null)
        {
            rankingUI.SetActive(false);
        }
        if (resultUI != null)
        {
            resultUI.SetActive(true);
        }
    }
}
