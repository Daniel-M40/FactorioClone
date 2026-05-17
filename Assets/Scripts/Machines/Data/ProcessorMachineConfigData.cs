using GameResources.Factory;
using UnityEngine;

namespace Machines.Data
{
    [CreateAssetMenu(menuName = "Machine/Processor Machine")]
    public class ProcessorMachineConfigData : MachineConfigData
    {
        [Header("Processor Settings")]
        [SerializeField] public float processRate = 1f;
        [SerializeField] public float fuelDecreaseRate = 0.1f;
        [SerializeField] public int startingFuel = 5;
        [SerializeField] public FactoryItem fuelPrefab;
    }
}