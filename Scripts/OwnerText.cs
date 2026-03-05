using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;
using UnityEngine.UI;
using TMPro;

public class OwnerText : UdonSharpBehaviour
{
    public GameObject Object;
    public TMP_Text Text;

    private void Update()
    {
        VRCPlayerApi player = Networking.GetOwner(Object);
        Text.text = player.displayName;
    }
}
