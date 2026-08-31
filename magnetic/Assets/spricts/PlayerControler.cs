using TMPro;
using UnityEngine;

// Unityシーンとの互換性を守るため、既存のクラス名「PlayerControler」は変更していません。
public class PlayerControler : MonoBehaviour
{
    public enum GameState
    {
        Building,
        Playing,
        Paused,
        Cleared
    }

    GameObject MoveingObject;
    float speed = 0.05f;

    [SerializeField] float sensitiveMove = 200f;
    [SerializeField] float sensitiveZoom = 2f;
    [SerializeField] private GameObject pauseMenu;

    private Camera cam;
    private GameState stateBeforePause = GameState.Building;

    // 既存スクリプトが参照しているため、Playingフラグは残して状態管理と同期します。
    public static bool Playing = false;
    public static GameState CurrentState { get; private set; } = GameState.Building;
    public static float weights;

    [Header("ステージ重量設定")]
    [Tooltip("このステージの制限重量です。重量表示・星評価・磁石生成上限に使用されます。")]
    [SerializeField, Min(0.01f)] private float stageMaxWeight = 15f;

    public static float MaxWeight { get; private set; } = 15f;
    public TextMeshProUGUI weightText;
    public static bool electromagnetic = false;

    private void Awake()
    {
        weights = 0f;
        MaxWeight = Mathf.Max(0.01f, stageMaxWeight);
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        stageMaxWeight = Mathf.Max(0.01f, stageMaxWeight);
    }
#endif

    void Start()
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

