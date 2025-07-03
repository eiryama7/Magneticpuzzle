using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class barmagnet : MonoBehaviour
{
    private CapsuleCollider cc;
    public float power = 7.5f;
    // Start is called before the first frame update
    void Start()
    {
        cc = gameObject.GetComponent<CapsuleCollider>();
        cc.isTrigger = true;
        cc.enabled = false;
    }

    // Update is called once per frame
    void Update()
    {
        if (this.gameObject.GetComponent<electromagnet>() == null)
        {
            if(PlayerControler.Playing == true)
            {
                cc.enabled = true;
            }
            else
            {
                cc.enabled = false;
            }
        }
    }
    private void OnTriggerStay(Collider other)
    {
            if (other.attachedRigidbody != null && other.gameObject.tag == "Fe")
            {
                Vector3 forceDirection = transform.position - other.transform.position;
                float distance = forceDirection.magnitude;
                forceDirection.Normalize();
                float forceMagnitude = power * 1 / (distance * distance);
                other.attachedRigidbody.AddForce(forceDirection * forceMagnitude);
            }
    }
}
