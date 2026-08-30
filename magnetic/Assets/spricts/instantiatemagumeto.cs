using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

// Unityシーンとの互換性を守るため、既存のクラス名「instantiatemagumeto」は変更していません。
public class instantiatemagumeto : MonoBehaviour
{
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

    public static Magunets magunets = CreateEmptyMagnet();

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
        if (Input.GetMouseButtonDown(0))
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

        Camera activeCamera = Camera.main;
        if (activeCamera == null || !Physics.Raycast(activeCamera.ScreenPointToRay(Input.mousePosition), out RaycastHit hit))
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

        secondPoint = hit.point;
        maguneto2 previewMagnet = setingGameObject != null ? setingGameObject.GetComponent<maguneto2>() : null;
        bool canCreate = previewMagnet != null && !previewMagnet.overlapping;
        if (canCreate)
        {
            CreateRectangle();
        }

        // Ctrl/Command中は磁石の種類だけ保持し、続けて次の1点目を指定できます。
        FinishCurrentPreview(cantinuousinstantiate);
    }

    private void UpdatePlacementPreview()
    {
        if (setingGameObject == null || Camera.main == null)
        {
            return;
        }

        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out RaycastHit hit))
        {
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

        if (cursorPrefab != null)
        {
            cursorPrefab.SetActive(true);
        }
        if (kariweightText != null)
        {
            float previewWeight = MagnetWeightCalculator.Calculate(previewScale, magunets.power);
            kariweightText.text = previewWeight.ToString("F2") + "kg";
        }
    }

    void CreateRectangle()
    {
        if (!HasSelectedMagnet())
        {
            return;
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
            return;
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
            magunets = CreateEmptyMagnet();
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

    private static Magunets CreateEmptyMagnet()
    {
        return new Magunets(0f, 0f, 0f, 0f, 0f, null, null, null);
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
