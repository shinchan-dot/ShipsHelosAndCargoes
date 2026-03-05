
using System.Runtime.Remoting.Metadata.W3cXsd2001;
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

namespace SaccFlightAndVehicles
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class OnBoardDetector : UdonSharpBehaviour
    {
        public SaccEntity Entity;
        public LayerMask ShipLayer;
        public Collider[] OnBoardColliders;

        private void OnTriggerEnter(Collider other)
        {
            // すり抜けたときのため
            foreach (Collider c in OnBoardColliders)
            {
                if (other == c)
                {
                    Networking.SetOwner(Networking.GetOwner(c.gameObject), Entity.gameObject);
                    return;
                }
            }
        }

    }
}
