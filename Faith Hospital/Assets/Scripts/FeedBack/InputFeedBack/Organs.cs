using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Organs : MonoBehaviour
{
    protected Dictionary<State, Action> _anims = new Dictionary<State, Action>();
    protected Dictionary<State, Action<State, Vector2, float>> _animsStep = new Dictionary<State, Action<State, Vector2, float>>();
    
    [Header("Organ settings")]
    public ParticleSystem[] particleToPlayWhenEnd;
    public ParticleSystem[] particleToStopWhenEnd;
    
    public static int _countGrouped = 0;
    public bool groupped;
    public int nextLayer;
    [HideInInspector] public bool newOrgan;

    protected virtual void Start()
    {
        Controller.OnInputValidate += OnInputFinished;
        Controller.OnInputStepFinished += OnInputStepFinished;
    }

    protected virtual void OnEnable()
    {
        if (groupped)
        {
            _countGrouped++;
        }

        StartCoroutine(Delay());
    }

    private IEnumerator Delay()
    {
        yield return new WaitForSeconds(0.4f);
        Grab.organs[this] = gameObject.tag;
    }

    protected void OnInputFinished(bool pBool = false, State _state = null)
    {
        if (!_anims.ContainsKey(_state))
            return;

        if (_anims.TryGetValue(_state, out var effect))
        {
            effect.Invoke();
        }
    }

    public void OnFinishPlayParticle()
    {
        if (particleToPlayWhenEnd.Length > 0)
        {
            foreach (ParticleSystem particle in particleToPlayWhenEnd)
            {
                particle.Play();
            }
        }
    }

    public void OnFinishStopParticle()
    {
        if (particleToStopWhenEnd.Length > 0)
        {
            foreach (ParticleSystem particle in particleToStopWhenEnd)
            {
                if(particle.isPlaying)
                    particle.Stop();
            }
        }
    }
    
    public bool UpdateGrouped()
    {
        _countGrouped--;
        groupped = false;
        if (_countGrouped > 0)
        {
            return false;
        }

        return true;
    }

    protected void OnInputStepFinished(State _state, Vector2 _position, float _hitIndex)
    {
        if (_animsStep.TryGetValue(_state, out var effect))
            effect.Invoke(_state, _position, _hitIndex);
    }

    private void OnDestroy()
    {
        Grab.organs.Remove(this);
    }
    
    private void OnDisable()
    {
        if(groupped)
            _countGrouped--;
        
        Controller.OnInputValidate -= OnInputFinished;
        Controller.OnInputStepFinished -= OnInputStepFinished;
    }
}