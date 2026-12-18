using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class NewMonoBehaviourScript : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public void Playgame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
    }
    public void Playagain()
    {
        SceneManager.LoadScene(1);
    }

    public void Playlvlagain()
    {
        SceneManager.LoadScene(datamanaged.Instance.TransportValue);
    }

    public void Quitgame()
    {
        Application.Quit();
    }
}
