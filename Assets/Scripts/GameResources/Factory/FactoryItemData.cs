using System.Collections.Generic;
using UnityEngine;

namespace GameResources.Factory
{
    [CreateAssetMenu(menuName = "GameResources/Factory Item Data")]
    public class FactoryItemData : ResourceData
    {
        public List<FactoryResourceType> resourceTypes;
    }
}