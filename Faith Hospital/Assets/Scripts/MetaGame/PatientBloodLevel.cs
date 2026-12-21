using System;
using System.Collections.Generic;
using UnityEngine;

public class PatientBloodLevel
{
    public float currentBloodLevel = 1;
    private float currentBlood = 1;
    private float divider = -1;
    private float failLoss = 0.1f;
    private bool block = false;
    public static Action<PatientBloodLevel> onBloodDead;
    private static List<PatientBloodLevel> patientBloodLevels =  new List<PatientBloodLevel>();
    
    public PatientBloodLevel()
    {
        patientBloodLevels.Add(this);
        currentBlood = GameManager.Instance.howLongPerPatient;
        divider = 1 / GameManager.Instance.howLongPerPatient;          
    }

    public void OnFail()
    {
        currentBlood -= failLoss;
    }
    
    public void UpdateBloodLevel(float deltaTime)
    {
        if (block)
            return;
        
        currentBlood -= deltaTime;
        currentBloodLevel = currentBlood * divider;
        if (currentBloodLevel <= 0)
        {
            onBloodDead.Invoke(this);
        }
    }

    public void BlockDownfall()
    {
        Debug.Log("blocked");
        block = true;
    }
    
    public static void BlockAllDownfall()
    {
        foreach (PatientBloodLevel pbLevel in patientBloodLevels)
        {
            Debug.Log("all blocked");
            pbLevel.block = true;
        }
    }
    
    public static void UnblockAllDownfall()
    {
        foreach (PatientBloodLevel pbLevel in patientBloodLevels)
        {
            pbLevel.block = false;
        }
    }
}
