using UnityEngine;
using UpgradeSystem.Data;

namespace Machines.Data
{
    [CreateAssetMenu(menuName = "Machine/Standard Machine", order = 0)]
    public class MachineConfigData : ScriptableObject
    {
        [Header("Machine Settings")]
        [SerializeField] public int maxInputCapacity = 10;
        [SerializeField] public int maxOutputCapacity = 10;
        [SerializeField] public bool inputsAcceptMultipleResourceTypes = false;
        [SerializeField] public bool ignoreTargetInputSlot = false;
        
        [Header("Grid Settings")]
        public Vector2Int gridSize =  new Vector2Int(1, 1);

        [Header("Upgrades")]
        public EUpgradeCategory upgradeCategory = EUpgradeCategory.None;
    }
}