using GameResources.Factory;
using UnityEngine;

namespace Machines
{
    [System.Serializable]
    public struct ResourceStack
    {
        public FactoryItem Type;
        public int Quantity;
    }

    [System.Serializable]
    public class Connectors
    {
        public Vector2Int offset;
        public Vector2Int direction;
        public int maxCapacity = 10;
    
        public ResourceStack Stack;

        public event System.Action<FactoryItem> OnItemAdded;
        public event System.Action<FactoryItem> OnItemRemoved;
    
        public bool IsBlocked => Stack.Quantity >= maxCapacity;
        public bool IsEmpty => Stack.Quantity <= 0;
    
        public bool CanAccept(FactoryItem type)
        {
            bool sameData = Stack.Type?.GetItemData() == type?.GetItemData();
            return !IsBlocked && (IsEmpty || sameData || Stack.Quantity <= 0);
        }
    
        public void Add(FactoryItem type, int amount = 1)
        {
            Stack.Type = type;
            Stack.Quantity += amount;
            OnItemAdded?.Invoke(type);
        }
    
        public void Remove(int amount = 1)
        {
            OnItemRemoved?.Invoke(Stack.Type);
            
            Stack.Quantity = Mathf.Max(0, Stack.Quantity - amount);
            if (Stack.Quantity == 0) Stack.Type = null;
        }
    
        public void Clear()
        {
            Stack = default;
        }
    }
}