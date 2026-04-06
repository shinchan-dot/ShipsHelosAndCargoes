
using TMPro;
using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;
using VRC.Udon;

namespace SaccFlightAndVehicles
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class DFUNC_SSVDummySystem : UdonSharpBehaviour
    {
        [SerializeField] UdonSharpBehaviour SAVControl;
        [Tooltip("Object enabled when function is active (used on MFD)")]
        public GameObject Dial_Funcon;
        public bool AllowCruiseGrounded;
        public Text HUDText_knotstarget;
        [Tooltip("Conversion from meters/s")]
        [SerializeField] private float speedMultiplier = 1.9438445f;
        public SAV_FloatScript FloatScript;
        [Header("PID Controller:")]
        public float CruiseProportional = .13f;
        public float CruiseIntegral = .1f;
        public float CruiseIntegrator_Max = 10;
        public float CruiseIntegrator_Min = -10;
        public float Derivative = 0.1f;
        public float DerivMax = 0f;
        public float DerivMin = -1000f;
        [Header("Rudder")]
        public Waypoint[] Waypoints;
        [UdonSynced(UdonSyncMode.None)] public int WaypointIndex = 0;
        public float CourseError;
        public float CourseErrorLast = 0;
        public float CourseTargetDistance;
        public float RudderProportional = .13f;
        public float RudderP = 0;
        public float RudderP_Max = 1;
        public float RudderP_Min = -1;
        public float RudderPLast = 0;
        public float RudderPDiff_Max = 0.01f;
        public float RudderPDiff_Min = -0.01f;
        public float RudderIntegral = .1f;
        public float RudderIntegrator;
        public float RudderIntegrator_Max = 10;
        public float RudderIntegrator_Min = -10;
        public float RudderI = 0;
        public float RudderDerivative = 0.1f;
        public float RudderDerivator;
        public float RudderDerivMax = 0f;
        public float RudderDerivMin = -1000f;
        public float RudderD = 0;
        public Vector3 RotationInputs = Vector3.zero;
        public bool CruiseRudderOverridden;
        public int JoystickOverridden;
        [Header("Debug:")]
        public float CruiseIntegrator;
        [System.NonSerializedAttribute] public bool LeftDial = false;
        [System.NonSerializedAttribute] public int DialPosition = -999;
        [System.NonSerializedAttribute] public SaccEntity EntityControl;
        [System.NonSerializedAttribute] public SAV_PassengerFunctionsController PassengerFunctionsControl;
        private bool TriggerLastFrame;
        private Transform VehicleTransform;
        private VRCPlayerApi localPlayer;
        private float CruiseTemp;
        private float SpeedZeroPoint;
        private float TriggerTapTime = 0;
        public bool Cruise;
        private float Cruiselastframeerror;
        private bool func_active;
        private bool Selected;
        private bool Piloting;
        private bool EngineOn;
        private bool InVTOL;
        private bool InReverse;
        private bool InVR;
        private bool CruiseThrottleOverridden;
        private Transform ControlsRoot;
        [System.NonSerializedAttribute] public float SetSpeed;
        private Rigidbody VehicleRigidbody;
        [UdonSynced(UdonSyncMode.None)] private float CurrentSpeed; //これを同期しないとオーナー変更時に速度ゼロ扱いで急加速する

        public TMP_Text LogText;

        public void SFEXT_L_EntityStart()
        {
            localPlayer = Networking.LocalPlayer;
            InVR = EntityControl.InVR;
            ControlsRoot = (Transform)SAVControl.GetProgramVariable("ControlsRoot");
            VehicleRigidbody = (Rigidbody)SAVControl.GetProgramVariable("VehicleRigidbody");
            VehicleTransform = EntityControl.transform;
            if (Dial_Funcon) Dial_Funcon.SetActive(false);

            FloatScript.WaveHeight = Waypoints[WaypointIndex].WaveHeight;

            SAVControl.SendCustomEvent("SetEngineOn");
        }
        public void DFUNC_Selected()
        {
            TriggerLastFrame = true;
            gameObject.SetActive(true);
            Selected = true;
        }
        public void DFUNC_Deselected()
        {
            if (!Cruise) { gameObject.SetActive(false); }
            Selected = false;
        }
        public void SFEXT_O_PilotEnter()
        {
            if (Dial_Funcon) Dial_Funcon.SetActive(Cruise);
            Piloting = true;
            if (HUDText_knotstarget) { HUDText_knotstarget.text = string.Empty; }
            InVR = EntityControl.InVR;
        }
        public void SFEXT_P_PassengerEnter()
        {
            if (Dial_Funcon) Dial_Funcon.SetActive(Cruise);
            if (HUDText_knotstarget) { HUDText_knotstarget.text = string.Empty; }
        }
        public void SFEXT_O_PilotExit()
        {
            Piloting = false;
            Selected = false;
        }
        public void SFEXT_G_EngineOn()
        {
            EngineOn = true;
        }
        public void SFEXT_G_EngineOff()
        {
            EngineOn = false;
            gameObject.SetActive(false);
            func_active = false;
            if (Cruise)
            {
                SetCruiseOff();
            }
        }
        public void SFEXT_G_Explode()
        {
            //if (Cruise)
            //{ SetCruiseOff(); }
        }
        public void SFEXT_G_TouchDown()
        {
            if (Cruise && !AllowCruiseGrounded)
            { SetCruiseOff(); }
        }
        public void SFEXT_O_EnterVTOL()
        {
            if (Cruise)
            { SetCruiseOff(); }
            InVTOL = true;
        }
        public void SFEXT_O_ExitVTOL()
        { InVTOL = false; }
        public void SFEXT_O_StartReversing()
        {
            if (Cruise)
            { SetCruiseOff(); }
            InReverse = true;
        }
        public void SFEXT_O_StopReversing()
        { InReverse = false; }

        public void SFEXT_G_RespawnButton()
        {
            WaypointIndex = 0;
            RequestSerialization();
            FloatScript.WaveHeight = Waypoints[WaypointIndex].WaveHeight;
        }
        private void LateUpdate()
        {
            if (EngineOn)
            {
                if (InVR)
                {
                    if (Selected)
                    {
                        float Trigger;
                        if (LeftDial)
                        { Trigger = Input.GetAxisRaw("Oculus_CrossPlatform_PrimaryIndexTrigger"); }
                        else
                        { Trigger = Input.GetAxisRaw("Oculus_CrossPlatform_SecondaryIndexTrigger"); }

                        if (Trigger > 0.75)
                        {
                            //for setting speed in VR
                            Vector3 handpos = ControlsRoot.position -
                            (LeftDial
                            ? localPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.LeftHand).position
                            : localPlayer.GetTrackingData(VRCPlayerApi.TrackingDataType.RightHand).position);
                            handpos = ControlsRoot.InverseTransformDirection(handpos);

                            //enable and disable
                            if (!TriggerLastFrame)
                            {
                                if (!Cruise)
                                {
                                    if ((!(bool)SAVControl.GetProgramVariable("Taxiing") || AllowCruiseGrounded) && !InVTOL && !InReverse)
                                    { SetCruiseOn(); }
                                }
                                if (Time.time - TriggerTapTime < .4f)//double tap detected, turn off cruise
                                {
                                    SetCruiseOff();
                                }
                                //SpeedZeroPoint = handpos.z;
                                //CruiseTemp = SetSpeed;
                                TriggerTapTime = Time.time;
                            }
                            //float SpeedDifference = (SpeedZeroPoint - handpos.z) * 250;
                            //SetSpeed = Mathf.Max(CruiseTemp + SpeedDifference, 0);

                            TriggerLastFrame = true;
                        }
                        else { TriggerLastFrame = false; }
                    }
                }
                else
                {
                    bool ShiftCtrl = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.LeftControl);
                    if (ShiftCtrl)
                    {
                        /*
                        if (CruiseThrottleOverridden)
                        {
                            SAVControl.SetProgramVariable("ThrottleOverridden", (int)SAVControl.GetProgramVariable("ThrottleOverridden") - 1);
                            CruiseThrottleOverridden = false;
                        }
                        if (CruiseRudderOverridden)
                        {
                            SAVControl.SetProgramVariable("JoystickOverridden", (int)SAVControl.GetProgramVariable("JoystickOverridden") - 1);
                            CruiseRudderOverridden = false;
                        }
                        */
                    }
                    else
                    {
                        if (Cruise)
                        {
                            if (!CruiseThrottleOverridden)
                            {
                                SAVControl.SetProgramVariable("ThrottleOverridden", (int)SAVControl.GetProgramVariable("ThrottleOverridden") + 1);
                                CruiseThrottleOverridden = true;
                            }
                            if (!CruiseRudderOverridden)
                            {
                                SAVControl.SetProgramVariable("JoystickOverridden", (int)SAVControl.GetProgramVariable("JoystickOverridden") + 1);
                                CruiseRudderOverridden = true;
                            }
                        }
                    }
                }
                float DeltaTime = Time.deltaTime;
                float equals = Input.GetKey(KeyCode.Equals) ? DeltaTime * 10 : 0;
                float minus = Input.GetKey(KeyCode.Minus) ? DeltaTime * 10 : 0;
                float shiftF = (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) ? 3f : 1f;
                SetSpeed = Mathf.Max(SetSpeed + ((equals - minus) * shiftF), 0);
            }
            else
            {
                SAVControl.SendCustomEvent("SetEngineOn");
            }
            if (Cruise)
            {
                if (HUDText_knotstarget) { HUDText_knotstarget.text = (SetSpeed * speedMultiplier).ToString("F0"); }
            }
        }
        float lastframeerror;
        void FixedUpdate()
        {
            if (LogText)
            {
                LogText.text = "SetSpeed " + SetSpeed;
                LogText.text += "\nCurrentSpeed " + CurrentSpeed;
                LogText.text += "\nWaveHeight " + Waypoints[WaypointIndex].WaveHeight + " / " + FloatScript.WaveHeight;
            }

            if (EntityControl.IsOwner && func_active)
            {
                Waypoint waypoint = Waypoints[WaypointIndex];
                SetSpeed = waypoint.Speed;
                CurrentSpeed = VehicleRigidbody.velocity.magnitude;

                float dt = Time.fixedDeltaTime;
                float error = SetSpeed - CurrentSpeed;

                CruiseIntegrator += error * dt;
                CruiseIntegrator = Mathf.Clamp(CruiseIntegrator, CruiseIntegrator_Min, CruiseIntegrator_Max);

                float Derivator = Mathf.Clamp((error - lastframeerror) / dt, DerivMin, DerivMax);
                lastframeerror = error;

                SAVControl.SetProgramVariable("ThrottleOverride", Mathf.Clamp((CruiseProportional * error) + (CruiseIntegral * CruiseIntegrator) + (Derivative * Derivator), 0, 1));


                //舵

                Vector2 CurrentPosition = new Vector2(VehicleTransform.position.x, VehicleTransform.position.z);
                Vector2 WaypointPosition = new Vector2(waypoint.Position.x, waypoint.Position.z);
                Vector2 TargetCourse = (WaypointPosition - CurrentPosition);

                //現在の進行方位
                Vector3 CurrentCourse3 = ((Vector3)SAVControl.GetProgramVariable("CurrentVel"));
                Vector2 CurrentCourse = new Vector2(CurrentCourse3.x, CurrentCourse3.z);

                //コース（方位）の偏差
                CourseError = Vector2.SignedAngle(TargetCourse, CurrentCourse); //-180から180
                //20度よりずれていたら旋回方向を一定にする
                if (waypoint.RightTurn && CourseError < -20)
                {
                    CourseError += 360;
                }
                if (!waypoint.RightTurn && CourseError > 20)
                {
                    CourseError -= 360;
                }

                RudderIntegrator += CourseError * dt;
                RudderIntegrator = Mathf.Clamp(RudderIntegrator, RudderIntegrator_Min, RudderIntegrator_Max);

                RudderDerivator = Mathf.Clamp((CourseError - CourseErrorLast) / dt, RudderDerivMin, RudderDerivMax);
                CourseErrorLast = CourseError;

                float RudderPTmp = RudderProportional * CourseError;
                float RudderPDiff = Mathf.Clamp(RudderPTmp - RudderPLast, RudderPDiff_Min, RudderPDiff_Max);
                RudderP = Mathf.Clamp(RudderPLast + RudderPDiff, RudderP_Min, RudderP_Max);
                RudderPLast = RudderP;
                RudderI = RudderIntegral * RudderIntegrator;
                RudderD = RudderDerivative * RudderDerivator;
                RotationInputs.z = Mathf.Clamp(RudderP + RudderI + RudderD, -1, 1) * -1;
                SAVControl.SetProgramVariable("JoystickOverride", RotationInputs);

                //波
                FloatScript.WaveHeight = waypoint.WaveHeight;

                //経由地に近付いたら次の経由地へ
                CourseTargetDistance = Vector2.Distance(WaypointPosition, CurrentPosition);
                if (CourseTargetDistance < waypoint.Lead)
                {
                    WaypointIndex++;
                    if (WaypointIndex >= Waypoints.Length)
                    {
                        WaypointIndex = 0;
                    }
                    RequestSerialization();
                }

                /*
                if (!(bool)SAVControl.GetProgramVariable("Piloting"))
                {
                    SAVControl.SendCustomEvent("SFEXT_O_PilotEnter");
                }
                */
            }

            if (!Cruise && (!(bool)SAVControl.GetProgramVariable("Taxiing") || AllowCruiseGrounded) && !InVTOL && !InReverse)
            {
                Piloting = true;
                SetCruiseOn();
            }
            JoystickOverridden = (int)SAVControl.GetProgramVariable("JoystickOverridden");
        }
        public void KeyboardInput()
        {
            if (!Cruise)
            {
                if ((!(bool)SAVControl.GetProgramVariable("Taxiing") || AllowCruiseGrounded) && !InVTOL && !InReverse)
                { SetCruiseOn(); }
            }
            else
            {
                SetCruiseOff();
            }
        }
        public void SetCruiseOn()
        {
            if (Cruise) { return; }
            CruiseIntegrator = 0f;
            if (Piloting)
            {
                func_active = true;
                if (!InVR)
                { gameObject.SetActive(true); }
            }
            if (!CruiseThrottleOverridden)
            {
                SAVControl.SetProgramVariable("ThrottleOverridden", (int)SAVControl.GetProgramVariable("ThrottleOverridden") + 1);
                CruiseThrottleOverridden = true;
            }
            if (!CruiseRudderOverridden)
            {
                SAVControl.SetProgramVariable("JoystickOverridden", (int)SAVControl.GetProgramVariable("JoystickOverridden") + 1);
                CruiseRudderOverridden = true;
            }
            SetSpeed = (float)SAVControl.GetProgramVariable("AirSpeed");
            Cruise = true;
            if (Dial_Funcon) { Dial_Funcon.SetActive(true); }
            EntityControl.SendEventToExtensions("SFEXT_O_CruiseEnabled");
        }
        public void SetCruiseOff()
        {
            if (!Cruise) { return; }
            if (Piloting)
            {
                func_active = false;
                if (!InVR)
                { gameObject.SetActive(false); }
            }
            if (CruiseThrottleOverridden)
            {
                SAVControl.SetProgramVariable("ThrottleOverridden", (int)SAVControl.GetProgramVariable("ThrottleOverridden") - 1);
                CruiseThrottleOverridden = false;
            }
            if (CruiseRudderOverridden)
            {
                SAVControl.SetProgramVariable("JoystickOverridden", (int)SAVControl.GetProgramVariable("JoystickOverridden") - 1);
                CruiseRudderOverridden = false;
            }
            SAVControl.SetProgramVariable("PlayerThrottle", (float)SAVControl.GetProgramVariable("ThrottleInput"));
            Cruise = false;
            if (Dial_Funcon) { Dial_Funcon.SetActive(false); }
            if (HUDText_knotstarget) { HUDText_knotstarget.text = string.Empty; }
            EntityControl.SendEventToExtensions("SFEXT_O_CruiseDisabled");
        }
        public void SFEXT_O_ThrottleDropped()
        {
            if (!CruiseThrottleOverridden && Cruise)
            {
                SAVControl.SetProgramVariable("ThrottleOverridden", (int)SAVControl.GetProgramVariable("ThrottleOverridden") + 1);
                CruiseThrottleOverridden = true;
            }
        }
        public void SFEXT_O_JoystickDropped()
        {
            if (!CruiseRudderOverridden && Cruise)
            {
                SAVControl.SetProgramVariable("JoystickOverridden", (int)SAVControl.GetProgramVariable("JoystickOverridden") + 1);
                CruiseRudderOverridden = true;
            }
        }
        public void SFEXT_O_ThrottleGrabbed()
        {
            if (CruiseThrottleOverridden)
            {
                SAVControl.SetProgramVariable("ThrottleOverridden", (int)SAVControl.GetProgramVariable("ThrottleOverridden") - 1);
                CruiseThrottleOverridden = false;
            }
        }
        public void SFEXT_O_JoystickGrabbed()
        {
            if (CruiseRudderOverridden)
            {
                SAVControl.SetProgramVariable("JoystickOverridden", (int)SAVControl.GetProgramVariable("JoystickOverridden") - 1);
                CruiseRudderOverridden = false;
            }
        }
        public void SFEXT_O_LoseOwnership()
        {
            //gameObject.SetActive(false);
            //func_active = false;
            //if (Cruise)
            //{ SetCruiseOff(); }
        }
    }
}
