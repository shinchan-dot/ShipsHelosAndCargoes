
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class Billboard : UdonSharpBehaviour
{
    private void LateUpdate()
    {
        Vector3 relativePosition = transform.position - Networking.LocalPlayer.GetPosition();
        relativePosition.y = 0; //高さの違いを無視 = ピッチングさせない
        transform.rotation = Quaternion.LookRotation(relativePosition, Vector3.up);
    }
}
