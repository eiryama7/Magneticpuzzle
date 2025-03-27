using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Kabecontroll : MonoBehaviour
{
    BoxCollider bc;
    // Start is called before the first frame update
    void Start()
    {
        bc = gameObject.GetComponent<BoxCollider>();
        bc.isTrigger = true;
    }

    // Update is called once per frame
    void Update()
    {
        if(PlayerControler.Playing == true)
        {
            bc.isTrigger = false;
        }
        else
        {
            bc.isTrigger = true;
        }
    }
}
