using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

public class Title : MonoBehaviour
{
    [SerializeField] private GameObject MainMenu;
    [SerializeField] private GameObject StageSelect;
    [SerializeField] private string[] StageNames;
    [SerializeField] private EventSystem eventSystem;
    [SerializeField] private GameObject[] StageButtons;
    [SerializeField] static public int ClearCount　= 0;
// Start is called before the first frame update
    void Start()
    {
        for (int i = 0; i <= ClearCount; i++)
        {
            StageButtons[i].GetComponent<UnityEngine.UI.Button>().interactable = true;
        }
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
    public void StageSelectButton(GameObject clickedButton)
    {
        var StageID = (eventSystem.currentSelectedGameObject.name);
        SceneManager.LoadScene(StageNames[Int32.TryParse(StageID, out int result) ? result : 0]);
    }
}
