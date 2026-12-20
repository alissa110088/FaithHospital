using System.Collections;
using UnityEngine;

public class PauseButton : MonoBehaviour
{
    private Animator animator;
    private void Awake()
    {
        animator = GetComponent<Animator>();
    }
    public void OnClick()
    {
        SoundManager.Instance.PlayRandomSFX(SoundManager.Instance.Ui_Click);
        StartCoroutine(WaitButton());
    }

    private IEnumerator WaitButton()
    {
        animator.SetTrigger("PauseClicked");
        yield return new WaitForSeconds(0.3f);
        GameManager.Instance.LoadMenuePause();
    }
}
