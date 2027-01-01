using System;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class Skin : Organs
{
    [SerializeField] private SkinnedMeshRenderer blendShape;
    [SerializeField] private DrawShape[] _stitchGroupped;
    [SerializeField] private DrawShape _swipeFollow;
    [SerializeField] private DrawShape[] _Close;
    [SerializeField] private DrawShape[] _trace;
    [SerializeField] private DrawShape _Stitch;
    [SerializeField] private int _numOuverture;
    [SerializeField] private int _numFermeture;
    [SerializeField] private int _numFermetureStitch;
    [SerializeField] private GameObject _handPrefab;
    [SerializeField] private Transform _handPlacement;
    [SerializeField] private float _speedHand = 0.7f;

    private Vector3 handStart;
    private GameObject hand;
    private bool first = true;
    private float toStartValue;
    private float numToAdd;
    private int numOpening;
    private int numFermeture;

    protected override void OnEnable()
    {
        base.OnEnable();

        if (_swipeFollow != null)
        {
            _animsStep[_swipeFollow._state] = CutSkin;
            _anims[_swipeFollow._state] = () => EndCutSkin(_swipeFollow._state);
        }

        if (_trace.Length > 0 && _trace[0] != null)
        {
            foreach (DrawShape trace in _trace)
            {
                _animsStep[trace._state] = OpenSkin;
                _anims[trace._state] = () => EndOpenSkin(trace._state);
            }
        }

        if (_Close.Length > 0 && _Close[0] != null)
        {
            foreach (DrawShape close in _Close)
            {
                _animsStep[close._state] = CloseSkin;
                _anims[close._state] = () => EndCloseSkin(close._state);
            }
        }

        if (_stitchGroupped.Length > 0 || _stitchGroupped == null)
        {
            foreach (DrawShape stitch in _stitchGroupped)
            {
                if (stitch._state == null)
                    return;
                _animsStep[stitch._state] = StitchSkinPart;
                _anims[stitch._state] = () => EndStitchSkinPart(stitch._state);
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
        numToAdd = 90;
        if (first)
        {
            toStartValue = GetStartValue();
            first = false;
        }

        if (numOpening >= 1)
        {
            if (hand != null)
            {
                if (pPourcentage <= 0.1f)
                    hand.transform.position = handStart;
                else
                    hand.transform.position -= Vector3.right * Time.deltaTime * _speedHand;
            }

            blendShape.SetBlendShapeWeight(0, toStartValue + pPourcentage * numToAdd);
        }
    }

    private void EndOpenSkin(State pState)
    {
        numOpening++;

        if (numOpening == 1)
        {
            if (_handPrefab != null)
            {
                hand = Instantiate(_handPrefab, pState._points[0], Quaternion.identity);
                handStart = pState._points[0];
                return;
            }
        }

        Destroy(hand);

        blendShape.SetBlendShapeWeight(0, toStartValue + numToAdd);
        pState.enabled = false;
        first = true;
    }

    private void CloseSkin(State pState, Vector2 pVector, float pPourcentage)
    {
        // numToAdd = 90 / _numFermeture;
        // if (first)
        // {
        //     toStartValue = GetStartValue();
        //     first = false;
        // }

        // blendShape.SetBlendShapeWeight(0, toStartValue - pPourcentage * numToAdd);
        //
        numToAdd = 90;
        if (first)
        {
            toStartValue = GetStartValue();
            first = false;
        }

        if (numFermeture >= 1)
        {
            if (hand != null)
            {
                if (pPourcentage <= 0.1f)
                    hand.transform.position = handStart;
                else
                {
                    Vector3 dir = pState.left ? Vector3.left : Vector3.right;
                    hand.transform.position += dir * Time.deltaTime * _speedHand;
                }
            }
            float w = toStartValue - pPourcentage * numToAdd;
            blendShape.SetBlendShapeWeight(0, Mathf.Clamp(w, 0f, 100f));
        }
    }

    private void EndCloseSkin(State pState)
    {
        numFermeture++;

        if (numFermeture == 1)
        {
            if (_handPrefab != null)
            {
                 hand = Instantiate(_handPrefab, pState._points[0], Quaternion.identity);
                 handStart = pState._points[0];
            }
               
            return;
        }

        Destroy(hand);

        blendShape.SetBlendShapeWeight(0, toStartValue - numToAdd);
        pState.enabled = false;
        first = true;


        // blendShape.SetBlendShapeWeight(0, toStartValue - numToAdd);
        // pState.enabled = false;
        // first = true;
    }

    private void StitchSkinPart(State pState, Vector2 pVector, float pPourcentage)
    {
        if (first)
        {
            toStartValue = GetStartValue();
            numToAdd = toStartValue / _numFermetureStitch;
            first = false;
        }

        blendShape.SetBlendShapeWeight(0, toStartValue - pPourcentage * numToAdd);
    }

    private void EndStitchSkinPart(State pState)
    {
        if (first)
        {
            toStartValue = GetStartValue();
            numToAdd = toStartValue / _numFermetureStitch;
        }

        blendShape.SetBlendShapeWeight(0, Mathf.Max(0f, toStartValue - numToAdd));
        pState.enabled = false;
        first = true;
    }
}