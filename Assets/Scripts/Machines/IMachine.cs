using System.Collections.Generic;
using GameResources;
using GameResources.Factory;
using UnityEngine;
using UpgradeSystem.Data;

namespace Machines
{
    public interface IMachine
    {
        Vector2Int GridPosition { get; set; }
        List<Connectors> OutputConnectors { get; }
        List<Connectors> InputConnectors { get; }
        Transform Transform { get; }
        Vector2Int GridSize { get; }
        bool DebugLog { get; }
        bool IsActive { get; }
        bool BuildRequirements { get; }
        bool IgnoreTargetInputSlot { get; }

        void Action();
        bool HasValidInputSlot(Vector2Int direction, out int slotIndex);

        bool TryAddInput(int slotIndex, FactoryItem itemData, int amount = 1);
        bool TryAddOutput(int slotIndex, FactoryItem itemData, int amount = 1);
        void RemoveInput(int slotIndex, int amount = 1);
        void RemoveOutput(int slotIndex, int amount = 1);
    }
}