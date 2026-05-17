using System;
using System.Collections.Generic;
using GameResources.Factory;
using UnityEngine;

namespace UpgradeSystem.Data
{
    [Serializable]
    public struct ETierRequirement
    {
        public FactoryItemData item;
        public int requiredDeliveries;
    }

    [Serializable]
    public struct EUpgradeTier
    {
        public List<ETierRequirement> requirements;
        public float speedMultiplier;
        [Tooltip("Hub tier required before this upgrade tier becomes available. 0 = no gate.")]
        public int requiredHubTier;
    }

    public enum EUpgradeCategory
    {
        Smelting,
        AssemblerSpeed,
        MiningSpeed,
        PumpSpeed,
        ConveyorSpeed,
        ArmSpeed,
        FuelConsumption,
        HubTier,
        None
    }
    
    [CreateAssetMenu(menuName = "Machine/Upgrade Data")]
    public class UpgradeData : ScriptableObject
    {
        public string upgradeName;
        public EUpgradeCategory category;
        public List<EUpgradeTier> tiers;
    }


}