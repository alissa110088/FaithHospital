using DG.Tweening;
using UnityEngine;

public class ToolsOpening : MonoBehaviour
{
    [SerializeField] private GameObject marker;
    private bool isOpen;
    private Vector3 originalPos;
    private Vector3 targetPos;

    private void Start()
    {
        originalPos = transform.position;
        targetPos = originalPos + new Vector3(1127, 0, 0);
    }

    public void Open()
    {
        if (isOpen)
        {
            isOpen = false;
            transform.DOMove(originalPos, 0.4f);
        }
        else
        {
            isOpen = true;
            transform.DOMove(marker.transform.position, 0.4f);
        }
    }
}
