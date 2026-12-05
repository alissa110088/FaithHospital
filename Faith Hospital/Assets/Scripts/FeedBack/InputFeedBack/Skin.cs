using System;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class Skin : Organs
{
    [SerializeField] private SkinnedMeshRenderer blendShape;

    [SerializeField] private DrawShape _swipeFollow;
    [SerializeField] private DrawShape[] _Close;
    [SerializeField] private DrawShape[] _trace;
    [SerializeField] private DrawShape _Stitch;
    [SerializeField] private int _numOuverture;
    [SerializeField] private int _numFermeture;

    private bool first = true;
    private float toStartValue;
    private int numToAdd;
    
    protected override void Start()
    {
        base.Start();

        if (_swipeFollow != null)
        {
            _animsStep[_swipeFollow._state] = CutSkin;
            _anims[_swipeFollow._state] = () => EndCutSkin(_swipeFollow._state);
        }

        if (_trace != null)
        {
            foreach (DrawShape trace in _trace)
            {
                _animsStep[trace._state] = OpenSkin;
                _anims[trace._state] = () => EndOpenSkin(trace._state);
            }
        }

        if (_Close != null)
        {
            foreach (DrawShape close in _Close)
            {
                _animsStep[close._state] = CloseSkin;
                _anims[close._state] = () => EndCloseSkin(close._state);
            }
        }

        if (_Stitch != null)
        {
            _animsStep[_Stitch._state] = StitchSkin;
            _anims[_Stitch._state] = () => EndStitchSkin(_Stitch._state);
        }
    }

    private void CutSkin(State pState, Vector2 pVector, float pPourcentage)
    {
        blendShape.SetBlendShapeWeight(0, pPourcentage * 10);
    }

    private void EndCutSkin(State _state)
    {
        blendShape.SetBlendShapeWeight(0, 10);
        _state.enabled = false;
    }

    private void StitchSkin(State pState, Vector2 pVector, float pPourcentage)
    {
        blendShape.SetBlendShapeWeight(0, 10f - pPourcentage * 10f);
    }

    private void EndStitchSkin(State pState)
    {
        blendShape.SetBlendShapeWeight(0, 0);
        pState.enabled = false;
    }

    private float GetStartValue()
    {
        return blendShape.GetBlendShapeWeight(0);
    }

    private void OpenSkin(State pState, Vector2 pVector, float pPourcentage)
    {
        numToAdd = 90 / _numOuverture;
        if (first)
        {
            toStartValue = GetStartValue();
            first = false;
        }

        blendShape.SetBlendShapeWeight(0, toStartValue + pPourcentage * numToAdd);
    }

    private void EndOpenSkin(State pState)
    {
        blendShape.SetBlendShapeWeight(0, toStartValue + numToAdd);
        pState.enabled = false;
        first = true;
    }

    private void CloseSkin(State pState, Vector2 pVector, float pPourcentage)
    {
        numToAdd = 90 / _numFermeture;
        if (first)
        {
            toStartValue = GetStartValue();
            first = false;
        }
        
        blendShape.SetBlendShapeWeight(0, toStartValue - pPourcentage * numToAdd);
    }

    private void EndCloseSkin(State pState)
    {
        blendShape.SetBlendShapeWeight(0, toStartValue - numToAdd);
        pState.enabled = false;
        first = true;
    }
}