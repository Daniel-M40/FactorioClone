using System.Collections;
using System.Collections.Generic;
using GameResources.Factory;
using Machines;
using Machines.Data;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tests.PlayMode.Tests.PlayMode
{
    public static class TestFactory
    {
        public static MachineConfigData CreateMachineConfig(
            int maxInput = 10,
            int maxOutput = 10,
            bool acceptMultiple = false)
        {
            var config = ScriptableObject.CreateInstance<MachineConfigData>();
            config.maxInputCapacity = maxInput;
            config.maxOutputCapacity = maxOutput;
            config.inputsAcceptMultipleResourceTypes = acceptMultiple;
            config.gridSize = Vector2Int.one;
            return config;
        }

        public static FactoryItemData CreateItemData(string name = "TestItemData")
        {
            var data = ScriptableObject.CreateInstance<FactoryItemData>();
            data.itemName = name;
            return data;
        }

        public static FactoryItem CreateItem(FactoryItemData data)
        {
            var go = new GameObject($"Item_{data.itemName}");
            go.AddComponent<SpriteRenderer>();
            var item = go.AddComponent<FactoryItem>();

            var field = typeof(FactoryItem).GetField("itemData",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            field?.SetValue(item, data);

            return item;
        }

        public static Storage CreateStorage(
            MachineConfigData config = null,
            int inputCount = 1,
            int outputCount = 1)
        {
            config ??= CreateMachineConfig();

            var go = new GameObject("TestStorage");
            go.AddComponent<SpriteRenderer>();
            go.AddComponent<BoxCollider2D>();
            go.SetActive(false);

            var storage = go.AddComponent<Storage>();
            SetField(storage, "machineData", config);

            var inputs = CreateConnectorList(inputCount, Vector2Int.left, config.maxInputCapacity);
            var outputs = CreateConnectorList(outputCount, Vector2Int.right, config.maxOutputCapacity);

            SetField(storage, "inputConnectors", inputs);
            SetField(storage, "outputConnectors", outputs);

            go.SetActive(true);
            return storage;
        }

        public static Splitter CreateSplitter(
            MachineConfigData config = null,
            int outputCount = 3)
        {
            config ??= CreateMachineConfig();

            var go = new GameObject("TestSplitter");
            go.AddComponent<SpriteRenderer>();
            go.AddComponent<BoxCollider2D>();
            go.SetActive(false);

            var splitter = go.AddComponent<Splitter>();
            SetField(splitter, "machineData", config);

            var inputs = CreateConnectorList(1, Vector2Int.left, config.maxInputCapacity);
            var outputs = CreateConnectorList(outputCount, Vector2Int.right, config.maxOutputCapacity);

            SetField(splitter, "inputConnectors", inputs);
            SetField(splitter, "outputConnectors", outputs);

            go.SetActive(true);
            return splitter;
        }

        public static Merger CreateMerger(
            MachineConfigData config = null,
            int inputCount = 3)
        {
            config ??= CreateMachineConfig();

            var go = new GameObject("TestMerger");
            go.AddComponent<SpriteRenderer>();
            go.AddComponent<BoxCollider2D>();
            go.SetActive(false);

            var merger = go.AddComponent<Merger>();
            SetField(merger, "machineData", config);

            var inputs = CreateConnectorList(inputCount, Vector2Int.left, config.maxInputCapacity);
            var outputs = CreateConnectorList(1, Vector2Int.right, config.maxOutputCapacity);

            SetField(merger, "inputConnectors", inputs);
            SetField(merger, "outputConnectors", outputs);

            go.SetActive(true);
            return merger;
        }

        private static List<Connectors> CreateConnectorList(int count, Vector2Int direction, int capacity)
        {
            var list = new List<Connectors>();
            for (int i = 0; i < count; i++)
            {
                list.Add(new Connectors
                {
                    offset = Vector2Int.zero,
                    direction = direction,
                    maxCapacity = capacity
                });
            }
            return list;
        }

        public static void SetField(object target, string fieldName, object value)
        {
            var type = target.GetType();
            while (type != null)
            {
                var field = type.GetField(fieldName,
                    System.Reflection.BindingFlags.NonPublic |
                    System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.Instance);
                if (field != null)
                {
                    field.SetValue(target, value);
                    return;
                }
                type = type.BaseType;
            }
        }
    }

    public class StoragePlayModeTests
    {
        private readonly List<GameObject> _cleanup = new();
        private readonly List<Object> _soCleanup = new();

        private void Track(Component c) => _cleanup.Add(c.gameObject);
        private void TrackSO(Object so) => _soCleanup.Add(so);

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            foreach (var go in _cleanup)
                if (go != null) Object.Destroy(go);
            _cleanup.Clear();
            foreach (var so in _soCleanup)
                if (so != null) Object.DestroyImmediate(so);
            _soCleanup.Clear();
        }

        [UnityTest]
        public IEnumerator Storage_PassesInputToOutput()
        {
            var storage = TestFactory.CreateStorage();
            Track(storage);
            yield return null; // Awake
            yield return null; // Start

            var itemData = TestFactory.CreateItemData("Iron Ore");
            TrackSO(itemData);
            var item = TestFactory.CreateItem(itemData);
            Track(item);

            storage.TryAddInput(0, item);
            yield return null;

            Assert.IsFalse(storage.OutputConnectors[0].IsEmpty,
                "Storage should pass item to output");
            Assert.IsTrue(storage.InputConnectors[0].IsEmpty,
                "Storage input should be empty after pass-through");
        }

        [UnityTest]
        public IEnumerator Storage_BlocksWhenOutputFull()
        {
            var config = TestFactory.CreateMachineConfig(maxOutput: 1);
            TrackSO(config);
            var storage = TestFactory.CreateStorage(config);
            Track(storage);
            yield return null;
            yield return null;

            var itemData = TestFactory.CreateItemData("Iron Ore");
            TrackSO(itemData);
            var item1 = TestFactory.CreateItem(itemData);
            var item2 = TestFactory.CreateItem(itemData);
            Track(item1);
            Track(item2);

            storage.TryAddInput(0, item1);
            yield return null;

            storage.TryAddInput(0, item2);
            yield return null;

            Assert.AreEqual(1, storage.OutputConnectors[0].Stack.Quantity,
                "Output should have 1 item (capacity 1)");
        }
    }

    public class SplitterPlayModeTests
    {
        private readonly List<GameObject> _cleanup = new();
        private readonly List<Object> _soCleanup = new();

        private void Track(Component c) => _cleanup.Add(c.gameObject);
        private void TrackSO(Object so) => _soCleanup.Add(so);

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            foreach (var go in _cleanup)
                if (go != null) Object.Destroy(go);
            _cleanup.Clear();
            foreach (var so in _soCleanup)
                if (so != null) Object.DestroyImmediate(so);
            _soCleanup.Clear();
        }

        [UnityTest]
        public IEnumerator Splitter_AlternatesOutputs()
        {
            var config = TestFactory.CreateMachineConfig(maxOutput: 10);
            TrackSO(config);
            var splitter = TestFactory.CreateSplitter(config, outputCount: 3);
            Track(splitter);
            yield return null;
            yield return null;

            var itemData = TestFactory.CreateItemData("Iron Ore");
            TrackSO(itemData);

            for (int i = 0; i < 3; i++)
            {
                var item = TestFactory.CreateItem(itemData);
                Track(item);
                splitter.TryAddInput(0, item);
                yield return null;
            }

            Assert.AreEqual(1, splitter.OutputConnectors[0].Stack.Quantity, "Output 0 should have 1");
            Assert.AreEqual(1, splitter.OutputConnectors[1].Stack.Quantity, "Output 1 should have 1");
            Assert.AreEqual(1, splitter.OutputConnectors[2].Stack.Quantity, "Output 2 should have 1");
        }

        [UnityTest]
        public IEnumerator Splitter_SkipsBlockedOutput()
        {
            var config = TestFactory.CreateMachineConfig(maxOutput: 1);
            TrackSO(config);
            var splitter = TestFactory.CreateSplitter(config, outputCount: 2);
            Track(splitter);
            yield return null;
            yield return null;

            var itemData = TestFactory.CreateItemData("Iron Ore");
            TrackSO(itemData);

            var item1 = TestFactory.CreateItem(itemData);
            Track(item1);
            splitter.TryAddInput(0, item1);
            yield return null;

            var item2 = TestFactory.CreateItem(itemData);
            Track(item2);
            splitter.TryAddInput(0, item2);
            yield return null;

            Assert.AreEqual(1, splitter.OutputConnectors[0].Stack.Quantity, "Output 0 should have 1");
            Assert.AreEqual(1, splitter.OutputConnectors[1].Stack.Quantity, "Output 1 should have 1");
        }
    }

    public class MergerPlayModeTests
    {
        private readonly List<GameObject> _cleanup = new();
        private readonly List<Object> _soCleanup = new();

        private void Track(Component c) => _cleanup.Add(c.gameObject);
        private void TrackSO(Object so) => _soCleanup.Add(so);

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            foreach (var go in _cleanup)
                if (go != null) Object.Destroy(go);
            _cleanup.Clear();
            foreach (var so in _soCleanup)
                if (so != null) Object.DestroyImmediate(so);
            _soCleanup.Clear();
        }

        [UnityTest]
        public IEnumerator Merger_CombinesInputsToSingleOutput()
        {
            var config = TestFactory.CreateMachineConfig(maxOutput: 10);
            TrackSO(config);
            var merger = TestFactory.CreateMerger(config, inputCount: 3);
            Track(merger);
            yield return null;
            yield return null;

            var itemData = TestFactory.CreateItemData("Iron Ore");
            TrackSO(itemData);

            for (int i = 0; i < 3; i++)
            {
                var item = TestFactory.CreateItem(itemData);
                Track(item);
                merger.TryAddInput(i, item);
            }

            for (int i = 0; i < 5; i++)
                yield return null;

            Assert.AreEqual(3, merger.OutputConnectors[0].Stack.Quantity,
                "All 3 items should merge to single output");
        }

        [UnityTest]
        public IEnumerator Merger_BlocksWhenOutputFull()
        {
            var config = TestFactory.CreateMachineConfig(maxOutput: 1);
            TrackSO(config);
            var merger = TestFactory.CreateMerger(config, inputCount: 2);
            Track(merger);
            yield return null;
            yield return null;

            var itemData = TestFactory.CreateItemData("Iron Ore");
            TrackSO(itemData);

            var item1 = TestFactory.CreateItem(itemData);
            var item2 = TestFactory.CreateItem(itemData);
            Track(item1);
            Track(item2);

            merger.TryAddInput(0, item1);
            yield return null;

            merger.TryAddInput(1, item2);
            yield return null;

            Assert.AreEqual(1, merger.OutputConnectors[0].Stack.Quantity,
                "Output should cap at 1");
            Assert.IsFalse(merger.InputConnectors[1].IsEmpty,
                "Second input should still hold its item");
        }

        [UnityTest]
        public IEnumerator Merger_AlternatesInputs()
        {
            var config = TestFactory.CreateMachineConfig(maxOutput: 10);
            TrackSO(config);
            var merger = TestFactory.CreateMerger(config, inputCount: 2);
            Track(merger);
            yield return null;
            yield return null;

            var dataA = TestFactory.CreateItemData("Iron Ore");
            var dataB = TestFactory.CreateItemData("Copper Ore");
            TrackSO(dataA);
            TrackSO(dataB);

            for (int i = 0; i < 2; i++)
            {
                var itemA = TestFactory.CreateItem(dataA);
                Track(itemA);
                merger.TryAddInput(0, itemA);
            }
            for (int i = 0; i < 2; i++)
            {
                var itemB = TestFactory.CreateItem(dataB);
                Track(itemB);
                merger.TryAddInput(1, itemB);
            }

            for (int i = 0; i < 5; i++)
                yield return null;

            Assert.Less(merger.InputConnectors[0].Stack.Quantity, 2,
                "Input 0 should have been pulled from");
            Assert.Less(merger.InputConnectors[1].Stack.Quantity, 2,
                "Input 1 should have been pulled from");
        }
    }

    public class ConnectorPlayModeTests
    {
        private readonly List<GameObject> _cleanup = new();
        private readonly List<Object> _soCleanup = new();

        private void Track(Component c) => _cleanup.Add(c.gameObject);
        private void TrackSO(Object so) => _soCleanup.Add(so);

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _cleanup)
                if (go != null) Object.Destroy(go);
            _cleanup.Clear();
            foreach (var so in _soCleanup)
                if (so != null) Object.DestroyImmediate(so);
            _soCleanup.Clear();
        }

        [UnityTest]
        public IEnumerator Connector_CanAccept_SameType()
        {
            var itemData = TestFactory.CreateItemData("Iron Ore");
            TrackSO(itemData);
            var item1 = TestFactory.CreateItem(itemData);
            var item2 = TestFactory.CreateItem(itemData);
            Track(item1);
            Track(item2);
            yield return null;

            var connector = new Connectors { maxCapacity = 10 };
            connector.Add(item1);

            Assert.IsTrue(connector.CanAccept(item2),
                "Should accept same item type");
        }

        [UnityTest]
        public IEnumerator Connector_Rejects_DifferentType()
        {
            var dataA = TestFactory.CreateItemData("Iron Ore");
            var dataB = TestFactory.CreateItemData("Copper Ore");
            TrackSO(dataA);
            TrackSO(dataB);
            var itemA = TestFactory.CreateItem(dataA);
            var itemB = TestFactory.CreateItem(dataB);
            Track(itemA);
            Track(itemB);
            yield return null;

            var connector = new Connectors { maxCapacity = 10 };
            connector.Add(itemA);

            Assert.IsFalse(connector.CanAccept(itemB),
                "Should reject different item type");
        }

        [UnityTest]
        public IEnumerator Connector_AcceptsAnything_WhenEmpty()
        {
            var itemData = TestFactory.CreateItemData("Iron Ore");
            TrackSO(itemData);
            var item = TestFactory.CreateItem(itemData);
            Track(item);
            yield return null;

            var connector = new Connectors { maxCapacity = 10 };

            Assert.IsTrue(connector.CanAccept(item),
                "Empty connector should accept any item");
        }
    }

    public class BaseMachinePlayModeTests
    {
        private readonly List<GameObject> _cleanup = new();
        private readonly List<Object> _soCleanup = new();

        private void Track(Component c) => _cleanup.Add(c.gameObject);
        private void TrackSO(Object so) => _soCleanup.Add(so);

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            LogAssert.ignoreFailingMessages = true;
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            foreach (var go in _cleanup)
                if (go != null) Object.Destroy(go);
            _cleanup.Clear();
            foreach (var so in _soCleanup)
                if (so != null) Object.DestroyImmediate(so);
            _soCleanup.Clear();
        }

        [UnityTest]
        public IEnumerator TryAddInput_ReturnsTrue_WhenEmpty()
        {
            var storage = TestFactory.CreateStorage();
            Track(storage);
            yield return null;
            yield return null;

            var itemData = TestFactory.CreateItemData("Iron Ore");
            TrackSO(itemData);
            var item = TestFactory.CreateItem(itemData);
            Track(item);

            bool result = storage.TryAddInput(0, item);
            Assert.IsTrue(result);
        }
        
        [UnityTest]
        public IEnumerator HasValidInputSlot_FindsCorrectDirection()
        {
            var storage = TestFactory.CreateStorage();
            Track(storage);
            yield return null;
            yield return null;

            // Input connector direction is Vector2Int.left
            bool found = storage.HasValidInputSlot(Vector2Int.left, out int slotIndex);
            Assert.IsTrue(found);
            Assert.AreEqual(0, slotIndex);
        }
    }
}