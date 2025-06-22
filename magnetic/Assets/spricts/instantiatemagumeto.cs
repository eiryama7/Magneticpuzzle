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
    [Header("オブジェクトカラー")] 
    [SerializeField] private Material Claernomal;
    [SerializeField] private Material Cleararund;
    [SerializeField] private Material Clearnomal2;
    [SerializeField] private Material Cleararund2;
    [Header("UI")]
    [SerializeField] Canvas canvas;
    [SerializeField] RectTransform canvasTransform;
    [SerializeField] RectTransform cursorTransform;
    [SerializeField] GameObject cursorPrefab;
    [SerializeField] TextMeshProUGUI kariweightText;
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

        if (Input.GetMouseButtonDown(1))
        {
            firstPointSet = false;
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
                            if (isnomal == false && isarund == false)
                            {
                                
                            }
                            else
                            {
                                if (isnomal == true)
                                {
                                    if (setdouble == true)
                                    {
                                        setingGameObject = Instantiate(nomalmagumeto, firstPoint, Quaternion.identity);
                                        setingGameObject.GetComponent<MeshRenderer>().material = Clearnomal2;
                                    }
                                    else
                                    {
                                        setingGameObject = Instantiate(nomalmagumeto, firstPoint, Quaternion.identity);
                                        setingGameObject.GetComponent<MeshRenderer>().material = Claernomal;
                                    }
                                }

                                if (isarund == true)
                                {
                                    if (setdouble == true)
                                    {
                                        setingGameObject = Instantiate(arundmagumeto, firstPoint, Quaternion.identity);
                                        setingGameObject.GetComponent<MeshRenderer>().material = Cleararund2;
                                    }
                                    else
                                    {
                                        setingGameObject = Instantiate(arundmagumeto, firstPoint, Quaternion.identity);
                                        setingGameObject.GetComponent<MeshRenderer>().material = Cleararund;
                                    }
                                }
                                setingGameObject.GetComponent<BoxCollider>().enabled = false;
                            }
                        }
                    }
                    else
                    {
                        if (hit.transform.tag != "Notouch")
                        {
                            secondPoint = hit.point;
                            CreateRectangle();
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

        if (setingGameObject != null)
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
                if (isnomal)
                {
                    setingGameObject.transform.localScale = new Vector3(distance, 0.3f, 1);
                    if (setdouble == false)
                    {
                        kariweightText.text = (distance * nomalmagumeto.transform.localScale.y * 5).ToString("F2") + "kg";
                    }
                    else
                    {
                        kariweightText.text = (distance * nomalmagumeto.transform.localScale.y * 10).ToString("F2") + "kg";
                    }
                }
                else
                {
                    setingGameObject.transform.localScale = new Vector3(distance, 0.6f, 1);
                    if (setdouble == false)
                    {
                        kariweightText.text = (distance * arundmagumeto.transform.localScale.y * 5).ToString("F2") + "kg";
                    }
                    else
                    {
                        kariweightText.text = (distance * arundmagumeto.transform.localScale.y * 10).ToString("F2") + "kg";
                    }
                }
                // Adjust the scale as needed
            }
        }
    }
    void CreateRectangle()//生成関連
    {
        Vector3 center = (firstPoint + secondPoint) / 2;
        center = new Vector3(center.x, center.y, 0.85f);
        float distance = Vector3.Distance(firstPoint, secondPoint);
        float angle = Mathf.Atan2(secondPoint.y - firstPoint.y, secondPoint.x - firstPoint.x) * Mathf.Rad2Deg; ;
        if(isnomal == true)
        {
            float PLweight = PlayerControler.weights;
            if (PlayerControler.MaxWeight * 1.5f <=
                PLweight + distance * nomalmagumeto.transform.localScale.y)
            {

                
            }
            else
            {
                GameObject rectangle = Instantiate(nomalmagumeto, center, Quaternion.Euler(0, 0, angle));
                rectangle.transform.localScale = new Vector3(distance, 0.3f, 1); // Adjust the scale as needed
                maguneto2 maguneto2 = rectangle.GetComponent<maguneto2>();
                maguneto2.CanDestroy = true;
                if (setdouble == true)
                {
                    maguneto2.power = maguneto2.power * 2;
                    rectangle.GetComponent<Renderer>().material = nomal_2material;
                }
            }
        }
        if(isarund == true)
        {
            float PLweight = PlayerControler.weights;
            if (PlayerControler.MaxWeight * 1.5f <=
                PLweight + distance * arundmagumeto.transform.localScale.y)
            {
                
            }
            else
            {
                GameObject rectangle = Instantiate(arundmagumeto, center, Quaternion.Euler(0, 0, angle));
                rectangle.transform.localScale = new Vector3(distance, 0.6f, 1); // Adjust the scale as needed
                maguneto2 maguneto2 = rectangle.GetComponent<maguneto2>();
                maguneto2.CanDestroy = true;
                if (setdouble == true)
                {
                    maguneto2.power = maguneto2.power * 2;
                    rectangle.GetComponent<barmagnet>().power *= 2;
                    rectangle.gameObject.GetComponent<Renderer>().material = around_2material;
                }

            }
        }
    }

    public void Onnomal()//ノーマル選択
    {
        serectcansel(); 
        isnomal = true;
        isarund = false;
        firstPointSet = false;
        setdouble = false;
        nomal_button.GetComponent<UnityEngine.UI.Image>().sprite = selectnormal;
        RectTransform rect = nomal_button.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(rect.anchorMin.x - UIdistance, rect.anchorMin.y);
        rect.anchorMax = new Vector2(rect.anchorMax.x + UIdistance, rect.anchorMax.y);
    }
    public void Onarund()//全体版選択
    {
        serectcansel();
        isnomal = false;
        isarund = true;
        firstPointSet = false;
        setdouble = false;
        around_button.GetComponent<UnityEngine.UI.Image>().sprite = selectarund;
        RectTransform rect = around_button.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(rect.anchorMin.x - UIdistance, rect.anchorMin.y - UIdistance * 0.33f);
        rect.anchorMax = new Vector2(rect.anchorMax.x + UIdistance, rect.anchorMax.y + UIdistance * 0.33f);
    }

    public void doublepowernomal()
    {
        serectcansel();
        setdouble = true;
        isnomal = true;
        isarund = false;
        firstPointSet = false;
        nomal_button_2.GetComponent<UnityEngine.UI.Image>().sprite = selectnormal_2;
        RectTransform rect = nomal_button_2.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(rect.anchorMin.x - UIdistance, rect.anchorMin.y);
        rect.anchorMax = new Vector2(rect.anchorMax.x + UIdistance, rect.anchorMax.y);
    }
    public void doublepowerarund()
    {
        serectcansel();
        setdouble = true;
        isnomal = false;
        isarund = true;
        firstPointSet = false;
        around_button_2.GetComponent<UnityEngine.UI.Image>().sprite = selectarund_2;
        RectTransform rect = around_button_2.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(rect.anchorMin.x - UIdistance, rect.anchorMin.y - UIdistance * 0.33f);
        rect.anchorMax = new Vector2(rect.anchorMax.x + UIdistance, rect.anchorMax.y + UIdistance * 0.33f);
    }
    public void serectcansel()
    {
        if (isnomal == true)
        {
            if (setdouble == true)
            {
                nomal_button_2.GetComponent<UnityEngine.UI.Image>().sprite = nomal_button_2_sprite;
                RectTransform rect = nomal_button_2.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(rect.anchorMin.x + UIdistance, rect.anchorMin.y);
                rect.anchorMax = new Vector2(rect.anchorMax.x - UIdistance, rect.anchorMax.y);
            }
            else
            {
                nomal_button.GetComponent<UnityEngine.UI.Image>().sprite = nomal_button_sprite;
                RectTransform rect = nomal_button.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(rect.anchorMin.x + UIdistance, rect.anchorMin.y);
                rect.anchorMax = new Vector2(rect.anchorMax.x - UIdistance, rect.anchorMax.y);
            }
        }
        if (isarund == true)
        {
            if (setdouble == true)
            {
                around_button_2.GetComponent<UnityEngine.UI.Image>().sprite = arund_button_2_sprite;
                RectTransform rect = around_button_2.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(rect.anchorMin.x + UIdistance, rect.anchorMin.y + UIdistance * 0.33f);
                rect.anchorMax = new Vector2(rect.anchorMax.x - UIdistance, rect.anchorMax.y - UIdistance * 0.33f);
            }
            else
            {
                around_button.GetComponent<UnityEngine.UI.Image>().sprite = arund_button_sprite;
                RectTransform rect = around_button.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(rect.anchorMin.x + UIdistance, rect.anchorMin.y + UIdistance * 0.33f);
                rect.anchorMax = new Vector2(rect.anchorMax.x - UIdistance, rect.anchorMax.y - UIdistance * 0.33f);
            }
        }
        isnomal = false;
        isarund = false;
        //firstPoint = Vector3.zero;
        secondPoint = Vector3.zero;
        firstPointSet = false;
        setdouble = false;
        Destroy(setingGameObject);
        setingGameObject = null;
        cursorPrefab.SetActive(false);
    }
}
