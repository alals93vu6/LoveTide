using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FishCatalog : MonoBehaviour
{
    [SerializeField] public List<FishItem> fishDatas;

    public FishItem GetFishData(int level)
    {
        switch (level)
        {
            case 1:
                return fishDatas[0];
            case 2:
                return fishDatas[1];
            case 3:
                return fishDatas[2];
            default:
                return null; 
        }
    }
}
