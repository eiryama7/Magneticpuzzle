using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;

public class PlayerControler : MonoBehaviour
{
    GameObject MoveingObject;

    private GameObject escoGameObject;
    float speed = 0.05f;
    BoxCollider boxCollider;
    [SerializeField] public static bool Playing = false;
    maguneto2 maguneto2;
    [SerializeField] float sensitiveMove = 200f;

    private Camera cam;
    
    public 　static float weights;

    [Header("ステージ重量設定")]
    [Tooltip("このステージの制限重量です。重量表示・星評価・磁石生成上限に使用されます。")]
    [SerializeField, Min(0.01f)] private float stageMaxWeight = 15f;

    public static float MaxWeight { get; private set; } = 15f;
    public TextMeshProUGUI weightText;
    [SerializeField] float sensitiveZoom = 2f;
    [SerializeField] private GameObject pauseMenu;
    public static bool electromagnetic = false;
    private void Awake()
    {
        weights = 0;
        MaxWeight = Mathf.Max(0.01f, stageMaxWeight);
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        stageMaxWeight = Mathf.Max(0.01f, stageMaxWeight);
    }
#endif

    // Start is called before the first frame update
    void Start()
    {
        Playing = false;
        MoveingObject = null;
        weightText.text = weights.ToString("F2") + "/ " + MaxWeight + "kg";
        cam = GetComponent<Camera>();
        pauseMenu.SetActive(false);
        Time.timeScale = 1;
        electromagnetic = false;
    }

    // Update is called once per frame
    void Update()
    {
        if (UIInputFocusGuard.IsTextInputFocused)
        {
            return;
        }

        print(weights);
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;
        if(Input.GetMouseButtonDown(0))
            if (Physics.Raycast(ray, out hit))
            {
                boxCollider = hit.collider.transform.root.gameObject.GetComponent<BoxCollider>();
                if(hit.collider.transform.root.gameObject.tag == "Maguneto" && Playing == false)
                {
                    if(MoveingObject != null && MoveingObject != hit.collider.gameObject)
                    {
                        if(MoveingObject.GetComponent<maguneto2>().overlapping == false)
                        {
                            MoveingObject.GetComponent<Outline1>().enabled = false;
                            MoveingObject.GetComponent<BoxCollider>().isTrigger = false;
                            MoveingObject = null;
                        }
                    }

                    if (MoveingObject == null || MoveingObject.GetComponent<maguneto2>().overlapping == false)
                    {
                        print("ok");
                        if (hit.collider.transform.root.gameObject.GetComponent<Outline1>() == null)
                        {
                            Outline1 outline1 = hit.collider.transform.root.gameObject.AddComponent<Outline1>();
                            outline1.OutlineWidth = 10;
                            outline1.OutlineColor = Color.red;
                            boxCollider.isTrigger = true;

                        }
                        else
                        {
                            hit.collider.transform.root.gameObject.GetComponent<Outline1>().enabled = true;
                            boxCollider.isTrigger = true;
                        }
                        MoveingObject = hit.collider.transform.root.gameObject;
                    }

                    Debug.DrawRay(ray.origin, ray.direction * 10, Color.red, 5);
                    
                }
                else
                {
                    if(hit.collider.transform.root.gameObject.tag != "Maguneto" && MoveingObject.GetComponent<maguneto2>().overlapping == false)
                    {
                        MoveingObject.GetComponent<Outline1>().enabled = false;
                        boxCollider = MoveingObject.GetComponent<BoxCollider>();
                        boxCollider.isTrigger = false;
                        MoveingObject = null;
                    }
                }
            }
        if(Input.GetKeyDown(KeyCode.Escape))
        {
            if(MoveingObject.gameObject.GetComponent<maguneto2>().overlapping == false)
            {
                MoveingObject.GetComponent<Outline1>().enabled = false;
                MoveingObject.GetComponent<BoxCollider>().isTrigger = false;
                MoveingObject = null;
            }
        }

        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (MoveingObject == null)
            {
                Starting();
            }
            else if(MoveingObject.gameObject.GetComponent<maguneto2>().overlapping == false)
            {
                MoveingObject.GetComponent<Outline1>().enabled = false;
                MoveingObject.GetComponent<BoxCollider>().isTrigger = false;
                MoveingObject = null;
                Stoping();
            }
        }
        if(Input.GetKeyDown(KeyCode.R))
        {
            Stoping();
        }

        if (Input.GetKeyDown(KeyCode.Backspace))
        {
            if(MoveingObject.GetComponent<maguneto2>().CanDestroy == true)
            {

                weights -= MoveingObject.transform.localScale.x * MoveingObject.transform.localScale.y * MoveingObject.transform.localScale.z * 5 * (MoveingObject.GetComponent<maguneto2>().power / 47.75f);
                Destroy(MoveingObject);
            }
        }

