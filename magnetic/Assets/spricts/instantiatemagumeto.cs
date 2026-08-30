using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;

public class instantiatemagumeto : MonoBehaviour
{
    private Vector3 firstPoint;
    private Vector3 secondPoint;
    private bool firstPointSet = false;
    [Header("マグネットプレハブ")]
    public GameObject nomalmagumeto;
    public GameObject arundmagumeto;
    public GameObject Electromagnet;
    bool cantinuousinstantiate = false;
    bool setingpoint = false;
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
    public static Magunets magunets = new Magunets(0, 0, 0, 0, 0, null, null,null);
    // Start is called before the first frame update
    void Start()
    {
        cursorPrefab.SetActive(false);
    }

    // Update is called once per frame
    void Update()
    {
        if (UIInputFocusGuard.IsTextInputFocused)
        {
            return;
        }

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
                rb.angularDamping = magunets.angularDrag;
                rb.linearDamping = magunets.drag;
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
        firstPointSet = false;
    }
    public void Onarund()//全体版選択
    {
        serectcansel();
        magunets = new Magunets(47.75f, 7.5f, 1, 1.5f, 0.5f, arundmagumetoMaterial, arundmagumeto, Cleararund);
        firstPointSet = false;
    }

    public void doublepowernomal()
    {
        serectcansel();
        magunets = new Magunets(95.5f, 0, 1, 1.5f, 0.5f, nomalmagumetoMaterial2, nomalmagumeto, Clearnomal2);
        firstPointSet = false;
    }
    public void doublepowerarund()
    {
        serectcansel();
        magunets = new Magunets(95.5f, 15f, 1, 1.5f, 0.5f, arundmagumetoMaterial2, arundmagumeto, Cleararund2);
        firstPointSet = false;
    }

    public void selectmagunet()
    {
        serectcansel();
        GameObject OnButton = EventSystem.current.currentSelectedGameObject;   
        if (OnButton.name == "nomal1")
        {
            magunets = new Magunets(47.75f,0,magunets.drag,magunets.mass,magunets.angularDrag, nomalmagumetoMaterial, nomalmagumeto, Claernomal);
        }
        else if (OnButton.name == "nomal2")
        {
            magunets = new Magunets(95.5f, 0,magunets.drag,magunets.mass,magunets.angularDrag, nomalmagumetoMaterial2, nomalmagumeto, Clearnomal2);
        }
        else if (OnButton.name == "around")
        {
            magunets = new Magunets(47.75f, 7.5f,magunets.drag,magunets.mass,magunets.angularDrag, arundmagumetoMaterial, arundmagumeto, Cleararund);
        }
        else if (OnButton.name == "around2")
        {
            magunets = new Magunets(95.5f, 15f, magunets.drag,magunets.mass,magunets.angularDrag, arundmagumetoMaterial2, arundmagumeto, Cleararund2);
        }
        else if (OnButton.name == "electronic1")
        {
            magunets = new Magunets(55.45f, 7.5f,magunets.drag,magunets.mass,magunets.angularDrag, Electrom1, Electromagnet,Cleare_Electrom1);
        }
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
        firstPoint = Vector3.zero;
        secondPoint = Vector3.zero;
        firstPointSet = false;
        Destroy(setingGameObject);
        setingGameObject = null;
        cursorPrefab.SetActive(false);
    }
}
