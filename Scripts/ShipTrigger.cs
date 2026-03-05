
using System;
using TMPro;
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

namespace SaccFlightAndVehicles
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class ShipTrigger : UdonSharpBehaviour
    {
        [System.NonSerialized] public SaccEntity EntityControl;

        public Collider[] DeckColiders;
        public string[] DeckNames;
        [UdonSynced] public string PlacementDeckName;
        [UdonSynced] private int[] DeckNumTriggers;

        public TMP_Text LogText;
        private DateTime LastDesTime;

        public Collider DDG51Deck;
        public Collider DDG51ControlZone;
        [System.NonSerialized] public bool OnDDG51Deck;
        [System.NonSerialized] public bool InDDG51ControlZone;

        private Rigidbody VehicleRigidbody;
        private int WaterLayer = 0;
        private int NumTriggers = 0;
        private bool InWater;
        private Collider ThisCollider;
        private bool Initilized;
        private int DDG51DeckNumTriggers = 0;

        public void SFEXT_L_EntityStart()
        {
            Initilized = true;
            WaterLayer = LayerMask.NameToLayer("Water");
            VehicleRigidbody = EntityControl.GetComponent<Rigidbody>();
            ThisCollider = gameObject.GetComponent<Collider>();
            VRCPlayerApi localPlayer = Networking.LocalPlayer;
            if (localPlayer != null)
            {
                if (EntityControl.IsOwner)
                { OnEnable(); }
                else
                { gameObject.SetActive(false); }
            }
            DeckNumTriggers = new int[DeckColiders.Length];
        }
        private void Update()
        {
            if (LogText)
            {
                LogText.text = Networking.GetOwner(EntityControl.gameObject).displayName;
                LogText.text += "\n" + DeckNumTriggers[0] + " " + PlacementDeckName;
                LogText.text += "\n" + LastDesTime;
            }
        }

        public override void OnDeserialization()
        {
            Debug.Log("==== Synced data received: " + DeckNumTriggers[0] + " " + PlacementDeckName);
            LastDesTime = DateTime.Now;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other && EntityControl.IsOwner)
            {
                for (int i = 0; i < DeckColiders.Length; i++)
                {
                    if (DeckColiders[i] == other)
                    {
                        DeckNumTriggers[i] += 1;
                        PlacementDeckName = DeckNames[i];
                        RequestSerialization();
                        break;
                    }
                }
            }

            if (other && other == DDG51Deck)
            {
                DDG51DeckNumTriggers += 1;
                OnDDG51Deck = true;
            }
        }
        private void OnTriggerExit(Collider other)
        {
            if (other && EntityControl.IsOwner)
            {
                for (int i = 0; i < DeckColiders.Length; i++)
                {
                    if (DeckColiders[i] == other)
                    {
                        DeckNumTriggers[i] -= 1;
                        if(DeckNumTriggers[i] == 0)
                        {
                            PlacementDeckName = null;
                        }
                        RequestSerialization();
                        break;
                    }
                }
            }

            if (other && other == DDG51Deck)
            {
                DDG51DeckNumTriggers -= 1;
                if(DDG51DeckNumTriggers == 0)
                {
                    OnDDG51Deck = false;
                }
            }
        }
        public void SendEnterWater()
        {
        }
        public void SendExitWater()
        {
        }
        //collider enabled and disabled so that it does ontriggerenter on enable
        private void OnEnable()
        {
            if (!Initilized) { return; }//for test mode when onenable runs before ECStart
            ThisCollider.enabled = true;
        }
        private void OnDisable()
        {
            ThisCollider.enabled = false;
            InWater = false;
            NumTriggers = 0;
            OnDDG51Deck = false;
            DDG51DeckNumTriggers = 0;
        }
        public void SFEXT_G_Explode()
        {
        }
        public void SFEXT_G_RespawnButton()
        {
        }
        public void SFEXT_O_TakeOwnership()
        {
            gameObject.SetActive(true);
        }
        public void SFEXT_O_LoseOwnership()
        {
            gameObject.SetActive(false);
        }
        public void SFEXT_L_OwnershipTransfer()
        {
            
        }
    }
}