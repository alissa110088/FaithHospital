using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class EndScreen : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI labelBlood;
    [SerializeField] private TextMeshProUGUI labelTime;
    [SerializeField] private TextMeshProUGUI labelMoney;
    [SerializeField] private GameObject slider;
    [SerializeField] private GameObject patientContainer;
    [SerializeField] private GameObject frameSlider;
    

    public IEnumerator Open(float pBlood, int pTime, int pMoney)
    {
        frameSlider.SetActive(false);
        patientContainer.SetActive(false);
        slider.SetActive(false);
        GameManager.Instance.HideTimer();
        float amount = MathF.Round(pBlood, 2);
        labelBlood.text = amount  * 3000 + " ml of blood out of " + 3000;
        labelTime.text = pTime.ToString() + " Seconds";
        labelMoney.text = pMoney.ToString() + " Bullets";
        yield return new WaitForSeconds(3f);
        GameManager.Instance.AppearTimer();
    }
}
