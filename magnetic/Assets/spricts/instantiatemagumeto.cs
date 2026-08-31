using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

// Unityシーンとの互換性を守るため、既存のクラス名「instantiatemagumeto」は変更していません。
public class instantiatemagumeto : MonoBehaviour
{
    public enum PlacementState
    {
        Valid,
        NoSurface,
        ForbiddenArea,
        Overlapping,
        WeightExceeded
    }

    private const float DefaultDrag = 1f;
    private const float DefaultMass = 1.5f;
    private const float DefaultAngularDrag = 0.5f;
    private const float PlacementLimitRate = 1.5f;

    private Vector3 firstPoint;
    private Vector3 secondPoint;
    private bool firstPointSet = false;

    [Header("マグネットプレハブ")]
    public GameObject nomalmagumeto;
    public GameObject arundmagumeto;
    public GameObject Electromagnet;

    bool cantinuousinstantiate = false;
    private GameObject setingGameObject;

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

    [Header("UI")]
    [SerializeField] Canvas canvas;
    [SerializeField] RectTransform canvasTransform;
    [SerializeField] RectTransform cursorTransform;
    [SerializeField] GameObject cursorPrefab;
    [SerializeField] TextMeshProUGUI kariweightText;
    public GameButtonManeger GameButtonManeger;

    [Header("配置プレビュー表示")]
    [SerializeField] private Color validPreviewColor = new Color(0.1f, 1f, 0.2f, 0.5f);
    [SerializeField] private Color invalidPreviewColor = new Color(1f, 0.1f, 0.1f, 0.5f);

    // MonoBehaviourのフィールド初期化中にUnity参照を含む生成処理を行わないようnullで開始します。
    public static Magunets magunets;

    private void Awake()
    {
        // Domain Reloadを無効にしたEditor設定でも、前のシーンの選択を持ち越しません。
        magunets = null;
    }

    void Start()
    {
        if (cursorPrefab != null)
        {
            cursorPrefab.SetActive(false);
        }
    }

    void Update()
    {
        if (UIInputFocusGuard.IsTextInputFocused)
        {
            return;
        }

        // 物理演算が始まった場合は、配置途中の半透明磁石を残しません。
        if (PlayerControler.Playing)
        {
            if (setingGameObject != null)
            {
                CancelSelection();
            }
            return;
        }

        UpdateCursorPosition();

        // 右クリックはカメラ移動に使うため、配置キャンセルはEscだけにします。
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            CancelSelection();
            return;
        }

