using UnityEngine;

public class Liens : Organs
{
    [SerializeField] private DrawShape _drawShapeLiens;
    [SerializeField] private DrawShape _drawShapeLiensStitch;
    
    private Animator animator;
    
    void Start()
    {
        base.Start();

        animator = GetComponent<Animator>();
        
        if (_drawShapeLiens != null)
        {
            _anims[_drawShapeLiens._state] = OpenLiens;
        }
        
        if (_drawShapeLiensStitch != null)
        {
            _anims[_drawShapeLiensStitch._state] = StitchLiens;
        }
    }

    private void OpenLiens()
    {
        animator.SetTrigger("Lien_Cut");
    }
    
    private void StitchLiens()
    {
        animator.SetTrigger("Lien_Sitch");
    }
}