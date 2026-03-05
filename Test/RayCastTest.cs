using TMPro;
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class RayCastTest : UdonSharpBehaviour
{
    public Collider StageCollider;
    public Transform Box;
    public TMP_Text LogText;

    private Collider[] hitColliders = new Collider[2];

    public override void Interact()
    {
        int amount = Physics.OverlapSphereNonAlloc(Box.position, 0f, hitColliders, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);

        LogText.text = "off " + amount;
        foreach(Collider c in hitColliders)
        {
            if(c == StageCollider)
            {
                LogText.text = "on " + amount;
            }
        }
    }

}
