using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Unityシーンとの互換性を守るため、既存のクラス名「PlayerControler」は変更していません。
public class PlayerControler : MonoBehaviour
{
    public enum GameState
    {
        Building,
        Playing,
        Paused,
        Cleared,
        Failed
    }

    private GameObject MoveingObject;
    private float speed = 0.05f;
    [SerializeField] private float sensitiveMove = 200f;
    [SerializeField] private float sensitiveZoom = 2f;
    private Camera cam;
    private GameState stateBeforePause = GameState.Building;
    private Vector3 selectedPosition;
    private Quaternion selectedRotation;

    [Header("磁石移動中の配置可否表示")]
    [SerializeField] private Color movablePositionColor = new Color(0.15f, 1f, 0.25f, 1f);
    [SerializeField] private Color invalidMovePositionColor = new Color(1f, 0.1f, 0.1f, 1f);

    // 既存スクリプトが参照しているstatic値は残し、新しい状態管理と同期します。
    public static bool Playing = false;
    public static GameState CurrentState { get; private set; } = GameState.Building;
    public static float weights;
    public static float MaxWeight { get; private set; } = 15f;
    public static bool electromagnetic = false;
    public static PlayerControler Instance { get; private set; }

    [Header("ステージ重量設定")]
    [Tooltip("このステージの制限重量です。重量表示・星評価・磁石生成上限に使用されます。")]
    [SerializeField, Min(0.01f)] private float stageMaxWeight = 15f;
    public TextMeshProUGUI weightText;
    [SerializeField] private GameObject pauseMenu;

    private void Awake()
    {
        Instance = this;
        weights = 0f;
        MaxWeight = Mathf.Max(0.01f, stageMaxWeight);
        SetGameState(GameState.Building);

        // 1-1〜1-6だけへ新しい計測・失敗判定・UIを追加します。
        if (MagneticPuzzleSession.IsPlayableStage(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name))
        {
            if (GetComponent<MagneticPuzzleSession>() == null)
            {
                gameObject.AddComponent<MagneticPuzzleSession>();
            }
            if (GetComponent<MagneticPuzzleRuntimeUI>() == null)
            {
                gameObject.AddComponent<MagneticPuzzleRuntimeUI>();
            }
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        stageMaxWeight = Mathf.Max(0.01f, stageMaxWeight);
    }
#endif

    private void Start()
    {
        MoveingObject = null;
        cam = GetComponent<Camera>();
        Time.timeScale = 1f;
        electromagnetic = false;
        SetGameState(GameState.Building);

        if (pauseMenu != null)
        {
            pauseMenu.SetActive(false);
        }

        MagneticPuzzleSession.Active?.BeginStage();
        UpdateWeightText();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        if (UIInputFocusGuard.IsTextInputFocused)
        {
            return;
        }

        // 失敗・クリアのモーダル表示中でも、案内どおりRキーでやり直せるよう先に処理します。
        if (Input.GetKeyDown(KeyCode.R))
        {
            if (Goalcontroll.Instance != null) Goalcontroll.Instance.restart();
            else RestartAttempt();
            return;
        }

        if (MagneticPuzzleRuntimeUI.IsModalOpen)
        {
            return;
        }

        if (CurrentState == GameState.Cleared || CurrentState == GameState.Failed)
        {
            return;
        }

        HandleMouseSelection();
        HandleCommandKeys();
        UpdateWeightText();
        MoveCameraWithKeyboard();
        MoveCameraWithMouse();
    }

    private void FixedUpdate()
    {
        if (UIInputFocusGuard.IsTextInputFocused ||
            MagneticPuzzleRuntimeUI.IsModalOpen || Playing || MoveingObject == null)
        {
            return;
        }

        if (Input.GetKey(KeyCode.W))
        {
            MoveingObject.transform.position += new Vector3(0f, speed, 0f);
        }
        if (Input.GetKey(KeyCode.S))
        {
            MoveingObject.transform.position += new Vector3(0f, -speed, 0f);
        }
        if (Input.GetKey(KeyCode.A))
        {
            MoveingObject.transform.position += new Vector3(-speed, 0f, 0f);
        }
        if (Input.GetKey(KeyCode.D))
        {
            MoveingObject.transform.position += new Vector3(speed, 0f, 0f);
        }
        if (Input.GetKey(KeyCode.Q))
        {
            MoveingObject.transform.rotation *= Quaternion.Euler(0f, 0f, speed * 15f);
        }
        if (Input.GetKey(KeyCode.E))
        {
            MoveingObject.transform.rotation *= Quaternion.Euler(0f, 0f, -speed * 15f);
        }

        UpdateSelectedMagnetFeedback();
        // 移動は選択解除時に1操作として記録します。押下中のFixedUpdate回数では数えません。
    }

    private void HandleMouseSelection()
    {
        if (!Input.GetMouseButtonDown(0) || Playing || UIInteractionGuard.IsPointerOverInteractiveUI())
        {
            return;
        }

        Camera activeCamera = Camera.main != null ? Camera.main : cam;
        if (activeCamera == null ||
            !Physics.Raycast(activeCamera.ScreenPointToRay(Input.mousePosition), out RaycastHit hit))
        {
            return;
        }

        GameObject hitRoot = hit.collider.transform.root.gameObject;
        if (hitRoot.CompareTag("Maguneto"))
        {
            maguneto2 hitMagnet = hitRoot.GetComponent<maguneto2>();
            // ステージに最初からある磁石はUndo・削除対象にしません。
            if (hitMagnet != null && hitMagnet.CanDestroy)
            {
                SelectMagnet(hitRoot);
            }
        }
        else
        {
            TryDeselectMagnet(false);
        }
    }

    private void HandleCommandKeys()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            CancelSelectedMagnetMove();
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            StartSimulation();
        }

