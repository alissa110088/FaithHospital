using System;
using UnityEngine;

public class Guide : MonoBehaviour
{
    public SurgicalGestureGuide[] hand;
    public SurgicalGestureGuide hammer;
    public SurgicalGestureGuide[] scalpel;
    public SurgicalGestureGuide[] stitch;
    public SurgicalGestureGuide chiffon;
    public Canvas canvas;

    private void OnEnable()
    {
        PatientManager.Instance.hand = hand;
        PatientManager.Instance.scalpel = scalpel;
        PatientManager.Instance.stitch = stitch;
        PatientManager.Instance.chiffon = chiffon;
        PatientManager.Instance.hammer = hammer;
        PatientManager.Instance.canvasOperation = canvas;

    }
}
