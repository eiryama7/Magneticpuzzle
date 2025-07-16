using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;

public class instantiatemagumeto : MonoBehaviour
{
    private Vector3 firstPoint;
    private Vector3 secondPoint;
    private bool firstPointSet = false;
    public bool isnomal = false;
    public bool isarund = false;
    public GameObject nomalmagumeto;
    public GameObject arundmagumeto;
    bool cantinuousinstantiate = false;
    bool setdouble = false;
    bool setingpoint = false;
    private GameObject setingGameObject; 
    float UIdistance = 0.075f;
    [SerializeField] Material around_2material;
    [SerializeField] Material nomal_2material;
    [Header("ボタンゲームオブエクト")]
    [SerializeField] GameObject around_button;
    [SerializeField] GameObject nomal_button;
    [SerializeField] GameObject around_button_2;
    [SerializeField] GameObject nomal_button_2;
    [Header("ノーマルボタンスプライン")]
    [SerializeField] private Sprite nomal_button_sprite;
    [SerializeField] private Sprite arund_button_sprite;
    [SerializeField] private Sprite nomal_button_2_sprite;
    [SerializeField] private Sprite arund_button_2_sprite;
    [Header("選択時ボタン")]
    [SerializeField] Sprite selectnormal;
    [SerializeField] Sprite selectarund;
    [SerializeField] Sprite selectnormal_2;
    [SerializeField] Sprite selectarund_2;
    [Header("透明マテリアル")] 
    [SerializeField] private Material Claernomal;
    [SerializeField] private Material Cleararund;
    [SerializeField] private Material Clearnomal2;
    [SerializeField] private Material Cleararund2;
    [Header("ノーマルマテリアル")]
    [SerializeField] private Material nomalmagumetoMaterial;
    [SerializeField] private Material arundmagumetoMaterial;
    [SerializeField] private Material nomalmagumetoMaterial2;
    [SerializeField] private Material arundmagumetoMaterial2;
    [Header("UI")]
    [SerializeField] Canvas canvas;
    [SerializeField] RectTransform canvasTransform;
    [SerializeField] RectTransform cursorTransform;
    [SerializeField] GameObject cursorPrefab;
    [SerializeField] TextMeshProUGUI kariweightText;
    public GameButtonManeger GameButtonManeger;
    Magunets magunets = new Magunets(0, 0, 0, 0, 0, null, null,null);
    // Start is called before the first frame update
    void Start()
    {
        cursorPrefab.SetActive(false);
    }

