using System;
using UnityEngine;

public class datamanaged : MonoBehaviour
{
    private int transportvalue;
    public int TransportValue
    {
        get { return transportvalue; }
        set { transportvalue = value; }
    }
    public static datamanaged Instance;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
    }

}
