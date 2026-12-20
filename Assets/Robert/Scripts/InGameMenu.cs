using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR.Haptics;
using UnityEngine.SceneManagement;

public class InGameMenu : MonoBehaviour
{
    public GameObject menuCanvas, SaveNotification;
    private InputAction escape;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        menuCanvas = GameObject.Find("Canvas");
        SaveNotification = GameObject.Find("Canvas/In-Game Menu/SavedNotification");
        menuCanvas.SetActive(false);
        SaveNotification.SetActive(false);
        escape = InputSystem.actions.FindAction("InGameMenu");
    }

    // Update is called once per frame
    void Update()
    {
        if (escape != null && escape.WasPressedThisFrame())
        {
            Time.timeScale = menuCanvas.activeSelf ? 1f : 0f;
            menuCanvas.SetActive(!menuCanvas.activeSelf);
        }
        
    }

    public void SaveGame()
    {
        PlayerPrefs.SetInt("SavedScene", SceneManager.GetActiveScene().buildIndex);
        PlayerPrefs.Save();
        StartCoroutine(Notify(SaveNotification, 1f));
        
    }
    public void Quit()
    {
        Application.Quit();
    }

    private IEnumerator Notify(GameObject label, float timeActiveFor)
    {
        label.SetActive(true);
        yield return new WaitForSecondsRealtime(timeActiveFor);
        label.SetActive(false);
    }
}
