#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

public class WaterSurfaceScript : MonoBehaviour
{
    public GameObject Prefab;
    public Transform Parent;
    public int PlaneSize = 1000 * 10;
    public int PlanesPerSide = 5;

    [ContextMenu("PUT_PLANES")]
    public void PutPlanes()
    {
        int count = 1;
        int max = (int)System.Math.Ceiling(PlaneSize * (PlanesPerSide / 2f - 1) + (PlaneSize / 2));
        int min = -max;
        for (int z = min; z <= max; z += PlaneSize)
        {
            for (int x = min; x <= max; x += PlaneSize)
            {
                GameObject obj = PrefabUtility.InstantiatePrefab(Prefab) as GameObject;

                obj.name = "Plane (" + count + ")";
                count++;

                Transform tran = obj.GetComponent<Transform>();
                tran.SetParent(Parent);
                tran.localPosition = new Vector3(x, 0, z);
            }
        }
    }
}
#endif
