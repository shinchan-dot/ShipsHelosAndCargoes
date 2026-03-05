using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;
using SaccFlightAndVehicles;

namespace shinchan_dot.R_5_01
{
    public class Downwash : UdonSharpBehaviour
    {
        public ParticleSystem Particle;
        public LayerMask RaycastLayer;
        public LayerMask WatarLayer;
        public float AltitudeMax = 12;
        public float AirSpeedMax = 5;
        public SaccAirVehicle SAV;

        private ParticleSystem.EmissionModule ParticleEm;

        void Start()
        {
            ParticleEm = Particle.emission;
        }

        private void Update()
        {
            if(!SAV.EngineOn || SAV.AirSpeed > AirSpeedMax)
            {
                ParticleEm.enabled = false;
                return;
            }

            RaycastHit hit;
            if (Physics.Raycast(transform.position, Vector3.down, out hit, AltitudeMax, RaycastLayer, QueryTriggerInteraction.Collide))
            {
                if (((1 << hit.collider.gameObject.layer) & WatarLayer.value) != 0)
                {
                    ParticleEm.enabled = true;
                }
                else
                {
                    ParticleEm.enabled = false;
                }
            }
            else
            {
                ParticleEm.enabled = false;
            }
        }
    }
}
