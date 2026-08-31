using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>プレビューの判定結果をboolより明確に扱うための列挙型です。</summary>
public enum MagnetPlacementStatus
{
    Placeable,
    NoMagnetSelected,
    NoSurface,
    ForbiddenSurface,
    Overlapping,
    WeightExceeded,
    MagnetCountExceeded
}

/// <summary>プレビューと確定配置で共有する判定結果です。</summary>
public struct MagnetPlacementEvaluation
{
    public MagnetPlacementStatus status;
    public Vector3 position;
    public Quaternion rotation;
    public Vector3 scale;
    public float weight;
    public string message;

    public bool CanPlace => status == MagnetPlacementStatus.Placeable;
}

// Unityシーンとの互換性を守るため、既存のクラス名「instantiatemagumeto」は変更していません。
public class instantiatemagumeto : MonoBehaviour
{
    private const float DefaultDrag = 1f;
    private const float DefaultMass = 1.5f;
    private const float DefaultAngularDrag = 0.5f;
    private const float PlacementLimitRate = 1.5f;

    private Vector3 firstPoint;
    private Vector3 secondPoint;
    private bool firstPointSet;
    private bool cantinuousinstantiate;
    private GameObject setingGameObject;
    private MagnetPlacementEvaluation lastEvaluation;
    private readonly List<GameObject> userMagnets = new List<GameObject>();
    private MaterialPropertyBlock previewPropertyBlock;

    [Header("マグネットプレハブ")]
    public GameObject nomalmagumeto;
    public GameObject arundmagumeto;
    public GameObject Electromagnet;

    [Header("透明マテリアル")]
    [SerializeField] private Material Claernomal;
    [SerializeField] private Material Cleararund;
    [SerializeField] private Material Clearnomal2;
    [SerializeField] private Material Cleararund2;
    [SerializeField] private Material Cleare_Electrom1;

    [Header("ノーマルマテリアル")]
    [SerializeField] private Material nomalmagumetoMaterial;
    [SerializeField] private Material arundmagumetoMaterial;
    [SerializeField] private Material nomalmagumetoMaterial2;
    [SerializeField] private Material arundmagumetoMaterial2;
    [SerializeField] private Material Electrom1;

    [Header("プレビュー色")]
    [SerializeField] private Color placeablePreviewColor = new Color(0.15f, 1f, 0.25f, 0.5f);
    [SerializeField] private Color invalidPreviewColor = new Color(1f, 0.1f, 0.1f, 0.5f);

    [Header("UI")]
    [SerializeField] private Canvas canvas;
    [SerializeField] private RectTransform canvasTransform;
    [SerializeField] private RectTransform cursorTransform;
    [SerializeField] private GameObject cursorPrefab;
    [SerializeField] private TextMeshProUGUI kariweightText;
    public GameButtonManeger GameButtonManeger;

    // Unity APIを使うMagunets生成はフィールド初期化時に行わず、Awakeで初期化します。
    // MonoBehaviourのコンストラクター相当のタイミングでMaterial等を触る例外を防ぎます。
    public static Magunets magunets;
    public int UserMagnetCount
    {
        get
        {
            RemoveDestroyedMagnets();
            return userMagnets.Count;
        }
    }
    public bool CanUndo => PlayerControler.CurrentState == PlayerControler.GameState.Building && UserMagnetCount > 0;
    public MagnetPlacementEvaluation LastEvaluation => lastEvaluation;

    private int lastNotifiedMagnetCount = -1;
    private float lastNotifiedWeight = float.NaN;

    private void Awake()
    {
        magunets = CreateEmptyMagnet();
        // MaterialPropertyBlockはUnityネイティブオブジェクトなので、フィールド初期化では生成しません。
        previewPropertyBlock = new MaterialPropertyBlock();
    }

    private void Start()
    {
        if (cursorPrefab != null)
        {
            cursorPrefab.SetActive(false);
        }
        NotifyRuleMetrics();
    }

