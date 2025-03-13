using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class balls : MonoBehaviour
{
    private Rigidbody rb;
    Vector3 originalPosition;
    Vector3 originalRotation;
    bool hasreset = false;
    // Start is called before the first frame update
    void Start()
    {
        originalPosition = transform.position;
        originalRotation = transform.eulerAngles;
        rb = gameObject.GetComponent<Rigidbody>();
        rb.useGravity = false;
    }

    // Update is called once per frame
    void Update()
    {
        if (PlayerControler.Playing == true)
        {
            rb.useGravity = true;
            hasreset = false;
        }
        else
        {
            rb.useGravity = false;
            rb.velocity = Vector3.zero;
            if(hasreset == false)
            {
                transform.position = originalPosition;
                transform.eulerAngles = originalRotation;
                hasreset = true;
            }
        }
    }
}
