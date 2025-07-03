using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class electromagnet : MonoBehaviour
{
    // Start is called before the first frame update
    private CapsuleCollider capsule;
    static bool electromagnetic = false;
    void Start()
    {
        capsule = this.gameObject.GetComponent<CapsuleCollider>();
        capsule.enabled = false;
    }

    // Update is called once per frame
    void Update()
    {
        if (electromagnetic == true)
        {
            capsule.enabled = true;
        }
        else
        {
            capsule.enabled = false;
        }

        if (Input.GetKeyDown(KeyCode.O))
        {
           poweronoff(); 
        }
    }
    public void poweronoff()
    {
        electromagnetic = !electromagnetic;
    }
}