        if (Input.GetKeyDown(KeyCode.Backspace))
        {
            DeleteSelectedMagnet();
        }

        if (Input.GetKeyDown(KeyCode.P))
        {
            if (CurrentState == GameState.Paused) Buttonresume();
            else Buttonpause();
        }

        if (Input.GetKeyDown(KeyCode.E) && Playing)
        {
            poweronoff();
        }
    }

    private void SelectMagnet(GameObject selectedObject)
    {
        if (selectedObject == null || selectedObject == MoveingObject)
        {
            return;
        }

        if (!TryDeselectMagnet(false))
        {
            return;
        }

        maguneto2 magnet = selectedObject.GetComponent<maguneto2>();
        BoxCollider selectedCollider = selectedObject.GetComponent<BoxCollider>();
        if (magnet == null || selectedCollider == null)
        {
            return;
        }

        Outline1 outline = selectedObject.GetComponent<Outline1>();
        if (outline == null)
        {
            outline = selectedObject.AddComponent<Outline1>();
            outline.OutlineWidth = 10;
            outline.OutlineColor = movablePositionColor;
        }
        outline.enabled = true;
        selectedCollider.isTrigger = true;
        selectedPosition = selectedObject.transform.position;
        selectedRotation = selectedObject.transform.rotation;
        MoveingObject = selectedObject;
        UpdateSelectedMagnetFeedback();
    }

    private bool TryDeselectMagnet(bool force)
    {
        if (MoveingObject == null)
        {
            MoveingObject = null;
            return true;
        }

        if (!force && !CanPlaceSelectedMagnet(out _))
        {
            return false;
        }

        bool moved = MoveingObject.transform.position != selectedPosition ||
            MoveingObject.transform.rotation != selectedRotation;
        if (moved && !force)
        {
            MagneticPuzzleSession session = MagneticPuzzleSession.Active;
            RuleCheckResult operationCheck = session != null
                ? session.CanPerformOperation(OperationType.MoveMagnet) : RuleCheckResult.Allowed();
            if (!operationCheck.allowed)
            {
                MagneticPuzzleRuntimeUI.Instance?.SetPreviewMessage(operationCheck.message);
                if (operationCheck.shouldFail)
                {
                    session?.TryRegisterOperation(OperationType.MoveMagnet);
                }
                return false;
            }
        }

        Outline1 outline = MoveingObject.GetComponent<Outline1>();
        if (outline != null) outline.enabled = false;
        BoxCollider selectedCollider = MoveingObject.GetComponent<BoxCollider>();
        if (selectedCollider != null) selectedCollider.isTrigger = false;
        MoveingObject = null;
        MagneticPuzzleRuntimeUI.Instance?.SetPreviewMessage(string.Empty);
        if (moved && !force)
        {
            MagneticPuzzleSession.Active?.RegisterOperation(OperationType.MoveMagnet);
        }
        return true;
    }

    private void CancelSelectedMagnetMove()
    {
        if (MoveingObject == null)
        {
            return;
        }

        MoveingObject.transform.SetPositionAndRotation(selectedPosition, selectedRotation);
        Physics.SyncTransforms();
        TryDeselectMagnet(true);
    }

    private void UpdateSelectedMagnetFeedback()
    {
        if (MoveingObject == null)
        {
            return;
        }

        bool canPlace = CanPlaceSelectedMagnet(out string reason);
        Outline1 outline = MoveingObject.GetComponent<Outline1>();
        if (outline != null)
        {
            outline.OutlineColor = canPlace ? movablePositionColor : invalidMovePositionColor;
        }
        MagneticPuzzleRuntimeUI.Instance?.SetPreviewMessage(canPlace ? "移動先に設置できます" : reason);
    }

    private bool CanPlaceSelectedMagnet(out string reason)
    {
        reason = "ここには設置できません";
        if (MoveingObject == null)
        {
            return false;
        }

        Physics.SyncTransforms();
        maguneto2 magnet = MoveingObject.GetComponent<maguneto2>();
        if (magnet != null && magnet.RefreshOverlapState())
        {
            reason = "ステージ上の物体と重なっています";
            return false;
        }

        Camera activeCamera = Camera.main != null ? Camera.main : cam;
        if (activeCamera == null)
        {
            return false;
        }

        Vector3 screenPosition = activeCamera.WorldToScreenPoint(MoveingObject.transform.position);
        if (screenPosition.z <= 0f)
        {
            return false;
        }

        RaycastHit[] hits = Physics.RaycastAll(activeCamera.ScreenPointToRay(screenPosition), 1000f);
        System.Array.Sort(hits, (left, right) => left.distance.CompareTo(right.distance));
        for (int index = 0; index < hits.Length; index++)
        {
            Collider hitCollider = hits[index].collider;
            if (hitCollider == null || hitCollider.transform.IsChildOf(MoveingObject.transform))
            {
                continue;
            }

            GameObject root = hitCollider.transform.root.gameObject;
            if (root.CompareTag("Notouch") || hitCollider.CompareTag("Notouch"))
            {
                reason = "禁止領域には設置できません";
                return false;
            }

            return true;
        }

        reason = "設置できる面がありません";
        return false;
    }

    private void DeleteSelectedMagnet()
    {
        if (MoveingObject == null || CurrentState != GameState.Building)
        {
            return;
        }

        maguneto2 magnet = MoveingObject.GetComponent<maguneto2>();
        if (magnet == null || !magnet.CanDestroy)
        {
            return;
        }

        MagneticPuzzleSession session = MagneticPuzzleSession.Active;
        RuleCheckResult operationCheck = session != null
            ? session.CanPerformOperation(OperationType.DeleteMagnet) : RuleCheckResult.Allowed();
        if (!operationCheck.allowed)
        {
            MagneticPuzzleRuntimeUI.Instance?.SetPreviewMessage(operationCheck.message);
            if (operationCheck.shouldFail)
            {
                session?.TryRegisterOperation(OperationType.DeleteMagnet);
            }
            return;
        }

        float magnetWeight = MagnetWeightCalculator.Calculate(MoveingObject.transform.localScale, magnet.power);
        weights = Mathf.Max(0f, weights - magnetWeight);
        FindFirstObjectByType<instantiatemagumeto>()?.UnregisterUserMagnet(MoveingObject);
        Destroy(MoveingObject);
        MoveingObject = null;
        session?.RegisterOperation(OperationType.DeleteMagnet);
        FindFirstObjectByType<instantiatemagumeto>()?.NotifyRuleMetrics();
    }

    private void UpdateWeightText()
    {
        if (weightText == null)
        {
            return;
        }

        float displayMaxWeight = MaxWeight;
        StageRuleRuntime runtime = StageRuleRuntime.Active;
        if (runtime != null && runtime.IsRulesEnabled && runtime.Config.useWeightLimit)
        {
            displayMaxWeight = runtime.Config.maximumWeight;
        }

        string currentWeight = weights.ToString("F2");
        if (weights >= displayMaxWeight)
        {
            currentWeight = "<color=#ff0000>" + currentWeight + "</color>";
        }
        else if (weights > displayMaxWeight / 2f)
        {
            currentWeight = "<color=#e9f50a>" + currentWeight + "</color>";
        }
        weightText.text = currentWeight + "/" + displayMaxWeight.ToString("F2") + "kg";
    }

    private void MoveCameraWithKeyboard()
    {
        if (cam == null || MoveingObject != null || Playing)
        {
            return;
        }

        cam.transform.localPosition += new Vector3(
            Input.GetAxis("Horizontal") * 0.05f,
            Input.GetAxis("Vertical") * 0.05f,
            0f);
    }

    private void MoveCameraWithMouse()
    {
        if (cam == null)
        {
            return;
        }

        // 右クリック長押し＋移動の既存仕様を維持します。
        if (Input.GetMouseButton(1))
        {
            float moveX = Input.GetAxis("Mouse X") / Screen.width * 1920f * sensitiveMove * Time.unscaledDeltaTime;
            float moveY = Input.GetAxis("Mouse Y") / Screen.height * 1080f * sensitiveMove * Time.unscaledDeltaTime;
            cam.transform.localPosition -= new Vector3(moveX, moveY, 0f);
        }

        float moveZ = Input.GetAxis("Mouse ScrollWheel") * sensitiveZoom;
        if (!Mathf.Approximately(moveZ, 0f))
        {
            cam.transform.position += cam.transform.forward * moveZ;
        }
    }

    private void StartSimulation()
    {
        if (Playing || CurrentState == GameState.Cleared || CurrentState == GameState.Failed)
        {
            return;
        }

        if (TryDeselectMagnet(false))
        {
            MagneticPuzzleSession.Active?.CaptureBeforeStart();
            StageResetManager.Active?.CaptureSimulationStartState();
            if (MagneticPuzzleSession.Active == null || MagneticPuzzleSession.Active.TryBeginSimulation())
            {
                Starting();
            }
        }
    }

    public void StartPhysicsFromUI()
    {
        StartSimulation();
    }

    /// <summary>ヘルプを閉じた後も配置状態を維持し、ゲーム画面へ入力を戻します。</summary>
    public void FocusGameFromUI()
    {
        if (CurrentState == GameState.Paused)
        {
            Buttonresume();
        }
    }

    private void Starting()
    {
        electromagnetic = false;
        SetGameState(GameState.Playing);
    }

    private void Stoping()
    {
        electromagnetic = false;
        SetGameState(GameState.Building);
    }

    private static void SetGameState(GameState newState)
    {
        CurrentState = newState;
        Playing = newState == GameState.Playing || newState == GameState.Cleared;
    }

    // 既存のButtonイベント名はシーン参照を壊さないため残します。
    public void Buttonstrat()
    {
        StartSimulation();
    }

    public void ButtonStart()
    {
        Buttonstrat();
    }

    public void Buttonstop()
    {
        Stoping();
    }

    public void Buttonpause()
    {
        if (CurrentState == GameState.Paused || CurrentState == GameState.Cleared || CurrentState == GameState.Failed)
        {
            return;
        }

        stateBeforePause = CurrentState;
        Time.timeScale = 0f;
        CurrentState = GameState.Paused;
        if (pauseMenu != null) pauseMenu.SetActive(true);
    }

    public void Buttonresume()
    {
        Time.timeScale = 1f;
        SetGameState(stateBeforePause == GameState.Playing ? GameState.Playing : GameState.Building);
        if (pauseMenu != null) pauseMenu.SetActive(false);
    }

    public void poweronoff()
    {
        if (!Playing || CurrentState != GameState.Playing)
        {
            return;
        }

        electromagnetic = !electromagnetic;
    }

    public static void MarkCleared()
    {
        // 既存の物理オブジェクトを結果表示直前まで維持します。
        electromagnetic = false;
        CurrentState = GameState.Cleared;
        Playing = true;
    }

    public static void MarkFailed()
    {
        electromagnetic = false;
        CurrentState = GameState.Failed;
        Playing = false;
    }

    public static void ResetSimulationState()
    {
        electromagnetic = false;
        SetGameState(GameState.Building);
    }

    /// <summary>開始直前のスナップショットへ戻す既存Rキー・リセットボタン統合入口です。</summary>
    public void RestartAttempt()
    {
        if (!TryRestartAttempt())
        {
            return;
        }
    }

    public bool TryRestartAttempt()
    {
        StageRuleRuntime runtime = StageRuleRuntime.Active;
        RuleCheckResult resetCheck = runtime != null ? runtime.CanReset() : RuleCheckResult.Allowed();
        if (!resetCheck.allowed)
        {
            MagneticPuzzleRuntimeUI.Instance?.SetPreviewMessage(resetCheck.message);
            return false;
        }

        TryDeselectMagnet(true);
        if (StageResetManager.Active != null)
        {
            if (!StageResetManager.Active.Reset(ResetMode.SimulationStart)) return false;
        }
        else
        {
            MagneticPuzzleSession.Active?.RestoreBeforeStart();
        }
        ResetSimulationState();
        MagneticPuzzleRuntimeUI.Instance?.HideResult();
        Time.timeScale = 1f;
        return true;
    }

    public bool TryRestartStage()
    {
        StageRuleRuntime runtime = StageRuleRuntime.Active;
        RuleCheckResult resetCheck = runtime != null ? runtime.CanReset() : RuleCheckResult.Allowed();
        if (!resetCheck.allowed)
        {
            MagneticPuzzleRuntimeUI.Instance?.SetPreviewMessage(resetCheck.message);
            return false;
        }

        TryDeselectMagnet(true);
        if (StageResetManager.Active != null)
        {
            if (!StageResetManager.Active.Reset(ResetMode.StageStart)) return false;
        }
        else
        {
            MagneticPuzzleSession.Active?.RestoreBeforeStart();
            FindFirstObjectByType<instantiatemagumeto>()?.DeleteAllUserMagnetsForReset();
        }
        ResetSimulationState();
        MagneticPuzzleRuntimeUI.Instance?.HideResult();
        Time.timeScale = 1f;
        return true;
    }

}
