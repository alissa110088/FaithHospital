using System;
using UnityEngine;

public class SwipeAffliction : MonoBehaviour
{
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private GameObject _affliction;
    
    [HideInInspector] public FailedInputFeedback failedInputFeedback;

    private void OnEnable()
    {
        _affliction = gameObject;
        _canvasGroup.alpha = 1;
    }

    private void Start()
    {
        Controller.OnInputStepFinished += Erase;
        Controller.OnInputValidate += Disable;
    }

    private void OnDestroy()
    {
        Controller.OnInputStepFinished -= Erase;
        Controller.OnInputValidate -= Disable;
    }
    private void Erase(State pState, Vector2 pVector, float pPourcentage)
    {
        Debug.Log("Erase");
        
        if (1 -pPourcentage > _canvasGroup.alpha)
            return;
        
        _canvasGroup.alpha = 1 -pPourcentage;
    }

    private void Disable(bool pBool, State pState)
    {
        _affliction.SetActive(false);
        _canvasGroup.alpha = 1f;
    }
    

    private void OnDisable()
    {
        _canvasGroup.alpha = 1f;
    }
}
