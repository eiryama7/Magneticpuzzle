using UnityEngine;
using UnityEngine.SceneManagement;


public class ScreenshotTaker : MonoBehaviour
{
    int counter = 0;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.O)) // Pキーで撮影
        {
            string filename = $"screenshot_{counter}_{SceneManager.GetActiveScene().name}.png";
            ScreenCapture.CaptureScreenshot(filename);
            Debug.Log("Screenshot saved: " + filename);
            counter++;
        }
    }
}
