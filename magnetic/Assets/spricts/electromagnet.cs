using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class electromagnet : MonoBehaviour
{
    // Start is called before the first frame update
    private CapsuleCollider capsule;
    void Start()
    {
        capsule = this.gameObject.GetComponent<CapsuleCollider>();
        capsule.enabled = false;
    }

    // Update is called once per frame
    void Update()
    {
        if (PlayerControler.electromagnetic == true)
        {
            capsule.enabled = true;
        }
        else
        {
            capsule.enabled = false;
        }
    }
}