        UpdateWeightText();
    }

    void Update()
    {
        // 名前入力中はゲーム操作キーを受け取らないようにします。
        if (UIInputFocusGuard.IsTextInputFocused)
        {
            return;
        }

        // クリア画面中は結果を固定し、ゲーム操作で解除されないようにします。
        if (CurrentState == GameState.Cleared)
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
        if (UIInputFocusGuard.IsTextInputFocused || Playing || MoveingObject == null)
        {
            return;
        }

        // 既存のWASD移動・QE回転は、磁石を選択している間だけ実行します。
        if (Input.GetKey(KeyCode.W))
        {
            MoveingObject.transform.position += new Vector3(0, speed, 0);
        }
        if (Input.GetKey(KeyCode.S))
        {
            MoveingObject.transform.position += new Vector3(0, -speed, 0);
        }
        if (Input.GetKey(KeyCode.A))
        {
            MoveingObject.transform.position += new Vector3(-speed, 0, 0);
        }
        if (Input.GetKey(KeyCode.D))
        {
            MoveingObject.transform.position += new Vector3(speed, 0, 0);
        }
        if (Input.GetKey(KeyCode.Q))
        {
            MoveingObject.transform.rotation *= Quaternion.Euler(0, 0, speed * 15);
        }
        if (Input.GetKey(KeyCode.E))
        {
            MoveingObject.transform.rotation *= Quaternion.Euler(0, 0, -speed * 15);
        }
    }

    private void HandleMouseSelection()
    {
        if (!Input.GetMouseButtonDown(0) || Playing)
        {
            return;
        }

        // Buttonなどの操作時だけ背後の3D磁石へクリックを通しません。
        // 透明な装飾パネルは対象外なので、ホワイトボード上の配置を妨げません。
        if (UIInteractionGuard.IsPointerOverInteractiveUI())
        {
            return;
        }

        Camera activeCamera = Camera.main != null ? Camera.main : cam;
        if (activeCamera == null)
        {
            return;
        }

        Ray ray = activeCamera.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out RaycastHit hit))
        {
            return;
        }

        GameObject hitRoot = hit.collider.transform.root.gameObject;
        if (hitRoot.CompareTag("Maguneto"))
        {
            maguneto2 hitMagnet = hitRoot.GetComponent<maguneto2>();

            // ステージ初期配置は固定したまま、プレイヤーが配置した磁石だけ再編集できます。
            if (hitMagnet != null && hitMagnet.CanDestroy)
            {
                SelectMagnet(hitRoot);
            }
            return;
        }

        // 未選択時に背景をクリックしてもnullへアクセスしない安全な解除処理です。
        TryDeselectMagnet(false);
    }

    private void HandleCommandKeys()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            TryDeselectMagnet(false);
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            StartSimulation();
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            Stoping();
        }

        if (Input.GetKeyDown(KeyCode.Backspace))
        {
            DeleteSelectedMagnet();
        }

        if (Input.GetKeyDown(KeyCode.P))
        {
            if (CurrentState == GameState.Paused)
            {
                Buttonresume();
            }
            else
            {
                Buttonpause();
            }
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

        // 重なっている磁石は確定できないため、現在の選択を維持します。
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
            outline.OutlineColor = Color.red;
        }
        else
        {
            outline.enabled = true;
        }

        selectedCollider.isTrigger = true;
        MoveingObject = selectedObject;
    }

    private bool TryDeselectMagnet(bool force)
    {
        if (MoveingObject == null)
        {
            MoveingObject = null;
            return true;
        }

        maguneto2 magnet = MoveingObject.GetComponent<maguneto2>();
        if (!force && magnet != null && magnet.overlapping)
        {
            return false;
        }

        Outline1 outline = MoveingObject.GetComponent<Outline1>();
        if (outline != null)
        {
            outline.enabled = false;
        }

        BoxCollider selectedCollider = MoveingObject.GetComponent<BoxCollider>();
        if (selectedCollider != null)
        {
            selectedCollider.isTrigger = false;
        }

        MoveingObject = null;
        return true;
    }

    private void DeleteSelectedMagnet()
    {
        if (MoveingObject == null || Playing)
        {
            return;
        }

        maguneto2 magnet = MoveingObject.GetComponent<maguneto2>();
        if (magnet == null || !magnet.CanDestroy)
        {
            return;
        }

        // 配置時と同じ共通式で重量を戻し、浮動小数の誤差で負数にならないようにします。
        float magnetWeight = MagnetWeightCalculator.Calculate(MoveingObject.transform.localScale, magnet.power);
        weights = Mathf.Max(0f, weights - magnetWeight);
        Destroy(MoveingObject);
        MoveingObject = null;
    }

    private void UpdateWeightText()
    {
        if (weightText == null)
        {
            return;
        }

        string currentWeight = weights.ToString("F2");
        if (weights >= MaxWeight)
        {
            currentWeight = "<color=#ff0000>" + currentWeight + "</color>";
        }
        else if (weights > MaxWeight / 2f)
        {
            currentWeight = "<color=#e9f50a>" + currentWeight + "</color>";
        }

        weightText.text = currentWeight + "/" + MaxWeight.ToString("F2") + "kg";
    }

    private void MoveCameraWithKeyboard()
    {
        // 磁石操作中にカメラも同時移動しないよう、未選択時だけWASDをカメラへ使います。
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

        // 従来操作を維持し、右クリックを押している間は画面をドラッグ移動します。
        if (Input.GetMouseButton(1))
        {
            float moveX = Input.GetAxis("Mouse X") / Screen.width * 1920f * sensitiveMove * Time.unscaledDeltaTime;
            float moveY = Input.GetAxis("Mouse Y") / Screen.height * 1080f * sensitiveMove * Time.unscaledDeltaTime;
            cam.transform.localPosition -= new Vector3(moveX, moveY, 0f);
        }

        // マウスホイールでカメラの前後位置を変え、拡大・縮小します。
        float moveZ = Input.GetAxis("Mouse ScrollWheel") * sensitiveZoom;
        if (!Mathf.Approximately(moveZ, 0f))
        {
            cam.transform.position += cam.transform.forward * moveZ;
        }
    }

    private void StartSimulation()
    {
        if (Playing)
        {
            return;
        }

        // 選択中でも一度の開始操作で「選択解除→物理開始」まで行います。
        if (TryDeselectMagnet(false))
        {
            Starting();
        }
    }

    void Starting()
    {
        electromagnetic = false;
        SetGameState(GameState.Playing);
    }

    void Stoping()
    {
        electromagnetic = false;
        SetGameState(GameState.Building);
    }

    private static void SetGameState(GameState newState)
    {
        CurrentState = newState;
        Playing = newState == GameState.Playing;
    }

    // 既存のButtonイベント名はシーン参照を壊さないため残します。
    public void Buttonstrat()
    {
        StartSimulation();
    }

    // 新しく設定する場合に使える正しい綴りの別名です。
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
        if (CurrentState == GameState.Paused)
        {
            return;
        }

        stateBeforePause = CurrentState;
        Time.timeScale = 0f;
        CurrentState = GameState.Paused;
        if (pauseMenu != null)
        {
            pauseMenu.SetActive(true);
        }
    }

    public void Buttonresume()
    {
        Time.timeScale = 1f;
        SetGameState(stateBeforePause == GameState.Playing ? GameState.Playing : GameState.Building);
        if (pauseMenu != null)
        {
            pauseMenu.SetActive(false);
        }
    }

    public void poweronoff()
    {
        if (Playing)
        {
            electromagnetic = !electromagnetic;
        }
    }

    public static void MarkCleared()
    {
        // balls/maguneto2の既存挙動を保つためPlayingは維持し、Time.timeScaleで結果を静止します。
        Playing = true;
        electromagnetic = false;
        CurrentState = GameState.Cleared;
    }

    public static void ResetSimulationState()
    {
        electromagnetic = false;
        SetGameState(GameState.Building);
    }
}
