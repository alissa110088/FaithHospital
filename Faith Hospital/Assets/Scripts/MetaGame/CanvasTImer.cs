using System;
using UnityEngine;

public class CanvasTImer : MonoBehaviour
{
    public static CanvasTImer instance;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject); 
        }
    }

   public void DestroyTimer()
    {
        Destroy(gameObject);
    }
}