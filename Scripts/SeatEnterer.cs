using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

namespace SaccFlightAndVehicles
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
    public class SeatEnterer : UdonSharpBehaviour
    {
        public SaccEntity Entity;

        public override void Interact()
        {
            foreach(SaccVehicleSeat seat in Entity.VehicleSeats)
            {
                if(seat && !seat.SeatOccupied)
                {
                    seat.Interact();
                    return;
                }
            }
        }
    }
}
