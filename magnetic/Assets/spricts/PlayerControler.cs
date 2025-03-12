using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerControler : MonoBehaviour
{
    GameObject MoveingObject;

    private GameObject escoGameObject;
    float speed = 0.05f;
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;
        if(Input.GetMouseButtonDown(0))
            if (Physics.Raycast(ray, out hit))
            {
                if(MoveingObject != null && MoveingObject != hit.collider.gameObject)
                {
                    MoveingObject.GetComponent<Outline1>().enabled = false;
                    MoveingObject = null;
                }
                if(hit.collider.transform.root.gameObject.GetComponent<Outline1>() == null)
                {
                    Outline1 outline1 = hit.collider.transform.root.gameObject.AddComponent<Outline1>();
                    outline1.OutlineWidth = 10;
                    outline1.OutlineColor = Color.red;
                }
                else
                {
                    hit.collider.transform.root.gameObject.GetComponent<Outline1>().enabled = true;
                }
                Debug.DrawRay(ray.origin, ray.direction * 10, Color.red, 5);
                MoveingObject = hit.collider.transform.root.gameObject;
            }
        if(Input.GetKeyDown(KeyCode.Escape))
        {
            MoveingObject.GetComponent<Outline1>().enabled = false;
            MoveingObject = null;
        }
    }

    private void FixedUpdate()
    {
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
    }
}
