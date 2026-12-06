using UnityEngine;

public class PauseButton : MonoBehaviour
{
    public void OnClick()
    {
        GameManager.Instance.LoadMenuePause();
    }
}
