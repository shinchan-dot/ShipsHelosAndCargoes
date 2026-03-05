using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;
using VRC.Udon;
using static UnityEngine.EventSystems.EventTrigger;
using TMPro;

namespace SaccFlightAndVehicles
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class DFUNC_TakeOwnership : UdonSharpBehaviour
    {
        public SaccEntity TargetEntity;
        public TMP_Text DFUNCText;

        private string BaseText;
        private bool Piloting;
        private bool Selected;
        private bool TriggerLastFrame;
        [System.NonSerializedAttribute] public bool LeftDial = false;
        [System.NonSerializedAttribute] public int DialPosition = -999;
        [System.NonSerializedAttribute] public SaccEntity EntityControl;
        [System.NonSerializedAttribute] public SAV_PassengerFunctionsController PassengerFunctionsControl;
        public void DFUNC_Selected()
        {
            Selected = true;
            TriggerLastFrame = true;
        }
        public void DFUNC_Deselected()
        {
            Selected = false;
        }
        public void SFEXT_L_EntityStart()
        {
            if (DFUNCText)
            {
                BaseText = DFUNCText.text;
            }
        }
        public void SFEXT_G_PilotEnter()
        {
            gameObject.SetActive(true);
        }
        public void SFEXT_G_PilotExit()
        { gameObject.SetActive(false); }
        public void SFEXT_O_PilotEnter()
        {
            Piloting = true;
        }
        public void SFEXT_O_PilotExit()
        {
            Piloting = false;
            Selected = false;
        }
        private void Update()
        {
            if (TargetEntity && DFUNCText)
            {
                DFUNCText.text = BaseText + "\n" + Networking.GetOwner(TargetEntity.gameObject).displayName;
            }

            if (!Piloting) return;
            if (Selected)
            {
                float Trigger;
                if (LeftDial)
                {
                    Trigger = Input.GetAxisRaw("Oculus_CrossPlatform_PrimaryIndexTrigger");
                }
                else
                {
                    Trigger = Input.GetAxisRaw("Oculus_CrossPlatform_SecondaryIndexTrigger");
                }

                if (Trigger > 0.75)
                {
                    if (!TriggerLastFrame && TargetEntity && !TargetEntity.Occupied)
                    {
                        SetOwner();
                    }
                    TriggerLastFrame = true;
                }
                else {
                    TriggerLastFrame = false;
                }
            }
            else {
                TriggerLastFrame = false;
            }
        }

        private void SetOwner()
        {
            Networking.SetOwner(Networking.LocalPlayer, TargetEntity.gameObject);
        }

        public void KeyboardInput()
        {
            SetOwner();
        }
    }
}