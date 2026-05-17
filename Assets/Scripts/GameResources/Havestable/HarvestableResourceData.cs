using GameResources.Factory;
using UnityEngine;

namespace GameResources.Havestable
{
    [CreateAssetMenu(menuName = "GameResources/Harvestable Item Data", order = 0)]
    public class HarvestableResourceData : ResourceData
    {
        //item that is harvested from this resource
        public ResourceData resourceData;
        public GameObject resource;
        public int totalAmount;
    }
}