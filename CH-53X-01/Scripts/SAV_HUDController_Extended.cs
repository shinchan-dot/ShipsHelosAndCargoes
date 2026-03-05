using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;
using UnityEngine.UI;
using SaccFlightAndVehicles;

namespace shinchan_dot.CH_53X_01
{
    public enum VI_LimitMode
    {
        None = 0,
        Limit = 1,
        LimitFlash = 2,
    }

    public enum Speed_Type
    {
        GroundSpeed = 0,
        AirSpeed = 1,
    }

    public enum Alt_Type
    {
        SeaLevel = 0,
        Radar = 1,
    }

    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class SAV_HUDController_Extended : UdonSharpBehaviour
    {
        // public
        [Header("Basic Settings")]
        [Tooltip("Transform of the pilot seat's target eye position, HUDController is automatically moved to this position in Start() to ensure perfect alignment. Not required")]
        public Transform PilotSeatAdjusterTarget;
        public UdonSharpBehaviour SAVControl;
        [Tooltip("Interval time of update (second)")]
        public float TextUpdateInterval = 0.3f;
        [Tooltip("Subtract this many meters from radar altitude to match 0 to the bottom of the vehicle")]
        public float RadarAltitudeOffset = 1.5f;
        [Tooltip("Speed type that is displayed in speed scale indicator.")]
        public Speed_Type SpeedType = Speed_Type.GroundSpeed;
        [Tooltip("Altitude type that is displayed in altitude scale indicator.")]
        public Alt_Type AltitudeType = Alt_Type.SeaLevel;
        // Velocity Vector
        [Tooltip("Min speed that velocity indicator start moving (HUD value)")]
        public float VelocityIndicatorMinSpeed = 4;
        [Tooltip("Limit velocity indicator move")]
        public VI_LimitMode VelocityIndicatorLimit = VI_LimitMode.None;
        [Tooltip("Limitation angle of velocity indicator move")]
        public float VelocityIndicatorLimitAngle = 10;
        [Tooltip("Angle that velocity indicator flash")]
        public float VelocityIndicatorFlashAngle = 10;
        [Tooltip("velocity indicator flash count per second")]
        public float VelocityIndicatorFlashPerSecond = 5;
        [Tooltip("ADI will follow velocity indicator")]
        public bool ADIUncage = true;
        // E-bracket
        [Tooltip("Proper AOA Angle")]
        public float ProperAoAAngle = 5;
        public float MaxDeltaAngle_EBracket = 2;
        //Helicopter
        [Tooltip("Min speed switch to Cruse mode from Hover mode (HUD value)")]
        public float ModeSwitchSpeed = 30;
        [Tooltip("Hide normal velocity indicator in Hover mode")]
        public bool HideVelocityIndicatorInHover = false;
        [Tooltip("Hide velocity indicator arrow in Cruse mode")]
        public bool HideVelocityIndicatorArrowInCruse = false;
        [Tooltip("Max speed that arrow will indicate in Hover mode (HUD value)")]
        public float VelocityIndicatorArrowMaxSpeed = 10;
        [Tooltip("Max speed that climb indicator can display (HUD value)")]
        public float ClimbRateIndicatorMaxSpeed = 1000;
        //====
        public Transform RadarAltimeterAntenna;
        public LayerMask RadarAltimeterLayer;
        public float RadarAltimeterMax = 30.48f;
        //====


        [Header("Display Settings")]
        [Tooltip("Hud element that shows yaw angle")]
        public GameObject HeadingIndicatorShader;
        [Tooltip("Hud element that shows pitch angle")]
        public GameObject ADIShader;
        [Tooltip("Hud element that points toward the gruond")]
        public Transform DownIndicator;
        [Tooltip("Hud element that shows roll angle (Eastern type)")]
        public Transform RollIndicator;
        [Tooltip("Hud element that displays pitch (Eastern type)")]
        public GameObject PitchIndicatorShader;
        [Tooltip("Hud element that displays speed by scale")]
        public GameObject SpeedIndicatorShader;
        [Tooltip("Hud element that displays altitude by scale")]
        public GameObject AltitudeIndicatorShader;
        [Tooltip("Hud element that shows vehicle's direction of movement")]
        public Transform VelocityIndicator;
        public GameObject VelocityIndicatorDisabled;
        public Transform VelocityIndicatorArrow;
        public Transform EBracketIndicator;
        [Tooltip("Hud element that shows climb rate")]
        public Transform ClimbRateIndicator;
        [Tooltip("Local distance projected forward for objects that move dynamically, only adjust if the hud is moved forward in order to make it appear smaller")]
        public float distance_from_head = 1.333f;
        //====
        public Transform RadarAltimeterPointer;
        //====

        [Header("Text Settings")]
        public Text HUDText_G;
        public Text HUDText_maxG;
        public Text HUDText_mach;
        public Text HUDText_altitude;
        public Text HUDText_radaraltitude;
        public Text HUDText_climbrate;
        public Text HUDText_speed;
        public Text HUDText_airspeed;
        public Text HUDText_angleofattack;
        [Tooltip("HUD element that shows vehicle heading")]
        public Text HUDText_vehicleheading;
        public bool Zeropad_vehicleheading = true;
        [Tooltip("HUD element that shows pitch angle (Eastern type)")]
        public Text HUDText_pitch;

        [Header("Unit Settings")]
        [Tooltip("Meters * (default=feet)")]
        public float AltitudeConversion = 3.28084f;
        [Tooltip("Meters * (default=knots)")]
        public float SpeedConversion = 1.9438445f;

        // public(Hide)

        //private
        VRCPlayerApi localPlayer;
        private SaccEntity EntityControl;
        private Transform CenterOfMass;
        private float maxGs = 0f;
        private float check = 0;
        private float SeaLevel;
        private Vector3 Vel_Lerper;
        private float Vel_UpdateInterval;
        private float Vel_UpdateTime;
        private Vector3 Vel_PredictedCurVel;
        private Vector3 Vel_LastCurVel;
        private Vector3 Vel_NormalizedExtrapDir;

        private MaterialPropertyBlock matBlock_Heading = null;
        private MaterialPropertyBlock matBlock_ADI = null;
        private MaterialPropertyBlock matBlock_Pitch = null;
        private MaterialPropertyBlock matBlock_Speed = null;
        private MaterialPropertyBlock matBlock_Altitude = null;
        private MaterialPropertyBlock matBlock_EBracket = null;

        private MeshRenderer render_Heading;
        private MeshRenderer render_ADI;
        private MeshRenderer render_Pitch;
        private MeshRenderer render_Speed;
        private MeshRenderer render_Altitude;
        private MeshRenderer render_EBracket;

        private float secondForflash = 0;

        private void Start()
        {

            EntityControl = (SaccEntity)SAVControl.GetProgramVariable("EntityControl");

            if (PilotSeatAdjusterTarget)
            {
                transform.position = PilotSeatAdjusterTarget.position;
            }

            SeaLevel = (float)SAVControl.GetProgramVariable("SeaLevel");
            CenterOfMass = EntityControl.CenterOfMass;

            localPlayer = Networking.LocalPlayer;

            // Get shaders
            if (HeadingIndicatorShader)
            {
                render_Heading = HeadingIndicatorShader.GetComponent<MeshRenderer>();
                matBlock_Heading = new MaterialPropertyBlock();
                matBlock_Heading.SetFloat("_Heading", 0f);
                render_Heading.SetPropertyBlock(matBlock_Heading);
            }
            if (ADIShader)
            {
                render_ADI = ADIShader.GetComponent<MeshRenderer>();
                matBlock_ADI = new MaterialPropertyBlock();
                matBlock_ADI.SetFloat("_Elevation", 0f);
                matBlock_ADI.SetFloat("_Roll", 0f);
                matBlock_ADI.SetFloat("_Yaw", 0f);
                render_ADI.SetPropertyBlock(matBlock_ADI);
            }
            if (PitchIndicatorShader)
            {
                render_Pitch = PitchIndicatorShader.GetComponent<MeshRenderer>();
                matBlock_Pitch = new MaterialPropertyBlock();
                matBlock_Pitch.SetFloat("_Elevation", 0f);
                matBlock_Pitch.SetFloat("_Roll", 0f);
                matBlock_Pitch.SetFloat("_Yaw", 0f);
                render_Pitch.SetPropertyBlock(matBlock_Pitch);
            }
            if (SpeedIndicatorShader)
            {
                render_Speed = SpeedIndicatorShader.GetComponent<MeshRenderer>();
                matBlock_Speed = new MaterialPropertyBlock();
                matBlock_Speed.SetFloat("_Value", 0f);
                render_Speed.SetPropertyBlock(matBlock_Speed);
            }
            if (AltitudeIndicatorShader)
            {
                render_Altitude = AltitudeIndicatorShader.GetComponent<MeshRenderer>();
                matBlock_Altitude = new MaterialPropertyBlock();
                matBlock_Altitude.SetFloat("_Value", 0f);
                render_Altitude.SetPropertyBlock(matBlock_Altitude);
            }
            if (EBracketIndicator)
            {
                render_EBracket = EBracketIndicator.gameObject.GetComponent<MeshRenderer>();
                matBlock_EBracket = new MaterialPropertyBlock();
                matBlock_EBracket.SetFloat("_Distance", distance_from_head);
                matBlock_EBracket.SetFloat("_MaxAngle", MaxDeltaAngle_EBracket);
                render_EBracket.SetPropertyBlock(matBlock_EBracket);
            }
        }
        private void OnEnable()
        {
            maxGs = 0f;
        }
        private void LateUpdate()
        {
            // Calculate velocity vector
            Vector3 VelocityVec = CalcVelocityVec();

            // Angle between foward vector and velocity
            float AngleDiff = Vector3.Angle(transform.forward, VelocityVec);
            Vector3 VelocityVecLimit = VelocityVec;
            if (AngleDiff > VelocityIndicatorLimitAngle)
            {
                Vector3 VelVec2D = Vector3.ProjectOnPlane(VelocityVec, transform.forward);
                VelocityVecLimit = transform.forward + Mathf.Tan(Mathf.Deg2Rad * VelocityIndicatorLimitAngle) * VelVec2D.normalized;
                VelocityVecLimit *= VelocityVec.magnitude;
            }

            Vector3 VehicleEuler = EntityControl.transform.rotation.eulerAngles;

            // Calculate speed
            float SpeedGround = (float)SAVControl.GetProgramVariable("Speed");
            float SpeedAir = (float)SAVControl.GetProgramVariable("AirSpeed");

            // Calculate altitude
            float AltSeaLevel = CenterOfMass.position.y - SeaLevel;
            float AltRadar = 1e+10f;
            RaycastHit alt;
            //====
            //if (Physics.Raycast(CenterOfMass.position, Vector3.down, out alt, Mathf.Infinity, 2065 /* Default, Water and Environment */, QueryTriggerInteraction.Collide))
            //{
            //AltRadar = alt.distance - RadarAltitudeOffset;
            //}
            if (RadarAltimeterAntenna && Physics.Raycast(RadarAltimeterAntenna.position, Vector3.down, out alt, RadarAltimeterMax, RadarAltimeterLayer, QueryTriggerInteraction.Collide))
            {
                AltRadar = alt.distance - RadarAltitudeOffset;
            }
            else
            {
                AltRadar = -1;
            }
            //====

            // Velocity indicator
            SetVelocityIndicator(VelocityVec, VelocityVecLimit);

            // Climb rate indicator
            SetClimbRateIndicator();

            // Heading indicator
            SetHeadingIndicator(VehicleEuler.y);

            // ADI
            SetADI(-VehicleEuler.x, VehicleEuler.z, VelocityVecLimit);

            // Pitch indicator
            SetPitchIndicator(-VehicleEuler.x);

            // Down indicator
            SetDownIndicator(VehicleEuler.z);

            // Roll indicator
            SetRollIndicator(VehicleEuler.z);

            // Scale indicators
            SetSpeedIndicator(SpeedGround, SpeedAir);
            SetAltitudeIndicator(AltSeaLevel, AltRadar);

            // Update text
            if (check > TextUpdateInterval)//update text
            {
                SetTexts(VehicleEuler.y, SpeedGround, SpeedAir, AltSeaLevel, AltRadar);

                check = 0;
            }
            check += Time.smoothDeltaTime;
        }

        private Vector3 CalcVelocityVec()
        {
            Vector3 VelVec = Vector3.zero;

            Vector3 currentvel = (Vector3)SAVControl.GetProgramVariable("CurrentVel");

            if (currentvel.magnitude < VelocityIndicatorMinSpeed / SpeedConversion)
            {
                //straight front instead of spazzing out when moving very slow
                currentvel = transform.forward * VelocityIndicatorMinSpeed / SpeedConversion;
            }

            if ((bool)SAVControl.GetProgramVariable("IsOwner"))
            {
                VelVec = currentvel;
            }
            else
            {
                //extrapolate CurrentVel and lerp towards it to smooth out the velocity indicator of non-owners
                if (currentvel != Vel_LastCurVel)
                {
                    float tim = Time.time;
                    Vel_UpdateInterval = tim - Vel_UpdateTime;
                    Vel_NormalizedExtrapDir = (currentvel - Vel_LastCurVel) * (1 / Vel_UpdateInterval);
                    Vel_LastCurVel = currentvel;
                    Vel_UpdateTime = tim;
                }
                Vel_PredictedCurVel = currentvel + (Vel_NormalizedExtrapDir * (Time.time - Vel_UpdateTime));
                Vel_Lerper = Vector3.Lerp(Vel_Lerper, Vel_PredictedCurVel, 9f * Time.smoothDeltaTime);
                VelVec = Vel_Lerper;
            }

            return VelVec;
        }

        //====
        public Vector3 VelVec2D;
        public Vector3 Forward;
        public Vector3 ArrowlocalEulerAngles;
        //====
        private void SetVelocityIndicator(Vector3 VelVec, Vector3 VelVecLimit)
        {
            // Projected Velocity Vector
            //====
            //Vector3 VelVec2D = Vector3.ProjectOnPlane(VelVec, transform.forward);
            //====

            // Mode switch flag for helicopter
            bool modeSwitchHeli = VelVec.magnitude * SpeedConversion > ModeSwitchSpeed;

            //Velocity indicator
            if (VelocityIndicator)
            {
                VelocityIndicator.position = transform.position + VelVec;

                // Angle between foward vector and velocity
                float AngleDiff = Vector3.Angle(transform.forward, VelVec);

                // Range limitation of Velocity indicator
                if (VelocityIndicatorLimit != VI_LimitMode.None)
                {
                    if (AngleDiff > VelocityIndicatorLimitAngle)
                    {
                        VelocityIndicator.position = transform.position + VelVecLimit;

                        if (VelocityIndicatorDisabled)
                        { VelocityIndicatorDisabled.SetActive(true); }
                    }
                    else
                    {
                        if (VelocityIndicatorDisabled)
                        { VelocityIndicatorDisabled.SetActive(false); }
                    }
                }

                // Set transform
                VelocityIndicator.localPosition = VelocityIndicator.localPosition.normalized * distance_from_head;
                VelocityIndicator.rotation = Quaternion.LookRotation(VelocityIndicator.position - gameObject.transform.position, gameObject.transform.up);//This makes it face the pilot.

                // Flash when out of limit
                if (VelocityIndicatorLimit == VI_LimitMode.LimitFlash)
                {
                    if (AngleDiff > VelocityIndicatorFlashAngle)
                    {
                        if (secondForflash >= 1.0f / (2 * VelocityIndicatorFlashPerSecond))
                        {
                            // Toggle active
                            VelocityIndicator.gameObject.SetActive(!VelocityIndicator.gameObject.activeSelf);
                            secondForflash = 0f;
                        }
                        secondForflash += Time.smoothDeltaTime;
                    }
                    else
                    {
                        VelocityIndicator.gameObject.SetActive(true);
                    }
                }

                //E-bracket
                if (EBracketIndicator && EBracketIndicator.parent.gameObject.activeSelf)
                {
                    Vector3 ProjVel = new Vector3(VelocityIndicator.localPosition.x, 0, VelocityIndicator.localPosition.z);  // Projected Vel (to wing plane)
                    float AoAAngle = Mathf.Rad2Deg * Mathf.Atan2(-VelocityIndicator.localPosition.y, ProjVel.magnitude);
                    float DeltaAngle = ProperAoAAngle - AoAAngle;

                    Vector3 EVec = VelVec;
                    Quaternion ERot = Quaternion.AngleAxis(DeltaAngle, Vector3.Cross(VelVec.normalized, transform.up));
                    EVec = ERot * EVec;
                    EBracketIndicator.position = transform.position + EVec;

                    float AngleDiff_e = Vector3.Angle(transform.forward, EVec);
                    if (AngleDiff_e > VelocityIndicatorLimitAngle)
                    {
                        EBracketIndicator.gameObject.SetActive(false);
                    }
                    else
                    {
                        EBracketIndicator.gameObject.SetActive(true);
                    }

                    EBracketIndicator.localPosition = EBracketIndicator.localPosition.normalized * distance_from_head;
                    EBracketIndicator.rotation = Quaternion.LookRotation(EBracketIndicator.position - gameObject.transform.position, gameObject.transform.up);//This makes it face the pilot.
                }

                if (HideVelocityIndicatorInHover)
                {
                    VelocityIndicator.gameObject.SetActive(modeSwitchHeli);
                }
            }

            // Velocity indicator arrow
            if (VelocityIndicatorArrow)
            {
                //====
                VelVec2D = new Vector3(VelVec.x, 0, VelVec.z);
                //====
                Vector3 ArrowLocalScale = VelocityIndicatorArrow.localScale;
                ArrowLocalScale.y = Mathf.Min(1.0f, VelVec2D.magnitude * SpeedConversion / VelocityIndicatorArrowMaxSpeed);
                VelocityIndicatorArrow.localScale = ArrowLocalScale;
                //====
                Forward = new Vector3(EntityControl.transform.forward.x, 0, EntityControl.transform.forward.z);
                //VelocityIndicatorArrow.localRotation = Quaternion.Euler(new Vector3(0,0, Vector3.SignedAngle(transform.up, VelVec2D, transform.forward)));
                ArrowlocalEulerAngles = VelocityIndicatorArrow.localEulerAngles;
                ArrowlocalEulerAngles.y = 0;
                ArrowlocalEulerAngles.z = -Vector3.SignedAngle(Forward, VelVec2D, Vector3.up);
                VelocityIndicatorArrow.localRotation = Quaternion.Euler(ArrowlocalEulerAngles);
                //VelocityIndicatorArrow.localRotation = Quaternion.AngleAxis(-Vector3.SignedAngle(EntityControl.transform.forward, VelVec2D, Vector3.up), VelocityIndicatorArrow.transform.up);
                //====

                if (HideVelocityIndicatorArrowInCruse)
                {
                    VelocityIndicatorArrow.gameObject.SetActive(!modeSwitchHeli);
                }
            }
        }

        private void SetClimbRateIndicator()
        {
            if (ClimbRateIndicator)
            {
                float climbRate = ((Vector3)SAVControl.GetProgramVariable("CurrentVel")).y * 60 * AltitudeConversion;
                Vector3 localScale = ClimbRateIndicator.localScale;
                localScale.y = Mathf.Sign(climbRate) * Mathf.Min(1.0f, Mathf.Abs(climbRate / ClimbRateIndicatorMaxSpeed));
                ClimbRateIndicator.localScale = localScale;
            }
        }

        private void SetHeadingIndicator(float heading)
        {
            if (HeadingIndicatorShader)
            {
                matBlock_Heading.SetFloat("_Heading", heading);
                render_Heading.SetPropertyBlock(matBlock_Heading);
            }
        }

        private void SetADI(float elevation, float roll, Vector3 VelVecLimit)
        {
            if (ADIShader)
            {
                // Limit -180 < elevation < 180
                if (elevation < 0) elevation += 360;
                if (elevation > 180) elevation -= 360;
                matBlock_ADI.SetFloat("_Elevation", elevation);
                matBlock_ADI.SetFloat("_Roll", roll);

                if (VelocityIndicator && ADIUncage)
                {
                    Vector3 ProjVec = Vector3.ProjectOnPlane(VelVecLimit, transform.forward);
                    Vector3 UpVec = Vector3.ProjectOnPlane(Vector3.up, transform.forward);
                    Vector3 ShiftVec = Vector3.ProjectOnPlane(ProjVec, UpVec);
                    float AngleMove = Vector3.SignedAngle(transform.forward, ShiftVec + (VelVecLimit - ProjVec), Vector3.up);

                    matBlock_ADI.SetFloat("_Yaw", AngleMove);
                }

                render_ADI.SetPropertyBlock(matBlock_ADI);
            }
        }

        private void SetPitchIndicator(float pitch)
        {
            if (PitchIndicatorShader)
            {
                if (pitch < 0) pitch += 360;
                if (pitch > 180) pitch -= 360;
                matBlock_Pitch.SetFloat("_Elevation", pitch);
                render_Pitch.SetPropertyBlock(matBlock_Pitch);
            }
        }

        private void SetDownIndicator(float roll)
        {
            if (DownIndicator)
            {
                DownIndicator.localRotation = Quaternion.Euler(new Vector3(0, 0, -roll));
            }
        }

        private void SetRollIndicator(float roll)
        {
            if (RollIndicator)
            {
                RollIndicator.localRotation = Quaternion.Euler(new Vector3(0, 0, roll));
            }
        }

        private void SetSpeedIndicator(float SpeedGround, float SpeedAir)
        {
            if (SpeedIndicatorShader)
            {
                if (SpeedType == Speed_Type.GroundSpeed)
                {
                    matBlock_Speed.SetFloat("_Value", SpeedGround * SpeedConversion);
                }
                else
                {
                    matBlock_Speed.SetFloat("_Value", SpeedAir * SpeedConversion);
                }
                render_Speed.SetPropertyBlock(matBlock_Speed);
            }
        }

        private void SetAltitudeIndicator(float AltSeaLevel, float AltRadar)
        {
            if (AltitudeIndicatorShader)
            {
                if (AltitudeType == Alt_Type.SeaLevel)
                {
                    matBlock_Altitude.SetFloat("_Value", AltSeaLevel * AltitudeConversion);
                }
                else
                {
                    matBlock_Altitude.SetFloat("_Value", AltRadar * AltitudeConversion);
                }
                render_Altitude.SetPropertyBlock(matBlock_Altitude);
            }

            //====
            // Radar Altitude
            if (RadarAltimeterPointer && AltRadar >= 0)
            {
                RadarAltimeterPointer.gameObject.SetActive(true);
                Vector3 p = RadarAltimeterPointer.localPosition;
                float y = AltRadar / RadarAltimeterMax - 0.5f;
                RadarAltimeterPointer.localPosition = new Vector3(p.x, y, p.z);
            }
            else
            {
                RadarAltimeterPointer.gameObject.SetActive(false);
            }
            //====
        }

        private void SetTexts(float heading, float SpeedGround, float SpeedAir, float AltSeaLevel, float AltRadar)
        {
            float VertG = (float)SAVControl.GetProgramVariable("VertGs");
            if (HUDText_G)
            {
                HUDText_G.text = VertG.ToString("F1");
            }
            if (HUDText_maxG)
            {
                if (Mathf.Abs(maxGs) < Mathf.Abs(VertG))
                { maxGs = VertG; }
                HUDText_maxG.text = maxGs.ToString("F1");
            }

            if (HUDText_mach)
            {
                HUDText_mach.text = (SpeedAir / 343f).ToString("F2");
            }

            if (HUDText_altitude)
            {
                HUDText_altitude.text = (AltSeaLevel * AltitudeConversion).ToString("F0");
            }

            if (HUDText_radaraltitude)
            {
                //====
                //if (AltRadar < 1e+9f)
                if (AltRadar >= 0)
                //====
                {
                    //====
                    HUDText_radaraltitude.text = (AltRadar * AltitudeConversion).ToString("F0");
                    //HUDText_radaraltitude.text = AltRadar.ToString("F2") + "\n" + RadarAltitudeMax.ToString("F2") + "\n" + (AltRadar / RadarAltitudeMax).ToString("F2");
                    //====
                }
                else
                {
                    HUDText_radaraltitude.text = string.Empty;
                }
            }

            if (HUDText_climbrate)
            {
                HUDText_climbrate.text = (((Vector3)SAVControl.GetProgramVariable("CurrentVel")).y * 60 * AltitudeConversion).ToString("F0");
            }

            if (HUDText_speed)
            {
                HUDText_speed.text = (SpeedGround * SpeedConversion).ToString("F0");
            }

            if (HUDText_airspeed)
            {
                HUDText_airspeed.text = (SpeedAir * SpeedConversion).ToString("F0");
            }

            if (HUDText_angleofattack)
            {
                if (SpeedGround < 2)
                {
                    HUDText_angleofattack.text = System.String.Empty;
                }
                else
                {
                    HUDText_angleofattack.text = ((float)SAVControl.GetProgramVariable("AngleOfAttack")).ToString("F0");
                }
            }

            if (HUDText_vehicleheading)
            {
                if (heading < 0) heading += 360;
                // zero padding
                if (Zeropad_vehicleheading)
                {
                    HUDText_vehicleheading.text = ((int)heading).ToString("D3");
                }
                else
                {
                    HUDText_vehicleheading.text = heading.ToString("F0");
                }
            }
        }
    }
}