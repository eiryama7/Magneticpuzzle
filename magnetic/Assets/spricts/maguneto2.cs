using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class maguneto2 : MonoBehaviour
{
    [SerializeField] private Transform pint1;
    [SerializeField] private Transform pint2;

    private Rigidbody rb;
    public Vector3 localForceDirection = Vector3.forward;

    [SerializeField] public float power;
    // Start is called before the first frame update
    void Start()
    {
        rb = gameObject.GetComponent<Rigidbody>();
        print(MathF.Sin(45));
    }

    // Update is called once per frame
    void FixedUpdate()
    {

        Vector3 Vpoint1 = pint1.position;
        Vector3 Vpoint2 = pint2.position;
        Vector3 worldForceDirection = transform.TransformDirection(localForceDirection);
        float anglu = this.transform.localEulerAngles.x;
            if(anglu > 180 )
            {
                anglu = anglu - 360;
            }
        if(anglu <= 30f && anglu >= -30f)
        {
            Vector3 force1;
            Vector3 force2;
            if (pint1.transform.position.z > 0 )//壁はワールド座標Xを1.5にして磁石の反応範囲は0から1.5の間にする
            { 
                force1 = worldForceDirection * power * pint1.transform.position.z;
                rb.AddForceAtPosition(force1, Vpoint1, ForceMode.Force);
            }
            if (pint2.transform.position.z > 0)
            {
                force2 = worldForceDirection * power * pint2.transform.position.z;
                rb.AddForceAtPosition(force2, Vpoint2, ForceMode.Force);
            }
        }
    }
}