    // Update is called once per frame
    void Update()
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasTransform, Input.mousePosition, canvas.worldCamera, out var mousePosition);
        cursorTransform.anchoredPosition = new Vector2(mousePosition.x , mousePosition.y - 95);
        Ray toray = Camera.main.ScreenPointToRay(Input.mousePosition);
        Debug.DrawRay(toray.origin, toray.direction * 100, Color.red);
        RaycastHit torayHit;
        if(Input.GetKey(KeyCode.Escape))
        {
            serectcansel();
            
        }

        if (Input.GetMouseButtonDown(1))//右クリックキャンセル
        {
            firstPointSet = false;
            magunets = new Magunets(0, 0, 0, 0, 0, null, null,null);
            Destroy(setingGameObject);
            setingGameObject = null;
            cursorPrefab.SetActive(false);
            serectcansel();
        }
        if (Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.LeftControl))
        {
            cantinuousinstantiate = true;
        }
        else
        {
            cantinuousinstantiate = false;
        }
        if(Input.GetMouseButtonDown(0))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit))
            {
                if (PlayerControler.Playing == false)
                {
                    if (!firstPointSet)
                    {
                        if (hit.transform.tag != "Notouch")
                        {
                            firstPoint = hit.point;
                            firstPointSet = true;
                            if (magunets.power != 0)
                            {
                                settingobj();
                            }
                        }
                    }
                    else
                    {
                        if (hit.transform.tag != "Notouch")
                        {
                            secondPoint = hit.point;
                            if(setingGameObject.GetComponent<maguneto2>().overlapping == false)
                            {
                                CreateRectangle();
                            }
                            if (cantinuousinstantiate == true)
                            {
                                firstPointSet = false;
                            }
                            else
                            {
                                serectcansel();
                                Destroy(setingGameObject);
                                setingGameObject = null;
                            }
                        }
                    }
                }
            }
        }

        if (setingGameObject != null)//重量表示系
        {
            cursorPrefab.SetActive(true);
            if (Physics.Raycast(toray, out torayHit))
            {
                Vector3 center = (firstPoint + torayHit.point) / 2;
                center = new Vector3(center.x, center.y, 0.85f);
                float distance = Vector3.Distance(firstPoint, torayHit.point);
                float angle = Mathf.Atan2(torayHit.point.y - firstPoint.y, torayHit.point.x - firstPoint.x) * Mathf.Rad2Deg;
                setingGameObject.transform.position = center;
                setingGameObject.transform.rotation = Quaternion.Euler(0, 0, angle);
                setingGameObject.transform.localScale = new Vector3(distance, setingGameObject.transform.localScale.y, setingGameObject.transform.localScale.z);
                kariweightText.text =  (distance * setingGameObject.transform.localScale.y * 5 * (magunets.power / 47.75f)).ToString("F2") + "kg";
            }
        }
    }
    void CreateRectangle()//生成関連
    {
        GameButtonManeger.CanselButtons();
        Vector3 center = (firstPoint + secondPoint) / 2;
        center = new Vector3(center.x, center.y, 0.85f);
        float distance = Vector3.Distance(firstPoint, secondPoint);
        float angle = Mathf.Atan2(secondPoint.y - firstPoint.y, secondPoint.x - firstPoint.x) * Mathf.Rad2Deg;
        if (PlayerControler.MaxWeight * 1.5f >=
            PlayerControler.weights + distance * magunets.MagunetPrefab.transform.localScale.y)
        {
                GameObject rectangle = Instantiate(magunets.MagunetPrefab, center, Quaternion.Euler(0, 0, angle));
                rectangle.transform.localScale = new Vector3(distance, magunets.MagunetPrefab.transform.localScale.y, magunets.MagunetPrefab.transform.localScale.z); // Adjust the scale as needed
                maguneto2 maguneto2 = rectangle.GetComponent<maguneto2>();
                Rigidbody rb = rectangle.GetComponent<Rigidbody>();
                rectangle.GetComponent<Renderer>().material = magunets.magunetMaterial;
                maguneto2.CanDestroy = true;
                maguneto2.power = magunets.power;
                rb.mass = magunets.mass;
                rb.angularDrag = magunets.angularDrag;
                rb.drag = magunets.drag;
                if (magunets.arondPower != 0)
                {
                    rectangle.GetComponent<barmagnet>().power = magunets.arondPower;
                }

                if (cantinuousinstantiate == false)
                {
                    
                }
        }
    }

    public void Onnomal()//ノーマル選択
    {
        serectcansel(); 
        magunets = new Magunets(47.75f,0,1,1.5f,0.5f, nomalmagumetoMaterial, nomalmagumeto, Claernomal);
        isnomal = true;
        isarund = false;
        firstPointSet = false;
        setdouble = false;
    }
    public void Onarund()//全体版選択
    {
        serectcansel();
        magunets = new Magunets(47.75f, 7.5f, 1, 1.5f, 0.5f, arundmagumetoMaterial, arundmagumeto, Cleararund);
        isnomal = false;
        isarund = true;
        firstPointSet = false;
        setdouble = false;
    }

    public void doublepowernomal()
    {
        serectcansel();
        magunets = new Magunets(95.5f, 0, 1, 1.5f, 0.5f, nomalmagumetoMaterial2, nomalmagumeto, Clearnomal2);
        setdouble = true;
        isnomal = true;
        isarund = false;
        firstPointSet = false;
    }
    public void doublepowerarund()
    {
        serectcansel();
        magunets = new Magunets(95.5f, 15f, 1, 1.5f, 0.5f, arundmagumetoMaterial2, arundmagumeto, Cleararund2);
        setdouble = true;
        isnomal = false;
        isarund = true;
        firstPointSet = false;
    }

    public void settingobj()
    {
        setingGameObject = Instantiate(magunets.MagunetPrefab, firstPoint, Quaternion.identity);
        BoxCollider setingbox = setingGameObject.GetComponent<BoxCollider>();
        setingbox.isTrigger = true;
        setingbox.enabled = true;
        setingGameObject.GetComponent<MeshRenderer>().material = magunets.ClearMaterial;
    }
    public void serectcansel()
    {
        magunets = new Magunets(0, 0, 0, 0, 0, null, null,null);
        GameButtonManeger.CanselButtons();
        isnomal = false;
        isarund = false;
        firstPoint = Vector3.zero;
        secondPoint = Vector3.zero;
        firstPointSet = false;
        setdouble = false;
        Destroy(setingGameObject);
        setingGameObject = null;
        cursorPrefab.SetActive(false);
    }
}
