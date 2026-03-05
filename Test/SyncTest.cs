
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;
using TMPro;
using System;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]

public class SyncTest : UdonSharpBehaviour
{
    public TMP_Text LogText;
    [UdonSynced] public string NowString;

    private void Update()
    {
        LogText.text = NowString;
    }

    public override void Interact()
    {
        NowString = DateTime.Now.ToString();
        RequestSerialization();
    }
}
