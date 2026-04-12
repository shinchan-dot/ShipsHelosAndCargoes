
using SaccFlightAndVehicles;
using TMPro;
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class DebugLog : UdonSharpBehaviour
{
    public TMP_Text DebugLogText;
    public SaccEntity DDG51_Entity;
    public SaccSeaVehicle DDG51_SeaVehicle;
    public DFUNC_SSVDummySystem DDG51_Dummy;
    public Collider DDG51_OnBoardCollider;
    public SaccRadioZone DDG51_RadioZone;
    public SAV_Radio R5_0_Radio;
    public GameObject Cargo1;

    void Start()
    {
        
    }

    private void Update()
    {
        DebugLogText.text = "";
        DebugLogText.text += "DDG51";
        DebugLogText.text += "\nSaccEntity Owner=" + Networking.GetOwner(DDG51_Entity.gameObject).displayName;
        DebugLogText.text += "\nSaccEntity.Using=" + DDG51_Entity.Using;
        DebugLogText.text += "\nSaccEntity.Occupied=" + DDG51_Entity.Occupied;
        DebugLogText.text += "\nSaccEntity.PlayersInside=" + DDG51_Entity.PlayersInside;
        DebugLogText.text += "\nSaccEntity._dead=" + DDG51_Entity._dead;
        DebugLogText.text += "\nSaccSeaVehicle.EngineOn=" + DDG51_SeaVehicle.EngineOn;
        DebugLogText.text += "\n";
        DebugLogText.text += "\nDummy";
        DebugLogText.text += "\n" + DDG51_Dummy.LogString;
        DebugLogText.text += "\n";
        DebugLogText.text += "\nOnBoardCollider owner=" + Networking.GetOwner(DDG51_OnBoardCollider.gameObject).displayName;
        //DebugLogText.text += "\n";
        //DebugLogText.text += "\nDDG51 RadioZone Channnel=" + DDG51_RadioZone.Channel;
        //DebugLogText.text += "\nR-5(0) Radio Channnel=" + R5_0_Radio.Channel;
        DebugLogText.text += "\n";
        DebugLogText.text += "\nCargo1 owner=" + Networking.GetOwner(Cargo1).displayName;
    }
}
