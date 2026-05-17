using Factory;
using GameResources.Factory;
using GameResources.Havestable;
using JetBrains.Annotations;
using Machines;
using Statistics;
using UpgradeSystem;

public class MineMachine : ProcessorMachine
{
    private HarvestableResource _cachedResource;
    [CanBeNull] private FactoryItem _itemPrefab;

    private bool _isQuitting = false;

    //as this machine spawns resources when being destroyed, we need to check if the application is closing as well
    private void OnApplicationQuit() => _isQuitting = true;
    private void OnResourceDepleted() => _cachedResource = null;
    
    protected override void Start()
    {
        base.Start();
        
        _cachedResource = FactoryManager.Instance?.GetResourceAt(gridPosition);
        
        if (_cachedResource != null)
        {
            _itemPrefab = _cachedResource?.Data.resource.GetComponent<FactoryItem>();
            _cachedResource.OnResourceFullyDestroyed += OnResourceDepleted;
            ProcessingTimer?.Start();
        }
        
    }

    protected void Update()
    {
        if (_cachedResource == null) return;
        base.Update();
    }


    protected override void OnDestroy()
    {
        if (!_isQuitting)
        {
            // Drop remaining output items into the world
            for (int i = 0; i < outputConnectors.Count; i++)
            {
                var connector = outputConnectors[i];
                if (connector.IsEmpty) continue;

                for (int j = 0; j < connector.Stack.Quantity; j++)
                {
                    var item = FactoryItemPool.Instance.Get(ProcessorMachineConfigData.fuelPrefab);
                    item.transform.position = transform.position;
                }
            }
        }

        base.OnDestroy();
    
        if (_cachedResource != null)
            _cachedResource.OnResourceFullyDestroyed -= OnResourceDepleted;
    }

    protected override void OnProcessingComplete()
    {
        //apply upgrades
        float multiplier = UpgradeManager.Instance?.GetMultiplier(UpgradeCategory) ?? 1f;
        float adjustedRate = ProcessorMachineConfigData.processRate / multiplier;
        ProcessingTimer?.SetTime(adjustedRate);
        
        if (_cachedResource == null) return;
        
        if (_itemPrefab)
        {
            TryAddOutput(0, _itemPrefab);
        }
        
        _cachedResource.DecreaseResource(1);
        StatisticsManager.Instance?.RecordProduction(_itemPrefab?.GetItemData());
        
        base.OnProcessingComplete();
    }

    protected override bool CheckBuildRequirements()
    {
        if (FactoryManager.Instance == null) return false;
        return FactoryManager.Instance.HasResourceAtWorldPosition(transform.position);
    }

    public override string GetStatusText()
    {
        if (_cachedResource == null) return "No resource";
        if (outputConnectors[0].IsBlocked) return "Output full";
        if (ProcessingTimer is { IsRunning: true }) return $"Mining {_cachedResource.Data.itemName}";
        return "Idle";
    }
}