        if (MaxWeight / 2 >= weights)
        {
            weightText.text = weights.ToString("F2") + "/" + MaxWeight + "kg"; 
        }
        if(MaxWeight / 2 < weights)
        {
            weightText.text = "<color=#e9f50a>" + weights.ToString("F2") + "</color>" + "/" + MaxWeight + "kg</color>";
        }

        if (weights >= MaxWeight)
        {
            weightText.text = "<color=#ff0000>" + weights.ToString("F2") + "</color>" + "/" + MaxWeight + "kg</color>";
        }

        if (Input.GetKeyDown(KeyCode.P))
        {
            Buttonpause();
        }
        if(Input.GetKeyDown(KeyCode.E))
        {
            if (Playing == true)
            {
                poweronoff();
            }
        }
        cam.transform.localPosition += new Vector3(Input.GetAxis("Horizontal") * 0.05f, Input.GetAxis("Vertical") * 0.05f, 0.0f);
        // if(Physics.Raycast(ray, out hit))//カメラの移動（UI操作時は移動しない）「パフォーマンス的問題あれば修正」
        // {
        //     if (hit.collider.transform.tag != "Notouch")
        //     {
        //         if (Input.GetMouseButton(0))
        //         {
        //             Debug.Log("X" + Input.GetAxis("Mouse X") + "Y" + Input.GetAxis("Mouse Y"));
        //             float moveX = Input.GetAxis("Mouse X");
        //             float moveY = Input.GetAxis("Mouse Y");
        //             if (Mathf.Abs(moveX) >= 0.5f)
        //             {
        //                 moveX = Mathf.Sign(moveX) * 0.1f;
        //             }
        //             
        //             if(Mathf.Abs(moveY) >= 0.5f)
        //             { 
        //                 moveY = Mathf.Sign(moveY) * 0.1f;
        //             }
        //             moveX = moveX / Screen.width * 1920 * sensitiveMove *Time.deltaTime;
        //             moveY = moveY / Screen.height * 1080 * sensitiveMove *Time.deltaTime;
        //             cam.transform.localPosition -= new Vector3(moveX, moveY, 0.0f);
        //         }
        //         float moveZ = Input.GetAxis("Mouse ScrollWheel") * sensitiveZoom;
        //         cam.transform.position += cam.transform.forward * moveZ;
        //     }
        // }
    }
    private void FixedUpdate()
    {
        if (UIInputFocusGuard.IsTextInputFocused)
        {
            return;
        }

        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        RaycastHit hit;
        if(MoveingObject != null)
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
            if(Input.GetKey(KeyCode.Q))
            {
                MoveingObject.transform.rotation *= Quaternion.Euler(0, 0, speed * 15);
            }
            if (Input.GetKey(KeyCode.E))
            {
                MoveingObject.transform.rotation *= Quaternion.Euler(0, 0, -speed * 15);
            }
        }
        /*if(Physics.Raycast(ray, out hit))//カメラの移動（UI操作時は移動しない）「パフォーマンス的問題あれば修正」
        {
            if (hit.collider.transform.tag != "Notouch")
            {
                if (Input.GetMouseButton(0))
                {
                    float moveX = Input.GetAxis("Mouse X") * sensitiveMove *Time.deltaTime;
                    float moveY = Input.GetAxis("Mouse Y") * sensitiveMove *Time.deltaTime;
                    cam.transform.localPosition -= new Vector3(moveX, moveY, 0.0f);
                }
                float moveZ = Input.GetAxis("Mouse ScrollWheel") * sensitiveZoom;
                cam.transform.position += cam.transform.forward * moveZ;
            }
        }*/

    }

    void Starting()
    {
        Playing = true;
        electromagnetic = false;
    }
    void Stoping()
    {
        Playing = false;
    }
    public void Buttonstrat()
    {
        if (MoveingObject == null)
        {
            Starting();
        }
        else if(MoveingObject.gameObject.GetComponent<maguneto2>().overlapping == false)
        {
            MoveingObject.GetComponent<Outline1>().enabled = false;
            MoveingObject.GetComponent<BoxCollider>().isTrigger = false;
            MoveingObject = null;
            Stoping();
        }
    }
    public void Buttonstop()
    {
        Stoping();
    }
    public void Buttonpause()
    {
        Time.timeScale = 0;
        pauseMenu.SetActive(true);
    }
    public void Buttonresume()
    {
        Time.timeScale = 1;
        pauseMenu.SetActive(false);
    }
    public void poweronoff()
    {
        PlayerControler.electromagnetic = !PlayerControler.electromagnetic;
    }
}
