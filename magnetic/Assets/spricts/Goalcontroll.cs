using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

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
                //ゴールに関する処理
            }
        }
        else
        {
            countdown = 3f;
            countdownText.text = null;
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
}
