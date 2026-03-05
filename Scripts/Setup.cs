#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UdonSharpEditor;
using UnityEngine.SceneManagement;
using VRC.SDKBase.Editor.BuildPipeline;
using TMPro;
using UdonSharp;
using System.Reflection;
using SaccFlightAndVehicles;
using BestHTTP.SecureProtocol.Org.BouncyCastle.Asn1.X509;

namespace shinchan_dot
{
    [InitializeOnLoadAttribute]
    public static class PlayModeStateChanged
    {
        static PlayModeStateChanged()
        {
            EditorApplication.playModeStateChanged += SetUpSaccFlightStuff;
        }

        private static void SetUpSaccFlightStuff(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode)
            {
                SetObjectReferences.SetOtherEntities();
                EditorApplication.playModeStateChanged -= SetUpSaccFlightStuff;
            }
        }
    }
    public class SetObjectReferences : Editor, IVRCSDKBuildRequestedCallback
    {
        public int callbackOrder => 20;
        public bool OnBuildRequested(VRCSDKRequestedBuildType requestedBuildType)
        {
            Debug.Log("==== OnBuildRequested");
            SetOtherEntities();
            return true;
        }

        [MenuItem("shinchan_dot/SetReferences", false, 1000)]
        public static void SetOtherEntities()
        {
            Debug.Log("==== SetOtherEntities");

            DFUNC_LandingRequest[] dfuncs = GetAllDFUNCLandingRequest().ToArray();
            foreach(DFUNC_LandingRequest dfunc in dfuncs)
            {
                //é©êgÇÃêeEntityÇíTÇ∑
                SaccEntity dfuncEntity = null;
                Transform searchTransform = dfunc.transform;
                while (searchTransform)
                {
                    if (searchTransform.GetComponent<SaccEntity>())
                    {
                        dfuncEntity = searchTransform.GetComponent<SaccEntity>();
                        break;
                    }
                    searchTransform = searchTransform.parent;
                }

                List<SaccEntity> SEs = GetSaccEntitys();

                foreach (SaccEntity se in SEs)
                {
                    //é©êgÇèúÇ≠
                    if (se.gameObject == dfuncEntity.gameObject)
                    {
                        SEs.Remove(se);
                        break;
                    }
                }

                dfunc.OtherEntities = SEs.ToArray();

                PrefabUtility.RecordPrefabInstancePropertyModifications(dfunc);
                EditorUtility.SetDirty(dfunc);
            }
        }
        static List<DFUNC_LandingRequest> GetAllDFUNCLandingRequest()
        {
            var ls = new List<DFUNC_LandingRequest>();
            foreach (GameObject g in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                var objs = g.GetComponentsInChildren<DFUNC_LandingRequest>(true);
                ls.AddRange(objs);
            }
            return ls;
        }
        static List<SaccEntity> GetSaccEntitys()
        {
            var ls = new List<SaccEntity>();
            foreach (GameObject g in SceneManager.GetActiveScene().GetRootGameObjects())
            {
                SaccEntity[] entities = g.GetComponentsInChildren<SaccEntity>(true);

                foreach(SaccEntity e in entities)
                {
                    if (e.name != "SS-1")
                    {
                        ls.Add(e);
                    }
                }
                //ls.AddRange(objs);
            }
            return ls;
        }
    }

    public class MenuTest : EditorWindow
    {
        [MenuItem("MenuTest/Create Stick Displays (Selected)", false, 2)]
        static void CreateDisplays()
        {
        }
    }
}
#endif