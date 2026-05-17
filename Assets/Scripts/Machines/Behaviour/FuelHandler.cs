using UnityEngine;
using UpgradeSystem;
using UpgradeSystem.Data;

namespace Machines.Behaviour
{
    public class FuelHandler
    {
        private int _fuelCount;
        private readonly float _decreaseRate;
        private float _burnProgress;
        private readonly EUpgradeCategory _fuelUpgradeCategory = EUpgradeCategory.FuelConsumption;

        public bool IsEmpty => _fuelCount <= 0;
        public event System.Action OnFuelEmpty;

        public FuelHandler(float decreaseRate)
        {
            _decreaseRate = decreaseRate;
        }

        public void AddFuel(int amount = 1) => _fuelCount += amount;

        public bool HasFuel()
        {
            if (IsEmpty) OnFuelEmpty?.Invoke();
            return !IsEmpty;
        }

        public void ConsumeFuel()
        {
            //apply upgrades
            float decreaseRate = UpgradeManager.Instance?.GetMultiplier(_fuelUpgradeCategory) ?? _decreaseRate;
            
            _burnProgress += decreaseRate;
        
            while (_burnProgress >= 1f && _fuelCount > 0)
            {
                _fuelCount--;
                _burnProgress -= 1f;
            }
        }
    }
}