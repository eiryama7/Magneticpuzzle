using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class balls : MonoBehaviour
{
    private Rigidbody rb;
    Vector3 originalPosition;
    Vector3 originalRotation;
    bool hasreset = false;

    private beachball _beachball;
    // Start is called before the first frame update
    void Start()
    {
        originalPosition = transform.position;
        originalRotation = transform.eulerAngles;
        rb = gameObject.GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.freezeRotation = true;
        if (this.gameObject.tag == "beachball")
        {
            _beachball = gameObject.GetComponent<beachball>();
            _beachball.localGravity = new Vector3(0, 0, 0);
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (PlayerControler.Playing == true)
        {
            rb.useGravity = true;
            hasreset = false;
            if (_beachball != null)
            {
                _beachball.localGravity = new Vector3(0, -5.5f, 0);
            }
            rb.freezeRotation = false;
        }
        else
        {
            rb.useGravity = false;
            rb.freezeRotation = true;
            if (_beachball != null)
            {
                _beachball.localGravity = new Vector3(0, 0, 0);
            }
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            if(hasreset == false)
            {
                transform.position = originalPosition;
                transform.eulerAngles = originalRotation;
                hasreset = true;
            }
        }
    }
}