        cantinuousinstantiate = Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.LeftControl);

        // 従来どおり3D側のNotouchタグで配置可否を判断します。
        // 全画面の透明UIがあるステージでも、配置クリックを遮らないようにします。
        if (Input.GetMouseButtonDown(0) && !UIInteractionGuard.IsPointerOverInteractiveUI())
        {
            HandlePlacementClick();
        }

        UpdatePlacementPreview();
    }

    private void UpdateCursorPosition()
    {
        if (canvasTransform == null || cursorTransform == null)
        {
            return;
        }

        Camera canvasCamera = canvas != null ? canvas.worldCamera : null;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasTransform,
            Input.mousePosition,
            canvasCamera,
            out Vector2 mousePosition);
        cursorTransform.anchoredPosition = new Vector2(mousePosition.x, mousePosition.y - 95);
    }

    private void HandlePlacementClick()
    {
        if (!HasSelectedMagnet())
        {
            return;
        }

        if (!TryGetBoardHit(out RaycastHit hit))
        {
            return;
        }

        if (hit.transform.CompareTag("Notouch"))
        {
            return;
        }

        if (!firstPointSet)
        {
            firstPoint = hit.point;
            firstPointSet = true;
            settingobj();
            return;
        }

        PlacementState placementState = EvaluatePlacement(hit);
        UpdatePreviewAppearance(placementState);
        if (placementState != PlacementState.Valid)
        {
            // 無効な場所をクリックしても選択を解除せず、置ける場所へ修正できるようにします。
            return;
        }

        secondPoint = hit.point;
        if (!CreateRectangle())
        {
            return;
        }

        // Ctrl/Command中は磁石の種類だけ保持し、続けて次の1点目を指定できます。
        FinishCurrentPreview(cantinuousinstantiate);
    }

    private void UpdatePlacementPreview()
    {
        if (setingGameObject == null)
        {
            return;
        }

        if (!TryGetBoardHit(out RaycastHit hit))
        {
            UpdatePreviewAppearance(PlacementState.NoSurface);
            return;
        }

        Vector3 center = (firstPoint + hit.point) / 2f;
        center = new Vector3(center.x, center.y, 0.85f);
        float distance = Vector3.Distance(firstPoint, hit.point);
        float angle = Mathf.Atan2(hit.point.y - firstPoint.y, hit.point.x - firstPoint.x) * Mathf.Rad2Deg;
        Vector3 previewScale = new Vector3(
            distance,
            setingGameObject.transform.localScale.y,
            setingGameObject.transform.localScale.z);

        setingGameObject.transform.position = center;
        setingGameObject.transform.rotation = Quaternion.Euler(0, 0, angle);
        setingGameObject.transform.localScale = previewScale;

        // Transform変更直後のTrigger状態を配置判定へ反映します。
        Physics.SyncTransforms();
        PlacementState placementState = EvaluatePlacement(hit);
        UpdatePreviewAppearance(placementState);

        if (cursorPrefab != null)
        {
            cursorPrefab.SetActive(true);
        }
        if (kariweightText != null && placementState == PlacementState.Valid)
        {
            float previewWeight = MagnetWeightCalculator.Calculate(previewScale, magunets.power);
            kariweightText.text = previewWeight.ToString("F2") + "kg";
        }
    }

    private bool CreateRectangle()
    {
        if (!HasSelectedMagnet())
        {
            return false;
        }

        if (GameButtonManeger != null)
        {
            GameButtonManeger.CanselButtons();
        }

        Vector3 center = (firstPoint + secondPoint) / 2f;
        center = new Vector3(center.x, center.y, 0.85f);
        float distance = Vector3.Distance(firstPoint, secondPoint);
        float angle = Mathf.Atan2(secondPoint.y - firstPoint.y, secondPoint.x - firstPoint.x) * Mathf.Rad2Deg;
        Vector3 newScale = new Vector3(
            distance,
            magunets.MagunetPrefab.transform.localScale.y,
            magunets.MagunetPrefab.transform.localScale.z);

        // 仕様どおり最大重量の1.5倍までは配置・クリア可能です。最大重量以上は星0になります。
        float newMagnetWeight = MagnetWeightCalculator.Calculate(newScale, magunets.power);
        if (PlayerControler.weights + newMagnetWeight > PlayerControler.MaxWeight * PlacementLimitRate)
        {
            return false;
        }

        GameObject rectangle = Instantiate(magunets.MagunetPrefab, center, Quaternion.Euler(0, 0, angle));
        rectangle.transform.localScale = newScale;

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
            rectangleRenderer.material = magunets.magunetMaterial;
        }

        if (magunets.arondPower != 0f && rectangle.TryGetComponent(out barmagnet barMagnet))
        {
            barMagnet.power = magunets.arondPower;
        }

        return true;
    }

    private bool TryGetBoardHit(out RaycastHit boardHit)
    {
        boardHit = default;
        Camera activeCamera = Camera.main;
        if (activeCamera == null)
        {
            return false;
        }

        // 半透明プレビュー自身がRaycastを奪わないよう、奥にある最初の面を採用します。
        RaycastHit[] hits = Physics.RaycastAll(activeCamera.ScreenPointToRay(Input.mousePosition));
        Array.Sort(hits, (left, right) => left.distance.CompareTo(right.distance));
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null)
            {
                continue;
            }

            if (setingGameObject != null && hit.collider.transform.IsChildOf(setingGameObject.transform))
            {
                continue;
            }

            boardHit = hit;
            return true;
        }

        return false;
    }

    private PlacementState EvaluatePlacement(RaycastHit hit)
    {
        if (hit.collider == null)
        {
            return PlacementState.NoSurface;
        }
        if (hit.transform.CompareTag("Notouch"))
        {
            return PlacementState.ForbiddenArea;
        }

        maguneto2 previewMagnet = setingGameObject != null
            ? setingGameObject.GetComponent<maguneto2>()
            : null;
        if (previewMagnet == null || previewMagnet.overlapping)
        {
            return PlacementState.Overlapping;
        }

        float previewWeight = MagnetWeightCalculator.Calculate(setingGameObject.transform.localScale, magunets.power);
        if (PlayerControler.weights + previewWeight > PlayerControler.MaxWeight * PlacementLimitRate)
        {
            return PlacementState.WeightExceeded;
        }

        return PlacementState.Valid;
    }

    private void UpdatePreviewAppearance(PlacementState state)
    {
        if (setingGameObject == null)
        {
            return;
        }

        Color previewColor = state == PlacementState.Valid ? validPreviewColor : invalidPreviewColor;
        foreach (Renderer previewRenderer in setingGameObject.GetComponentsInChildren<Renderer>())
        {
            MaterialPropertyBlock properties = new MaterialPropertyBlock();
            previewRenderer.GetPropertyBlock(properties);
            properties.SetColor("_BaseColor", previewColor);
            properties.SetColor("_Color", previewColor);
            previewRenderer.SetPropertyBlock(properties);
        }

        if (kariweightText != null && state != PlacementState.Valid)
        {
            kariweightText.text = GetPlacementMessage(state);
        }
    }

    private static string GetPlacementMessage(PlacementState state)
    {
        switch (state)
        {
            case PlacementState.Overlapping:
                return "ほかの磁石と重なっています";
            case PlacementState.WeightExceeded:
                return "重量上限を超えています";
            case PlacementState.ForbiddenArea:
            case PlacementState.NoSurface:
                return "ここには配置できません";
            default:
                return string.Empty;
        }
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
            case "nomal1":
                Onnomal();
                break;
            case "nomal2":
                doublepowernomal();
                break;
            case "around":
                Onarund();
                break;
            case "around2":
                doublepowerarund();
                break;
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
        if (setingGameObject.TryGetComponent(out MeshRenderer meshRenderer) && magunets.ClearMaterial != null)
        {
            meshRenderer.material = magunets.ClearMaterial;
        }
    }

    private void FinishCurrentPreview(bool keepMagnetSelection)
    {
        if (setingGameObject != null)
        {
            Destroy(setingGameObject);
        }

        setingGameObject = null;
        firstPoint = Vector3.zero;
        secondPoint = Vector3.zero;
        firstPointSet = false;

        if (cursorPrefab != null)
        {
            cursorPrefab.SetActive(false);
        }

        if (!keepMagnetSelection)
        {
            magunets = null;
            if (GameButtonManeger != null)
            {
                GameButtonManeger.CanselButtons();
            }
        }
    }

    private bool HasSelectedMagnet()
    {
        return magunets != null && magunets.MagunetPrefab != null && magunets.power > 0f;
    }

    // 既存のButtonイベント名はシーン参照を壊さないため残します。
    public void serectcansel()
    {
        CancelSelection();
    }

    public void CancelSelection()
    {
        FinishCurrentPreview(false);
    }
}
