using System;
using System.Collections;
using System.Collections.Generic;
using Microsoft.Unity.VisualStudio.Editor;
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
    void Start()
    {
        goalCount = 0;
        MaxBalls = balls.transform.childCount;
        countdownText.text = null;
        resultUI.SetActive(false);
        camerafilm.SetActive(false);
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
                countdownText.text = null;
                resultUI.SetActive(true);
                camerafilm.SetActive(true);
                Time.timeScale = 0;
                float weight = PlayerControler.weights;
                float maxWeight = PlayerControler.MaxWeight;
                if (weight < maxWeight / 2)
                {
                    for(int i = 0; i < MaxBalls; i++)
                    {
                        hosiImages[i].GetComponent<UnityEngine.UI.Image>().sprite = hoshiImageiitro;
                    }
                }
                else if(weight < maxWeight * 0.75f)
                {
                    for(int i = 0; i < MaxBalls - 1; i++)
                    {
                        hosiImages[i].GetComponent<UnityEngine.UI.Image>().sprite = hoshiImageiitro;
                    }
                }
                else if (weight < maxWeight)
                {
                    hosiImages[0].GetComponent<UnityEngine.UI.Image>().sprite = hoshiImageiitro;
                }
                else
                {
                    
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
            if (Input.GetKey(KeyCode.R))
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
        goalCountText.text = goalCount.ToString() + "/" + MaxBalls.ToString();
    }
    
}
