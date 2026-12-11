using UnityEngine;

public class OrdreOutils : MonoBehaviour
{
    // Glissez votre objet FondOutils dans cette case dans l'Inspecteur
    public Transform fondOutils;

    // Fonction pour le faire passer tout devant
    public void MettreDevant()
    {
        fondOutils.SetAsLastSibling();
    }

    // Fonction pour le remettre à sa place d'origine (entre Back_Book et Front_Book)
    public void RemettrePositionInitiale()
    {
        fondOutils.SetSiblingIndex(2);
    }
}
