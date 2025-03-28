using System.Collections;
using System.Collections.Generic;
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
    [SerializeField] Material around_2material;
    [SerializeField] Material nomal_2material;
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if(Input.GetKey(KeyCode.Escape))
        {
            serectcansel();
        }
        if(Input.GetKeyDown(KeyCode.P))
        {
            Onnomal();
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
                            }
                        }
                    }
                }
            }
        }
    }
    void CreateRectangle()//生成関連
    {
        Vector3 center = (firstPoint + secondPoint) / 2;
        center = new Vector3(center.x, center.y, 0.85f);
        float distance = Vector3.Distance(firstPoint, secondPoint);
        float angle = Mathf.Atan2(secondPoint.y - firstPoint.y, secondPoint.x - firstPoint.x) * Mathf.Rad2Deg;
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
        isnomal = true;
        isarund = false;
        firstPoint = Vector3.zero;
        secondPoint = Vector3.zero;
        firstPointSet = false;
        setdouble = false;
    }
    public void Onarund()//全体版選択
    {
        isnomal = false;
        isarund = true;
        firstPoint = Vector3.zero;
        secondPoint = Vector3.zero;
        firstPointSet = false;
        setdouble = false;
    }

    public void doublepowernomal()
    {
        setdouble = true;
        isnomal = true;
        isarund = false;
        firstPoint = Vector3.zero;
        secondPoint = Vector3.zero;
        firstPointSet = false;
    }
    public void doublepowerarund()
    {
        setdouble = true;
        isnomal = false;
        isarund = true;
        firstPoint = Vector3.zero;
        secondPoint = Vector3.zero;
        firstPointSet = false;
    }
    public void serectcansel()
    {
        isnomal = false;
        isarund = false;
        firstPoint = Vector3.zero;
        secondPoint = Vector3.zero;
        firstPointSet = false;
        setdouble = false;
    }
}
