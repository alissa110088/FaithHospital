using System;
using System.Collections.Generic;
using UnityEngine;
using DG.Tweening;

public class Skin : Organs
{
    [SerializeField] private SkinnedMeshRenderer blendShape;

    [SerializeField] private DrawShape _swipeFollow;
    [SerializeField] private DrawShape _Close;
    [SerializeField] private DrawShape _trace;
    [SerializeField] private DrawShape _Stitch;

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
            _animsStep[_trace._state] = OpenSkin;
            _anims[_trace._state] = () => EndOpenSkin(_trace._state);
        }

        if (_Close != null)
        {
            _animsStep[_Close._state] = CloseSkin;
            _anims[_Close._state] = () => EndCloseSkin(_Close._state);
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

    private void OpenSkin(State pState, Vector2 pVector, float pPourcentage)
    {
        blendShape.SetBlendShapeWeight(0, 10 + pPourcentage * 90);
    }

    private void EndOpenSkin(State pState)
    {
        blendShape.SetBlendShapeWeight(0, 100);
        pState.enabled = false;
    }

    private void CloseSkin(State pState, Vector2 pVector, float pPourcentage)
    {
        blendShape.SetBlendShapeWeight(0, 100 - pPourcentage * 90);
    }

    private void EndCloseSkin(State pState)
    {
        blendShape.SetBlendShapeWeight(0, 10);

        pState.enabled = false;
    }
}