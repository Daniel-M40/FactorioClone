using System.Collections.Generic;
using GameResources.Factory;
using NUnit.Framework;
using UnityEngine;
using UpgradeSystem;
using UpgradeSystem.Data;

namespace Tests.Editor.Tests.Editor
{
public class UpgradeManagerTests
{
    [Test]
    public void GetMultiplier_ReturnsOne_ByDefault()
    {
        var go = new GameObject();
        var manager = go.AddComponent<UpgradeManager>();
        Assert.AreEqual(1f, manager.GetMultiplier(EUpgradeCategory.Smelting), 0.001f);
        Object.DestroyImmediate(go);
    }

    [Test]
    public void GetDeliveryCount_ReturnsZero_ByDefault()
    {
        var go = new GameObject();
        var manager = go.AddComponent<UpgradeManager>();
        var itemData = ScriptableObject.CreateInstance<FactoryItemData>();
        Assert.AreEqual(0, manager.GetDeliveryCount(itemData));
        Object.DestroyImmediate(go);
        Object.DestroyImmediate(itemData);
    }

    [Test]
    public void RecordDelivery_IncreasesCount()
    {
        var go = new GameObject();
        var manager = go.AddComponent<UpgradeManager>();
        var itemData = ScriptableObject.CreateInstance<FactoryItemData>();
        manager.RecordDelivery(itemData, 5);
        Assert.AreEqual(5, manager.GetDeliveryCount(itemData));
        manager.RecordDelivery(itemData, 3);
        Assert.AreEqual(8, manager.GetDeliveryCount(itemData));
        Object.DestroyImmediate(go);
        Object.DestroyImmediate(itemData);
    }

    [Test]
    public void CurrentHubTier_StartsAtZero()
    {
        var go = new GameObject();
        var manager = go.AddComponent<UpgradeManager>();
        Assert.AreEqual(0, manager.CurrentHubTier);
        Object.DestroyImmediate(go);
    }

    [Test]
    public void HubTier_IncrementsWhenRequirementsMet()
    {
        var go = new GameObject();
        var manager = go.AddComponent<UpgradeManager>();

        var ironIngot = ScriptableObject.CreateInstance<FactoryItemData>();
        ironIngot.name = "Iron Ingot";

        var hubUpgrade = ScriptableObject.CreateInstance<UpgradeData>();
        hubUpgrade.category = EUpgradeCategory.HubTier;
        hubUpgrade.tiers = new List<EUpgradeTier>
        {
            new EUpgradeTier
            {
                requirements = new List<ETierRequirement>
                    { new ETierRequirement { item = ironIngot, requiredDeliveries = 10 } },
                speedMultiplier = 1f,
                requiredHubTier = 0
            }
        };

        SetPrivateUpgrades(manager, new List<UpgradeData> { hubUpgrade });

        Assert.AreEqual(0, manager.CurrentHubTier);
        manager.RecordDelivery(ironIngot, 10);
        Assert.AreEqual(1, manager.CurrentHubTier);

        Object.DestroyImmediate(go);
        Object.DestroyImmediate(ironIngot);
        Object.DestroyImmediate(hubUpgrade);
    }

    [Test]
    public void HubGating_BlocksUpgradeTierUntilHubTierMet()
    {
        var go = new GameObject();
        var manager = go.AddComponent<UpgradeManager>();

        var ironIngot = ScriptableObject.CreateInstance<FactoryItemData>();
        ironIngot.name = "Iron Ingot";
        var copperWire = ScriptableObject.CreateInstance<FactoryItemData>();
        copperWire.name = "Copper Wire";

        var hubUpgrade = ScriptableObject.CreateInstance<UpgradeData>();
        hubUpgrade.category = EUpgradeCategory.HubTier;
        hubUpgrade.tiers = new List<EUpgradeTier>
        {
            new EUpgradeTier
            {
                requirements = new List<ETierRequirement>
                    { new ETierRequirement { item = ironIngot, requiredDeliveries = 10 } },
                speedMultiplier = 1f,
                requiredHubTier = 0
            }
        };

        var miningUpgrade = ScriptableObject.CreateInstance<UpgradeData>();
        miningUpgrade.category = EUpgradeCategory.MiningSpeed;
        miningUpgrade.tiers = new List<EUpgradeTier>
        {
            new EUpgradeTier
            {
                requirements = new List<ETierRequirement>
                    { new ETierRequirement { item = copperWire, requiredDeliveries = 5 } },
                speedMultiplier = 1.5f,
                requiredHubTier = 1
            }
        };

        SetPrivateUpgrades(manager, new List<UpgradeData> { hubUpgrade, miningUpgrade });

        // Deliver copper wire — mining requirement met but hub gate blocks it
        manager.RecordDelivery(copperWire, 5);
        Assert.AreEqual(1f, manager.GetMultiplier(EUpgradeCategory.MiningSpeed), 0.001f);
        Assert.IsTrue(manager.IsNextTierHubGated(miningUpgrade));

        // Now satisfy hub tier 1
        manager.RecordDelivery(ironIngot, 10);
        Assert.AreEqual(1, manager.CurrentHubTier);
        Assert.AreEqual(1.5f, manager.GetMultiplier(EUpgradeCategory.MiningSpeed), 0.001f);
        Assert.IsFalse(manager.IsNextTierHubGated(miningUpgrade));

        Object.DestroyImmediate(go);
        Object.DestroyImmediate(ironIngot);
        Object.DestroyImmediate(copperWire);
        Object.DestroyImmediate(hubUpgrade);
        Object.DestroyImmediate(miningUpgrade);
    }

