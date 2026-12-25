using UnityEngine;

public class EndGameReturn : MonoBehaviour
{
    public void OnReturn()
    {
        StartCoroutine(GameManager.Instance.LoadMainMenuScene());
    }
}
