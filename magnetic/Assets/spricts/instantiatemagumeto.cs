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
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        if(Input.GetKey(KeyCode.Escape))
        {
            isnomal = false;
            isarund = false;
            firstPoint = Vector3.zero;
            secondPoint = Vector3.zero;
            firstPointSet = false;
        }
        if(Input.GetKeyDown(KeyCode.P))
        {
            Onnomal();
        }
        if(Input.GetMouseButtonDown(0))
        {
            Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit))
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
                        firstPointSet = false;
                    }
                }
            }
        }
    }
    void CreateRectangle()
    {
        Vector3 center = (firstPoint + secondPoint) / 2;
        center = new Vector3(center.x, center.y, 0.85f);
        float distance = Vector3.Distance(firstPoint, secondPoint);
        float angle = Mathf.Atan2(secondPoint.y - firstPoint.y, secondPoint.x - firstPoint.x) * Mathf.Rad2Deg;
        if(isnomal == true)
        {
            GameObject rectangle = Instantiate(nomalmagumeto, center, Quaternion.Euler(0, 0, angle));
            rectangle.transform.localScale = new Vector3(distance, 0.3f, 1); // Adjust the scale as needed
        }
        if(isarund == true)
        {
            GameObject rectangle = Instantiate(arundmagumeto, center, Quaternion.Euler(0, 0, angle));
            rectangle.transform.localScale = new Vector3(distance, 0.3f, 1); // Adjust the scale as needed
        }
    }

    public void Onnomal()
    {
        isnomal = true;
        isarund = false;
        firstPoint = Vector3.zero;
        secondPoint = Vector3.zero;
    }
    public void Onarund()
    {
        isnomal = false;
        isarund = true;
        firstPoint = Vector3.zero;
        secondPoint = Vector3.zero;
    }
}
