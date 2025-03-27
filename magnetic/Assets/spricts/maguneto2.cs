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
    Vector3 originalPosition;
    Vector3 originalRotation;
    bool hasreset = false;
    bool hasrecodeposition = false;
    public bool overlapping = false;

    private BoxCollider kabeCollider;
    BoxCollider thisCollider;

    public GameObject Player;
    PlayerControler PlayerControler;
    // Start is called before the first frame update
    void Start()
    {
        originalPosition = transform.position;
        originalRotation = transform.eulerAngles;
        rb = gameObject.GetComponent<Rigidbody>();
        rb.useGravity = false;
        //このオブジェクトの体積を計算して、その値をPlayerControlerのweightsに加算する 
        thisCollider = gameObject.GetComponent<BoxCollider>();
        rb.SetDensity(1f);
        rb.SetDensity(1f);
        float volume = rb.mass;
        PlayerControler = Player.GetComponent<PlayerControler>();
        PlayerControler.weights += volume * 5;
        print(volume);
        Debug.Log($"Volume: {volume}, Density: {rb.mass / thisCollider.bounds.size.magnitude}");
        print(rb.mass);
    }

    // Update is called once per frame
    void FixedUpdate()
    {
        if(PlayerControler.Playing == true)
        {
            if(hasrecodeposition == false)
            {
                originalPosition = transform.position;
                originalRotation = transform.eulerAngles;
                hasrecodeposition = true;
            }
            rb.useGravity = true;
            hasreset = false;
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
        else
        {
            rb.useGravity = false;
            rb.velocity = Vector3.zero;
            if(hasreset == false)
            {
                transform.position = originalPosition;
                transform.eulerAngles = originalRotation;
                hasreset = true;
                hasrecodeposition = false;
            }
        }
    }
    private void OnTriggerStay(Collider other)
    {
        overlapping = true;
    }
    private void OnTriggerExit(Collider other)
    {
        overlapping = false;
    }
}
