
using SaccFlightAndVehicles;
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;
using TMPro;

public class ATC : UdonSharpBehaviour
{
    public SaccEntity Ship;
    public Collider[] DeckDetectors;
    private bool[] IsLoaded;

    public TMP_Text LogText;

    void Start()
    {
        IsLoaded = new bool[DeckDetectors.Length]; //boolの既定値はfalse
    }

    public void RequestLanding()
    {
        //占有されていたら断る

        //占有されていなかったら

        //要請元を船のオーナーにし、
        Networking.SetOwner(Networking.LocalPlayer, Ship.gameObject);

        //船に載っているものも、要請元をオーナーにする
        for (int i = 0; i < DeckDetectors.Length; i++)
        {
            if (IsLoaded[i])
            {
                Networking.SetOwner(Networking.LocalPlayer, DeckDetectors[i].attachedRigidbody.gameObject);
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        for(int i = 0; i < DeckDetectors.Length; i++)
        {
            if (DeckDetectors[i] == other)
            {
                IsLoaded[i] = true;
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        for (int i = 0; i < DeckDetectors.Length; i++)
        {
            if (DeckDetectors[i] == other)
            {
                IsLoaded[i] = false;
            }
        }
    }

    private void Update()
    {
        if (LogText)
        {
            LogText.text = "Ship " + Networking.GetOwner(Ship.gameObject).displayName;
        }
    }
}
