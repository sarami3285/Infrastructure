using UdonSharp;
using UnityEngine;

public class MiniatureBuilding : UdonSharpBehaviour
{
    // Inspectorで設定: 1=家, 2=発電所
    public int buildingType = 1;

    // ミニチュアが掴めるように、VRC_Pickup, VRC_ObjectSync, Collider が必要です。
}