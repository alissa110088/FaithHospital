using TMPro;
using UnityEngine;

public class QuotaManager : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI TextMoney;
    
    private static int money;
    private static int quota;

    public void UpdateMoney(int pMoneyWin)
    {
        money = Mathf.Max(0, money + pMoneyWin);
        RefreshText();
    }

    public void RefreshText()
    {
        if (TextMoney != null)
            TextMoney.text = money + "/" + quota;
    }

    public void SetQuota(int pQuota)
    {
        quota = pQuota;
        money = 0;
        UpdateMoney(money);
    }

    public bool QuotaMet()
    {
        return (money >= quota ||  quota == 0);   
    }
}
