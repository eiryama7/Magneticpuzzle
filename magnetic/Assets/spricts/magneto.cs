using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class magneto : MonoBehaviour
{
    private bool SkyokuON = false;
    // Start is called before the first frame update
    void Start()
    {
        SkyokuON = true;
    }

    // Update is called once per frame
    void Update()
    {
        if (UIInputFocusGuard.IsTextInputFocused)
        {
            return;
        }

        if (Input.GetKey(KeyCode.S))
        {
            SkyokuON = true;
        }

        if (Input.GetKey(KeyCode.N))
        {
            SkyokuON = false;
        }
    }

    private void OnTriggerStay(Collider other)
    {
        Rigidbody rb = other.GetComponent<Rigidbody>();
        //print(other.name);
        if(rb != null)
        {
            if(other.gameObject.tag == "Maguneto")
            {
                Vector3 direction = (other.transform.position - transform.position).normalized;
                rb.AddForce(-direction * 5 , ForceMode.Force);
                if(Input.GetKey(KeyCode.S))
                {
                    rb.AddForce(direction * 100000, ForceMode.Force);
                }
            }
        }

    }
}
