using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using Image = UnityEngine.UIElements.Image;
using UnityEngine.UI;

public class Goalcontroll : MonoBehaviour
{
    GameObject Goal;
    BoxCollider bc;
    public List<GameObject> goalList = new List<GameObject>();
    [SerializeField] TextMeshProUGUI goalCountText;
    private int goalCount;

    private int MaxBalls;

    [SerializeField] private GameObject balls;

    private float countdown = 3f;
    [SerializeField] TextMeshProUGUI countdownText;

    [SerializeField] private GameObject resultUI;
    [SerializeField] private GameObject camerafilm;
    [SerializeField] public Sprite hosiImage;
    [SerializeField] public Sprite hoshiImageiitro;
    [SerializeField] private GameObject[] hosiImages;
    // Start is called before the first frame update
    [SerializeField] int stagenunber;
    [SerializeField] TextMeshProUGUI stagenunberText;
    [SerializeField] GameObject rankingUI;
    bool isgoal = false;

    public static bool HasClearedCurrentStage { get; private set; }

    private void Awake()
    {
        HasClearedCurrentStage = false;
    }

    void Start()
    {
        goalCount = 0;
        MaxBalls = balls.transform.childCount;
        countdownText.text = null;
        resultUI.SetActive(false);
        camerafilm.SetActive(false);
        rankingUI.SetActive(false);
        stagenunberText.text = SceneManager.GetActiveScene().name;
    }

    // Update is called once per frame
    void Update()
    {
        goalCountText.text = goalCount.ToString() + "/" + MaxBalls.ToString();
        if (goalCount == MaxBalls)
        {
            countdown -= Time.deltaTime;
            countdownText.text = countdown.ToString("F1");
            if (countdown <= 0)
            {
                if (isgoal == false)
                {
                    resultUI.SetActive(true);
                    isgoal = true;
                    HasClearedCurrentStage = true;
                    if(Title.ClearCount < stagenunber)
                    {
                        Title.ClearCount = stagenunber;
                    }
                }
                countdownText.text = null;
                camerafilm.SetActive(true);
                Time.timeScale = 0;
                float weight = PlayerControler.weights;
                float maxWeight = PlayerControler.MaxWeight;
                print(weight + " " + maxWeight);
                if (weight < maxWeight / 2)
                {
                    print("星3" );
                    for(int i = 0; i < 3; i++)
                    {
                        hosiImages[i].GetComponent<UnityEngine.UI.Image>().sprite = hoshiImageiitro;
                    }
                }
                else if(weight < maxWeight * 0.75f)
                {
                    print("星2");
                    for(int i = 0; i < 2; i++)
                    {
                        hosiImages[i].GetComponent<UnityEngine.UI.Image>().sprite = hoshiImageiitro;
                    }
                }
                else if (weight < maxWeight)
                {
                    print("星1");
                    hosiImages[0].GetComponent<UnityEngine.UI.Image>().sprite = hoshiImageiitro;
                }
                else
                {
                    print("星0");
                }
                //ゴールに関する処理
            }
        }
        else
        {
            countdown = 3f;
            countdownText.text = null;
        }

        //if (PlayerControler.Playing == true)
        {
            //Rキーを押した時に実行
            if (!UIInputFocusGuard.IsTextInputFocused && Input.GetKey(KeyCode.R))
            {
                restart();
            }
                
        }
    }
    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.tag == "Fe" || other.gameObject.tag == "beachball" || other.gameObject.tag == "Superball")
        {
            if(!goalList.Contains(other.gameObject))
            {
                goalList.Add(other.gameObject);
            }
        }
    }
    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject.tag == "Fe" || other.gameObject.tag == "beachball" || other.gameObject.tag == "Superball")
        {
            if (goalList.Contains(other.gameObject))
            {
                goalList.Remove(other.gameObject);
            }
        }
    }

    private void OnTriggerStay(Collider other)
    {
        goalCount = goalList.Count;
        Debug.Log(goalCount);
    }
    public void RestartGame()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        countdown = 3f;
    }

    public void Gotitle()
    {
        Time.timeScale = 1;
        countdown = 3f;
        SceneManager.LoadScene("Title");
    }

    public void restart()
    {
        Time.timeScale = 1;
        countdown = 3f;
        goalCount = 0;
        isgoal = false;
        HasClearedCurrentStage = false;
        goalCountText.text = goalCount.ToString() + "/" + MaxBalls.ToString();
    }
    public void nextstage()
    {
        Time.timeScale = 1;
        countdown = 3f;
        if (stagenunber != 6)
        {
            SceneManager.LoadScene("1-" + (stagenunber + 1).ToString());
        }
        else
        {
            Gotitle();
        }
    }
    public void ranking()
    {
        rankingUI.SetActive(true);
        resultUI.SetActive(false);
    }

    public void result()
    {
        rankingUI.SetActive(false);
        resultUI.SetActive(true);
    }
}