    private void Update()
    {
        if (UIInputFocusGuard.IsTextInputFocused || MagneticPuzzleRuntimeUI.IsModalOpen)
        {
            return;
        }

        // 物理演算中は配置途中の半透明磁石を残さず、入力も受け付けません。
        if (PlayerControler.Playing)
        {
            if (setingGameObject != null)
            {
                CancelSelection();
            }
            return;
        }

        UpdateCursorPosition();

        // 右クリックは既存仕様どおりカメラ移動に使い、配置キャンセルはEscに限定します。
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            CancelSelection();
            return;
        }

        cantinuousinstantiate = Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.LeftControl);

        if (Input.GetMouseButtonDown(0) && !UIInteractionGuard.IsPointerOverInteractiveUI())
        {
            HandlePlacementClick();
        }

        UpdatePlacementPreview();
        NotifyRuleMetrics();
    }

    private void UpdateCursorPosition()
    {
        if (canvasTransform == null || cursorTransform == null)
        {
            return;
        }

        Camera canvasCamera = canvas != null ? canvas.worldCamera : null;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasTransform, Input.mousePosition, canvasCamera, out Vector2 mousePosition);
        cursorTransform.anchoredPosition = new Vector2(mousePosition.x, mousePosition.y - 95f);
    }

    private void HandlePlacementClick()
    {
        if (!HasSelectedMagnet() || !TryGetSurfaceHit(out RaycastHit hit))
        {
            return;
        }

        if (!firstPointSet)
        {
            if (hit.transform.CompareTag("Notouch"))
            {
                ShowEvaluation(new MagnetPlacementEvaluation { status = MagnetPlacementStatus.ForbiddenSurface });
                return;
            }

            firstPoint = hit.point;
            firstPointSet = true;
            settingobj();
            return;
        }

        secondPoint = hit.point;
        MagnetPlacementEvaluation evaluation = EvaluatePlacement(hit);
        ShowEvaluation(evaluation);
        if (!evaluation.CanPlace)
        {
            // 赤いプレビューと理由を残し、別の2点目を選び直せるようにします。
            return;
        }

        CreateRectangle(evaluation);
        FinishCurrentPreview(cantinuousinstantiate);
    }

    private void UpdatePlacementPreview()
    {
        if (!firstPointSet || setingGameObject == null)
        {
            return;
        }

        if (!TryGetSurfaceHit(out RaycastHit hit))
        {
            ShowEvaluation(new MagnetPlacementEvaluation { status = MagnetPlacementStatus.NoSurface });
            return;
        }

        MagnetPlacementEvaluation evaluation = EvaluatePlacement(hit);
        ShowEvaluation(evaluation);
    }

    private MagnetPlacementEvaluation EvaluatePlacement(RaycastHit hit)
    {
        MagnetPlacementEvaluation evaluation = new MagnetPlacementEvaluation
        {
            status = MagnetPlacementStatus.Placeable,
            position = (firstPoint + hit.point) / 2f,
            rotation = Quaternion.Euler(0f, 0f,
                Mathf.Atan2(hit.point.y - firstPoint.y, hit.point.x - firstPoint.x) * Mathf.Rad2Deg),
            scale = new Vector3(Vector3.Distance(firstPoint, hit.point),
                magunets.MagunetPrefab.transform.localScale.y,
                magunets.MagunetPrefab.transform.localScale.z)
        };
        evaluation.position.z = 0.85f;
        evaluation.weight = MagnetWeightCalculator.Calculate(evaluation.scale, magunets.power);

        if (hit.transform.CompareTag("Notouch"))
        {
            evaluation.status = MagnetPlacementStatus.ForbiddenSurface;
            return evaluation;
        }

        StageRuleRuntime runtime = StageRuleRuntime.Active;
        bool ruleOwnsWeightLimit = runtime != null && runtime.IsRulesEnabled &&
            runtime.Config != null && runtime.Config.useWeightLimit;
        if (!ruleOwnsWeightLimit &&
            PlayerControler.weights + evaluation.weight > PlayerControler.MaxWeight * PlacementLimitRate)
        {
            evaluation.status = MagnetPlacementStatus.WeightExceeded;
            return evaluation;
        }

        if (runtime != null && runtime.IsRulesEnabled)
        {
            RuleCheckResult ruleCheck = runtime.CanPlaceMagnet(
                UserMagnetCount, PlayerControler.weights, evaluation.weight);
            if (!ruleCheck.allowed)
            {
                evaluation.message = ruleCheck.message;
                evaluation.status = ruleCheck.violationCode == RuleViolationCode.MagnetCountExceeded
                    ? MagnetPlacementStatus.MagnetCountExceeded : MagnetPlacementStatus.WeightExceeded;
                return evaluation;
            }
        }

        ApplyPreviewTransform(evaluation);
        if (PreviewOverlapsStageObject())
        {
            evaluation.status = MagnetPlacementStatus.Overlapping;
        }

        return evaluation;
    }

    private void ShowEvaluation(MagnetPlacementEvaluation evaluation)
    {
        lastEvaluation = evaluation;
        if (setingGameObject != null && evaluation.status != MagnetPlacementStatus.NoSurface)
        {
            ApplyPreviewTransform(evaluation);
            ApplyPreviewColor(evaluation.CanPlace ? placeablePreviewColor : invalidPreviewColor);
            if (cursorPrefab != null)
            {
                cursorPrefab.SetActive(true);
            }
        }

        string message = string.IsNullOrWhiteSpace(evaluation.message)
            ? GetPlacementReason(evaluation.status) : evaluation.message;
        if (kariweightText != null)
        {
            kariweightText.text = evaluation.CanPlace
                ? evaluation.weight.ToString("F2") + "kg"
                : message;
        }
        MagneticPuzzleRuntimeUI.Instance?.SetPreviewMessage(message);
    }

    private void ApplyPreviewTransform(MagnetPlacementEvaluation evaluation)
    {
        if (setingGameObject == null)
        {
            return;
        }

        setingGameObject.transform.position = evaluation.position;
        setingGameObject.transform.rotation = evaluation.rotation;
        setingGameObject.transform.localScale = evaluation.scale;
    }

    private void ApplyPreviewColor(Color color)
    {
        if (setingGameObject == null)
        {
            return;
        }

        Renderer[] renderers = setingGameObject.GetComponentsInChildren<Renderer>(true);
        for (int index = 0; index < renderers.Length; index++)
        {
            Renderer renderer = renderers[index];
            renderer.GetPropertyBlock(previewPropertyBlock);
            // Standard/URP系の両方へ設定し、共有Materialそのものは変更しません。
            previewPropertyBlock.SetColor("_Color", color);
            previewPropertyBlock.SetColor("_BaseColor", color);
            renderer.SetPropertyBlock(previewPropertyBlock);
        }
    }

    private bool PreviewOverlapsStageObject()
    {
        if (setingGameObject == null)
        {
            return true;
        }

        BoxCollider box = setingGameObject.GetComponent<BoxCollider>();
        if (box == null)
        {
            return false;
        }

        Vector3 lossyScale = setingGameObject.transform.lossyScale;
        Vector3 halfExtents = Vector3.Scale(box.size * 0.5f, Abs(lossyScale));
        Vector3 center = setingGameObject.transform.TransformPoint(box.center);
        Collider[] overlaps = Physics.OverlapBox(center, halfExtents,
            setingGameObject.transform.rotation, ~0, QueryTriggerInteraction.Collide);
        for (int index = 0; index < overlaps.Length; index++)
        {
            Collider other = overlaps[index];
            // タグのない固定壁・ゴール・ボールなども、磁石と重なれば配置不可にします。
            if (maguneto2.IsBlockingPlacementCollider(other, setingGameObject.transform))
            {
                return true;
            }
        }

        return false;
    }

    private GameObject CreateRectangle(MagnetPlacementEvaluation evaluation)
    {
        if (!HasSelectedMagnet() || !evaluation.CanPlace)
        {
            return null;
        }

        StageRuleRuntime runtime = StageRuleRuntime.Active;
        if (runtime != null && runtime.IsRulesEnabled)
        {
            RuleCheckResult placementCheck = runtime.CanPlaceMagnet(
                UserMagnetCount, PlayerControler.weights, evaluation.weight);
            if (!placementCheck.allowed)
            {
                evaluation.message = placementCheck.message;
                evaluation.status = placementCheck.violationCode == RuleViolationCode.MagnetCountExceeded
                    ? MagnetPlacementStatus.MagnetCountExceeded : MagnetPlacementStatus.WeightExceeded;
                ShowEvaluation(evaluation);
                return null;
            }

            MagneticPuzzleSession session = MagneticPuzzleSession.Active;
            RuleCheckResult operationCheck = session != null
                ? session.CanPerformOperation(OperationType.PlaceMagnet) : RuleCheckResult.Allowed();
            if (!operationCheck.allowed)
            {
                MagneticPuzzleRuntimeUI.Instance?.SetPreviewMessage(operationCheck.message);
                if (operationCheck.shouldFail)
                {
                    session?.TryRegisterOperation(OperationType.PlaceMagnet);
                }
                return null;
            }
        }

        GameButtonManeger?.CanselButtons();
        GameObject rectangle = Instantiate(magunets.MagunetPrefab, evaluation.position, evaluation.rotation);
        rectangle.transform.localScale = evaluation.scale;

        maguneto2 magnetController = rectangle.GetComponent<maguneto2>();
        Rigidbody rb = rectangle.GetComponent<Rigidbody>();
        Renderer rectangleRenderer = rectangle.GetComponent<Renderer>();
        if (magnetController != null)
        {
            magnetController.CanDestroy = true;
            magnetController.power = magunets.power;
        }
        if (rb != null)
        {
            rb.mass = magunets.mass;
            rb.angularDamping = magunets.angularDrag;
            rb.linearDamping = magunets.drag;
        }
        if (rectangleRenderer != null && magunets.magunetMaterial != null)
        {
            // Renderer.materialはこのインスタンスだけを変更し、共有マテリアルを汚染しません。
            rectangleRenderer.material = magunets.magunetMaterial;
        }
        if (magunets.arondPower != 0f && rectangle.TryGetComponent(out barmagnet barMagnet))
        {
            barMagnet.power = magunets.arondPower;
        }

        userMagnets.Add(rectangle);
        MagneticPuzzleSession.Active?.RegisterOperation(OperationType.PlaceMagnet);
        NotifyRuleMetrics();
        return rectangle;
    }

    // 旧コードからの呼び出しを壊さないため、引数なしの入口も残します。
    private void CreateRectangle()
    {
        CreateRectangle(lastEvaluation);
    }

    public void Onnomal()
    {
        SetSelectedMagnet(new Magunets(47.75f, 0f, DefaultDrag, DefaultMass, DefaultAngularDrag,
            nomalmagumetoMaterial, nomalmagumeto, Claernomal));
    }

    public void Onarund()
    {
        SetSelectedMagnet(new Magunets(47.75f, 7.5f, DefaultDrag, DefaultMass, DefaultAngularDrag,
            arundmagumetoMaterial, arundmagumeto, Cleararund));
    }

    public void doublepowernomal()
    {
        SetSelectedMagnet(new Magunets(95.5f, 0f, DefaultDrag, DefaultMass, DefaultAngularDrag,
            nomalmagumetoMaterial2, nomalmagumeto, Clearnomal2));
    }

    public void doublepowerarund()
    {
        SetSelectedMagnet(new Magunets(95.5f, 15f, DefaultDrag, DefaultMass, DefaultAngularDrag,
            arundmagumetoMaterial2, arundmagumeto, Cleararund2));
    }

    public void selectmagunet()
    {
        GameObject selectedButton = EventSystem.current != null
            ? EventSystem.current.currentSelectedGameObject
            : null;
        if (selectedButton == null)
        {
            return;
        }

        switch (selectedButton.name)
        {
            case "nomal1": Onnomal(); break;
            case "nomal2": doublepowernomal(); break;
            case "around": Onarund(); break;
            case "around2": doublepowerarund(); break;
            case "electronic1":
                SetSelectedMagnet(new Magunets(55.45f, 7.5f, DefaultDrag, DefaultMass, DefaultAngularDrag,
                    Electrom1, Electromagnet, Cleare_Electrom1));
                break;
        }
    }

    private void SetSelectedMagnet(Magunets selectedMagnet)
    {
        CancelSelection();
        magunets = selectedMagnet;
    }

    public void settingobj()
    {
        if (!HasSelectedMagnet())
        {
            return;
        }

        setingGameObject = Instantiate(magunets.MagunetPrefab, firstPoint, Quaternion.identity);
        if (setingGameObject.TryGetComponent(out BoxCollider settingBox))
        {
            settingBox.isTrigger = true;
            settingBox.enabled = true;
        }
        if (setingGameObject.TryGetComponent(out Rigidbody previewBody))
        {
            previewBody.isKinematic = true;
            previewBody.useGravity = false;
        }
        if (setingGameObject.TryGetComponent(out MeshRenderer meshRenderer) && magunets.ClearMaterial != null)
        {
            // 透明プレビュー用のMaterial参照は生成物だけへ設定します。
            meshRenderer.material = magunets.ClearMaterial;
        }
    }

    public void UndoLastMagnet()
    {
        RemoveDestroyedMagnets();
        if (!CanUndo)
        {
            return;
        }

        int lastIndex = userMagnets.Count - 1;
        GameObject magnetObject = userMagnets[lastIndex];
        MagneticPuzzleSession session = MagneticPuzzleSession.Active;
        RuleCheckResult operationCheck = session != null
            ? session.CanPerformOperation(OperationType.Undo) : RuleCheckResult.Allowed();
        if (!operationCheck.allowed)
        {
            MagneticPuzzleRuntimeUI.Instance?.SetPreviewMessage(operationCheck.message);
            if (operationCheck.shouldFail)
            {
                session?.TryRegisterOperation(OperationType.Undo);
            }
            return;
        }
        userMagnets.RemoveAt(lastIndex);
        SubtractMagnetWeight(magnetObject);
        if (magnetObject != null)
        {
            Destroy(magnetObject);
        }
        session?.RegisterOperation(OperationType.Undo);
        NotifyRuleMetrics();
    }

    // ボタンイベントへ設定しやすい短い別名です。
    public void Undo()
    {
        UndoLastMagnet();
    }

    public void DeleteAllUserMagnets()
    {
        DeleteAllUserMagnetsInternal(true);
    }

    /// <summary>ステージリセット専用。リセット中の削除はプレイヤー操作として数えません。</summary>
    public void DeleteAllUserMagnetsForReset()
    {
        DeleteAllUserMagnetsInternal(false);
    }

    private void DeleteAllUserMagnetsInternal(bool countOperation)
    {
        RemoveDestroyedMagnets();
        if (PlayerControler.CurrentState != PlayerControler.GameState.Building)
        {
            return;
        }

        bool deletedAny = userMagnets.Count > 0;
        MagneticPuzzleSession session = MagneticPuzzleSession.Active;
        if (deletedAny && countOperation)
        {
            RuleCheckResult operationCheck = session != null
                ? session.CanPerformOperation(OperationType.DeleteAllMagnets) : RuleCheckResult.Allowed();
            if (!operationCheck.allowed)
            {
                MagneticPuzzleRuntimeUI.Instance?.SetPreviewMessage(operationCheck.message);
                if (operationCheck.shouldFail)
                {
                    session?.TryRegisterOperation(OperationType.DeleteAllMagnets);
                }
                return;
            }
        }
        for (int index = userMagnets.Count - 1; index >= 0; index--)
        {
            GameObject magnetObject = userMagnets[index];
            SubtractMagnetWeight(magnetObject);
            if (magnetObject != null)
            {
                Destroy(magnetObject);
            }
        }
        userMagnets.Clear();
        CancelPreviewOnly();
        if (deletedAny && countOperation)
        {
            session?.RegisterOperation(OperationType.DeleteAllMagnets);
        }
        NotifyRuleMetrics();
    }

    public void DeleteAll()
    {
        DeleteAllUserMagnets();
    }

    public bool IsUserMagnet(GameObject magnetObject)
    {
        RemoveDestroyedMagnets();
        return magnetObject != null && userMagnets.Contains(magnetObject);
    }

    public void UnregisterUserMagnet(GameObject magnetObject)
    {
        if (magnetObject != null)
        {
            userMagnets.Remove(magnetObject);
        }
        NotifyRuleMetrics();
    }

    /// <summary>ルールRuntimeへ現在の磁石数と重量を通知します。値が変わった時だけ通知します。</summary>
    public void NotifyRuleMetrics()
    {
        StageRuleRuntime runtime = StageRuleRuntime.Active;
        if (runtime == null || !runtime.IsInitialized)
        {
            return;
        }

        int count = UserMagnetCount;
        float weight = PlayerControler.weights;
        bool weightChanged = float.IsNaN(lastNotifiedWeight) || !Mathf.Approximately(lastNotifiedWeight, weight);
        if (count != lastNotifiedMagnetCount)
        {
            lastNotifiedMagnetCount = count;
            runtime.NotifyMagnetCountChanged(count);
        }
        if (weightChanged)
        {
            lastNotifiedWeight = weight;
            runtime.NotifyWeightChanged(weight);
        }
    }

    /// <summary>ルール側の試行状態が初期化された後、現在値を必ず再送します。</summary>
    public void ForceNotifyRuleMetrics()
    {
        lastNotifiedMagnetCount = -1;
        lastNotifiedWeight = float.NaN;
        NotifyRuleMetrics();
    }

    private void SubtractMagnetWeight(GameObject magnetObject)
    {
        if (magnetObject == null)
        {
            return;
        }

        maguneto2 magnet = magnetObject.GetComponent<maguneto2>();
        if (magnet != null)
        {
            PlayerControler.weights = Mathf.Max(0f,
                PlayerControler.weights - MagnetWeightCalculator.Calculate(magnetObject.transform.localScale, magnet.power));
        }
    }

    private void FinishCurrentPreview(bool keepMagnetSelection)
    {
        CancelPreviewOnly();
        if (!keepMagnetSelection)
        {
            magunets = CreateEmptyMagnet();
            GameButtonManeger?.CanselButtons();
        }
    }

    private void CancelPreviewOnly()
    {
        if (setingGameObject != null)
        {
            Destroy(setingGameObject);
        }
        setingGameObject = null;
        firstPoint = Vector3.zero;
        secondPoint = Vector3.zero;
        firstPointSet = false;
        lastEvaluation = new MagnetPlacementEvaluation { status = MagnetPlacementStatus.NoMagnetSelected };
        if (cursorPrefab != null)
        {
            cursorPrefab.SetActive(false);
        }
        MagneticPuzzleRuntimeUI.Instance?.SetPreviewMessage(string.Empty);
    }

    // 既存のButtonイベント名は維持しつつ、プレビューと選択を安全に解除します。
    public void serectcansel()
    {
        CancelSelection();
    }

    public void CancelSelection()
    {
        FinishCurrentPreview(false);
    }

    private bool HasSelectedMagnet()
    {
        return magunets != null && magunets.MagunetPrefab != null && magunets.power > 0f;
    }

    private bool TryGetSurfaceHit(out RaycastHit surfaceHit)
    {
        surfaceHit = default;
        Camera activeCamera = Camera.main;
        if (activeCamera == null)
        {
            return false;
        }

        RaycastHit[] hits = Physics.RaycastAll(activeCamera.ScreenPointToRay(Input.mousePosition), 1000f);
        System.Array.Sort(hits, (left, right) => left.distance.CompareTo(right.distance));
        for (int index = 0; index < hits.Length; index++)
        {
            if (setingGameObject != null && hits[index].collider.transform.root.gameObject == setingGameObject)
            {
                continue;
            }

            surfaceHit = hits[index];
            return true;
        }
        return false;
    }

    private static Vector3 Abs(Vector3 value)
    {
        return new Vector3(Mathf.Abs(value.x), Mathf.Abs(value.y), Mathf.Abs(value.z));
    }

    private static string GetPlacementReason(MagnetPlacementStatus status)
    {
        switch (status)
        {
            case MagnetPlacementStatus.Overlapping: return "ステージ上の物体と重なっています";
            case MagnetPlacementStatus.WeightExceeded: return "重量上限を超えています";
            case MagnetPlacementStatus.MagnetCountExceeded: return "磁石の本数上限を超えています";
            case MagnetPlacementStatus.NoSurface:
            case MagnetPlacementStatus.ForbiddenSurface: return "ここには配置できません";
            case MagnetPlacementStatus.Placeable: return "配置できます";
            default: return string.Empty;
        }
    }

    private void RemoveDestroyedMagnets()
    {
        userMagnets.RemoveAll(magnetObject => magnetObject == null);
    }

    private static Magunets CreateEmptyMagnet()
    {
        return new Magunets(0f, 0f, 0f, 0f, 0f, null, null, null);
    }
}
