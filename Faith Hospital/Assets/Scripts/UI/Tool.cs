using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Tool : MonoBehaviour, IPointerDownHandler
{

    [SerializeField] private TrailRenderer trail;
    [SerializeField] private GameObject trailVfxPrefab;
    [SerializeField] private ParticleSystem hitImpact;
    [SerializeField] private Sprite selectedSprite;
    public ToolsEnum _toolsEnum;

    public static Tool activeTool;
    private Image _icon;
    private Sprite normalSprite;
    private float blinkSpeed = 0.3f;
    private Coroutine blinkCor;


    private bool isTurn;

    public bool IsTurn
    {
        get { return isTurn;}
        set
        {
            isTurn = value;
            if (value && activeTool != this)
            {
                StartBlinking();
            }
                
            else if (blinkCor != null)
            {
                StopCoroutine(blinkCor);
                blinkCor = null;
            }
        }
    }
    
    private void Start()
    {
        _icon = GetComponent<Image>();
        normalSprite = _icon.sprite;
        
        PatientManager.Instance.AddTool(this, _toolsEnum);
    }       

    public void OnPointerDown(PointerEventData eventData)
    {
        if (activeTool != null)
        {
            activeTool._icon.raycastTarget = true;
            activeTool._icon.sprite = activeTool.normalSprite;
            Controller.Instance.inputManager.onTouchingPos -= activeTool.PlaceAtTouch;
            Controller.Instance.inputManager.onToucheStart -= activeTool.PlayFxAtTouch;
            if(activeTool.isTurn)
                activeTool.StartBlinking();
        }

        activeTool = this;

        if (isTurn)
        {
            if (blinkCor != null)
            {
                StopCoroutine(blinkCor);
                blinkCor = null;
            }

            _icon.DOKill();
        }
        
        Controller.Instance.SwitchState(_toolsEnum);
        _icon.raycastTarget = false;
        _icon.sprite = selectedSprite;

        Controller.Instance.inputManager.onTouchingPos += PlaceAtTouch;
        Controller.Instance.inputManager.onToucheStart += PlayFxAtTouch;
        Controller.Instance.inputManager.onToucheEnd += OnFingerUp;
    }

    public void OnFingerUp()
    {
        if (trail != null && trail.emitting)
        {
            trail.emitting = false;
            trail.Clear();
        }
            
    }
    
    private void PlaceAtTouch(Vector2 pPos)
    {
        if (float.IsInfinity(pPos.x) || float.IsInfinity(pPos.y) || trail == null)
            return;
        
        Vector3 worldPos = Camera.main.ScreenToWorldPoint(new  Vector3(pPos.x, pPos.y, 5f));
        
        trail.transform.position = trailVfxPrefab.transform.position =  worldPos;
        
        if (!trail.emitting)
        {
            trail.Clear();
            trail.startColor = Color.clear;
            trail.emitting = true;      
        }
    }

    private void PlayFxAtTouch()
    {
        Vector2 pos = Controller.Instance.inputManager.action.Touch.PrimaryPosition.ReadValue<Vector2>();
        
        if (float.IsInfinity(pos.x) || float.IsInfinity(pos.y) || hitImpact == null)
            return;
        
        Vector3 worldPos = Camera.main.ScreenToWorldPoint(new  Vector3(pos.x, pos.y, 5f));
        
        
        if(hitImpact.isPlaying)
            hitImpact.Stop();
        hitImpact.transform.position = worldPos;
        hitImpact.Play();
    }

    public void StartBlinking()
    {
        if(blinkCor != null)
            StopCoroutine(blinkCor);

        blinkCor = StartCoroutine(OnBlink());
    }
    private IEnumerator OnBlink()
    {
        while (true)
        {
            _icon.sprite = selectedSprite;
            yield return new WaitForSeconds(blinkSpeed);
            _icon.sprite = normalSprite;
            yield return new WaitForSeconds(blinkSpeed);
        }
    }

    private void OnDestroy()
    {
        if (activeTool == this)
        {
            Controller.Instance.inputManager.onTouchingPos -= PlaceAtTouch;
            activeTool = null;
        }
    }
}