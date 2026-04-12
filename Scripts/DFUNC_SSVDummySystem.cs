using UdonSharp;
using UnityEngine;

namespace SaccFlightAndVehicles
{
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    public class DFUNC_SSVDummySystem : UdonSharpBehaviour
    {
        [SerializeField] UdonSharpBehaviour SAVControl;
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
        private Transform VehicleTransform;
        public bool Cruise;
        private bool func_active;
        private bool Piloting;
        private bool EngineOn;
        private bool InVR;
        private bool CruiseThrottleOverridden;
        [System.NonSerializedAttribute] public float SetSpeed;
        private Rigidbody VehicleRigidbody;
        [UdonSynced(UdonSyncMode.None)] private float CurrentSpeed; //これを同期しないとオーナー変更時に速度ゼロ扱いで急加速する

        public string LogString;

        public void SFEXT_L_EntityStart()
        {
            InVR = EntityControl.InVR;
            VehicleRigidbody = (Rigidbody)SAVControl.GetProgramVariable("VehicleRigidbody");
            VehicleTransform = EntityControl.transform;

            FloatScript.WaveHeight = Waypoints[WaypointIndex].WaveHeight;

            SAVControl.SendCustomEvent("SetEngineOn");
        }
        public void SFEXT_G_EngineOn()
        {
            EngineOn = true;
        }
        public void SFEXT_G_EngineOff()
        {
            EngineOn = false;
        }
        public void SFEXT_G_Explode()
        {
            WaypointIndex = 0;
            RequestSerialization();
            FloatScript.WaveHeight = Waypoints[WaypointIndex].WaveHeight;
            SAVControl.SendCustomEvent("SetEngineOn");
        }
        public void SFEXT_G_RespawnButton()
        {
            WaypointIndex = 0;
            RequestSerialization();
            FloatScript.WaveHeight = Waypoints[WaypointIndex].WaveHeight;
            SAVControl.SendCustomEvent("SetEngineOn");
        }
        float lastframeerror;
        void FixedUpdate()
        {
            LogString = "func_active=" + func_active;
            LogString += "\nPiloting= " + Piloting;
            LogString += "\nCruise=" + Cruise;
            LogString += "\nWaypointIndex=" + WaypointIndex;
            LogString += "\nSetSpeed=" + SetSpeed;
            LogString += "\nCurrentSpeed=" + CurrentSpeed;
            LogString += "\nWaveHeight " + Waypoints[WaypointIndex].WaveHeight + " / " + FloatScript.WaveHeight;
            LogString += "\nTaxiing=" + (bool)SAVControl.GetProgramVariable("Taxiing");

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
            }

            if (!EngineOn)
            {
                SAVControl.SendCustomEvent("SetEngineOn");
            }
            if (!Cruise)
            {
                Piloting = true;
                SetCruiseOn();
            }
            JoystickOverridden = (int)SAVControl.GetProgramVariable("JoystickOverridden");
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
            EntityControl.SendEventToExtensions("SFEXT_O_CruiseEnabled");
        }
    }
}
