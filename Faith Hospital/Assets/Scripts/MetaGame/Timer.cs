using UnityEngine;
using UnityEngine.UI;

public class Timer : MonoBehaviour
{
    [SerializeField] private float _timerDuration;
    [SerializeField] private float startRotation = 30f;
    [SerializeField] private float endRotation = -45f;
    [SerializeField] private Transform imageAiguille;
    private float degreeToRotate;
    private float _currentTime = 0f;
    private bool _timerStarted = false;
    
    public void StartTimer()
    {
        imageAiguille.eulerAngles = new Vector3(0, 0, startRotation);
        
        _currentTime = 0;
        _timerStarted = true;
        SetNeedle(0f);
    }

    private void Update()
    {
        if (!_timerStarted)
            return;
        
        _currentTime += Time.deltaTime;
        float t = Mathf.Clamp01(_currentTime / _timerDuration);
        SetNeedle(t);
        
        if (t>= 1)
        {
            _currentTime = 0;
            _timerStarted = false;
            GameManager.Instance.OnTimerEnded.Invoke();
        }

    }
    
    private void SetNeedle(float t)
    {
        float angle = Mathf.Lerp(startRotation, endRotation, t);
        imageAiguille.eulerAngles = new Vector3(0f, 0f, angle);
    }
}
