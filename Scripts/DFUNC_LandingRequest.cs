using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;
using VRC.Udon;
using static UnityEngine.EventSystems.EventTrigger;
using TMPro;
using UnityEngine.UIElements;
using System.Security.Permissions;

namespace SaccFlightAndVehicles
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class DFUNC_LandingRequest : UdonSharpBehaviour
    {
        public SaccEntity ShipEntity;
        public Collider OnBoardCollider;
        public Collider ControlZoneCollider;
        public GameObject ShieldColliders;
        public GameObject ShieldWall;
        public LayerMask ShipLayer;
        public SaccEntity[] OtherEntities;
        public TMP_Text DFUNCText;
        public Color OKColor;
        public Color NGColor;
        public AudioSource OKSound;
        public AudioSource NGSound;

        public TMP_Text LogText;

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

            // 船上のヘリに乗り込んだらオーナーを変える
            // SFEXT_O_PilotEnterはPilotEnterVehicleLocalから呼ばれる。つまりplayer.isLocal
            Collider[] hitColliders = Physics.OverlapSphere(EntityControl.transform.position, 0f, ShipLayer, QueryTriggerInteraction.Collide);
            foreach (Collider c in hitColliders)
            {
                if (c == OnBoardCollider)
                {
                    SetOwner();
                    break;
                }
            }

            if (ShieldWall)
            {
                ShieldWall.SetActive(true);
            }
        }
        public void SFEXT_O_PilotExit()
        {
            Piloting = false;
            Selected = false;
            if (ShieldWall)
            {
                ShieldWall.SetActive(false);
            }
        }
        private void Update()
        {
            // シップオーナー表示
            if (DFUNCText)
            {
                DFUNCText.text = BaseText + "\n" + Networking.GetOwner(ShipEntity.gameObject).displayName;
            }

            if (ShipEntity.IsOwner)
            {
                // ダイヤルの文字色変更
                DFUNCText.color = OKColor;

                // シールドON/OFF
                if (ShieldColliders.activeSelf)
                {
                    ShieldColliders.SetActive(false);
                }
            }
            else
            {
                DFUNCText.color = NGColor;

                if (!ShieldColliders.activeSelf)
                {
                    ShieldColliders.SetActive(true);
                }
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
                    if (!TriggerLastFrame)
                    {
                        RequestLanding();
                    }
                    TriggerLastFrame = true;
                }
                else
                {
                    TriggerLastFrame = false;
                }
            }
            else
            {
                TriggerLastFrame = false;
            }
        }

        private void RequestLanding()
        {
            //許可判定　他のヘリがコントロールゾーン内にあるとき着艦を許可しない
            foreach (SaccEntity e in OtherEntities)
            {
                if (e.name == "SH-1")
                {
                    Collider[] hitColliders = Physics.OverlapSphere(e.transform.position, 0f, ShipLayer, QueryTriggerInteraction.Collide);
                    foreach (Collider c in hitColliders)
                    {
                        if (c == ControlZoneCollider)
                        {
                            if (NGSound)
                            {
                                NGSound.Play();
                            }
                            return;
                        }
                    }
                }
            }

            SetOwner();

            if (OKSound)
            {
                OKSound.Play();
            }
        }

        private void SetOwner()
        {
            //船
            Networking.SetOwner(Networking.LocalPlayer, ShipEntity.gameObject);

            //船に載っている物
            foreach (SaccEntity e in OtherEntities)
            {
                if (e.Occupied)
                {
                    continue;
                }

                Collider[] hitColliders = Physics.OverlapSphere(e.transform.position, 0f, ShipLayer, QueryTriggerInteraction.Collide);
                foreach (Collider c in hitColliders)
                {
                    if (c == OnBoardCollider)
                    {
                        Networking.SetOwner(Networking.LocalPlayer, e.gameObject);
                        break;
                    }
                }
            }
        }

        public void KeyboardInput()
        {
            RequestLanding();
        }
    }
}
