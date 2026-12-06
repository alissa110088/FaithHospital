using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class PatientContainer : MonoBehaviour
{
    private TextMeshProUGUI textContainer;
    public PatientBloodLevel bloodLevel;

    [SerializeField] private RawImage imagePatients;
    [SerializeField] private Button buttonChoiceOperation;
    [SerializeField] private Image bloodBar;
    [SerializeField] private TextMeshProUGUI textCoin;

    private void OnEnable()
    {
        textContainer = GetComponentInChildren<TextMeshProUGUI>();
    }

    public void LinkButtonOperation(UnityAction<PatientContainer> pMyFunc)
    {
        Debug.Log("Link button operation");
        if (buttonChoiceOperation == null)
            return;
        Debug.Log("HJKHSKDJ");
        buttonChoiceOperation.onClick.AddListener(() => pMyFunc(this));
    }

    public void SetText(string text)
    {
        if (textContainer != null)
            textContainer.text = text;
    }

    public void SetTextCoin(int coin)
    {
        if (textCoin != null)
            textCoin.text = coin.ToString();
    }

    private void Update()
    {
        bloodBar.fillAmount = bloodLevel.currentBloodLevel;
    }

    public void SetPicture(Texture sprite)
    {
        imagePatients.texture = sprite;
    }
}