    [Test]
    public void IsNextTierHubGated_ReturnsFalse_WhenNoGate()
    {
        var go = new GameObject();
        var manager = go.AddComponent<UpgradeManager>();

        var itemData = ScriptableObject.CreateInstance<FactoryItemData>();

        var upgrade = ScriptableObject.CreateInstance<UpgradeData>();
        upgrade.category = EUpgradeCategory.Smelting;
        upgrade.tiers = new List<EUpgradeTier>
        {
            new EUpgradeTier
            {
                requirements = new List<ETierRequirement>
                    { new ETierRequirement { item = itemData, requiredDeliveries = 5 } },
                speedMultiplier = 1.5f,
                requiredHubTier = 0
            }
        };

        SetPrivateUpgrades(manager, new List<UpgradeData> { upgrade });

        Assert.IsFalse(manager.IsNextTierHubGated(upgrade));

        Object.DestroyImmediate(go);
        Object.DestroyImmediate(itemData);
        Object.DestroyImmediate(upgrade);
    }

    [Test]
    public void OnUpgradesChanged_FiresOnDelivery()
    {
        var go = new GameObject();
        var manager = go.AddComponent<UpgradeManager>();
        var itemData = ScriptableObject.CreateInstance<FactoryItemData>();

        bool fired = false;
        manager.OnUpgradesChanged += () => fired = true;

        manager.RecordDelivery(itemData, 1);
        Assert.IsTrue(fired);

        Object.DestroyImmediate(go);
        Object.DestroyImmediate(itemData);
    }

    [Test]
    public void HubTier_DoesNotGateItself()
    {
        var go = new GameObject();
        var manager = go.AddComponent<UpgradeManager>();

        var item1 = ScriptableObject.CreateInstance<FactoryItemData>();
        var item2 = ScriptableObject.CreateInstance<FactoryItemData>();

        var hubUpgrade = ScriptableObject.CreateInstance<UpgradeData>();
        hubUpgrade.category = EUpgradeCategory.HubTier;
        hubUpgrade.tiers = new List<EUpgradeTier>
        {
            new EUpgradeTier
            {
                requirements = new List<ETierRequirement>
                    { new ETierRequirement { item = item1, requiredDeliveries = 5 } },
                speedMultiplier = 1f,
                requiredHubTier = 0
            },
            new EUpgradeTier
            {
                requirements = new List<ETierRequirement>
                    { new ETierRequirement { item = item2, requiredDeliveries = 10 } },
                speedMultiplier = 1f,
                requiredHubTier = 0
            }
        };

        SetPrivateUpgrades(manager, new List<UpgradeData> { hubUpgrade });

        manager.RecordDelivery(item1, 5);
        Assert.AreEqual(1, manager.CurrentHubTier);

        manager.RecordDelivery(item2, 10);
        Assert.AreEqual(2, manager.CurrentHubTier);

        Object.DestroyImmediate(go);
        Object.DestroyImmediate(item1);
        Object.DestroyImmediate(item2);
        Object.DestroyImmediate(hubUpgrade);
    }

    private void SetPrivateUpgrades(UpgradeManager manager, List<UpgradeData> upgrades)
    {
        var field = typeof(UpgradeManager).GetField("allUpgrades",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        field.SetValue(manager, upgrades);
    }
}
}