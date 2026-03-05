
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

[UdonBehaviourSyncMode(BehaviourSyncMode.None)]
public class ProximityWarning : UdonSharpBehaviour
{
    public Collider[] ControlZoneColliders;
    public AudioSource WarningSound;

    private void OnTriggerEnter(Collider other)
    {
        if (other)
        {
            foreach (Collider cz in ControlZoneColliders)
            {
                if (other == cz && !(Networking.GetOwner(other.gameObject) == Networking.LocalPlayer))
                {
                    WarningSound.Play();
                }
            }
        }


    }

}
