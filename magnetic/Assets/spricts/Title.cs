using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Title : MonoBehaviour
{
    [SerializeField] private GameObject MainMenu;
    [SerializeField] private GameObject StageSelect;
    [SerializeField] private string[] StageNames;

// Start is called before the first frame update
    void Start()
    {
        print(StageNames[0]);
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void Gamestart()
    {
        SceneManager.LoadScene("1-1");
    }
    public void Stageselect()
    {
        MainMenu.SetActive(false);
        StageSelect.SetActive(true);
    }
    public void ToMainMenu()
    {
        MainMenu.SetActive(true);
        StageSelect.SetActive(false);
    }
}
