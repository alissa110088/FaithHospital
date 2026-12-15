using TMPro;
using Unity.VisualScripting;
using UnityEngine;

public class QuotaManager : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI TextMoney;
    [SerializeField] private Animator animator;
    
    private static int money;
    private static int quota;

    public void UpdateMoney(int pMoneyWin)
    {
        animator.SetTrigger("WonMoney");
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

    public static void Reset()
    {
        quota = 0;
        money = 0;
    }
    
    public bool QuotaMet()
    {
        return (money >= quota ||  quota == 0);   
    }
}
