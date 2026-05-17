using System.Collections.Generic;
using GameResources.Factory;
using Machines;
using Machines.Behaviour;
using Machines.Data;
using NUnit.Framework;
using UnityEngine;

namespace Tests.Editor
{
    public class RecipeHandlerTests
    {
        private FactoryItemData _ironOreData;
        private FactoryItemData _copperOreData;
        private FactoryItemData _ironBarData;
        private FactoryItemData _gearData;

        private FactoryItem _ironOreItem;
        private FactoryItem _copperOreItem;
        private FactoryItem _ironBarItem;

        private RecipeData _ironBarRecipe;
        private RecipeData _gearRecipe;
        private RecipeHandler _handler;

        [SetUp]
        public void SetUp()
        {
            // Create item data
            _ironOreData = ScriptableObject.CreateInstance<FactoryItemData>();
            _ironOreData.itemName = "Iron Ore";

            _copperOreData = ScriptableObject.CreateInstance<FactoryItemData>();
            _copperOreData.itemName = "Copper Ore";

            _ironBarData = ScriptableObject.CreateInstance<FactoryItemData>();
            _ironBarData.itemName = "Iron Bar";

            _gearData = ScriptableObject.CreateInstance<FactoryItemData>();
            _gearData.itemName = "Gear";

            // Create FactoryItem GameObjects with itemData set via reflection
            _ironOreItem = CreateItem(_ironOreData);
            _copperOreItem = CreateItem(_copperOreData);
            _ironBarItem = CreateItem(_ironBarData);

            // Iron Bar recipe: 1 Iron Ore -> 1 Iron Bar
            _ironBarRecipe = new RecipeData
            {
                ingredients = new List<Recipe>
                {
                    new() { item = _ironOreItem, qty = 1 }
                },
                output = new Recipe { item = _ironBarItem, qty = 1 }
            };

            // Gear recipe: 2 Iron Bars -> 1 Gear
            var gearItem = CreateItem(_gearData);
            _gearRecipe = new RecipeData
            {
                ingredients = new List<Recipe>
                {
                    new() { item = _ironBarItem, qty = 2 }
                },
                output = new Recipe { item = gearItem, qty = 1 }
            };

            // Create handler with recipes
            _handler = ScriptableObject.CreateInstance<RecipeHandler>();
            var field = typeof(RecipeHandler).GetField("recipeData",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            field?.SetValue(_handler, new List<RecipeData> { _ironBarRecipe, _gearRecipe });
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_ironOreData);
            Object.DestroyImmediate(_copperOreData);
            Object.DestroyImmediate(_ironBarData);
            Object.DestroyImmediate(_gearData);
            Object.DestroyImmediate(_handler);

            foreach (var go in Object.FindObjectsOfType<GameObject>())
            {
                if (go.name.StartsWith("Item_"))
                    Object.DestroyImmediate(go);
            }
        }

        private FactoryItem CreateItem(FactoryItemData data)
        {
            var go = new GameObject($"Item_{data.itemName}");
            go.AddComponent<SpriteRenderer>();
            var item = go.AddComponent<FactoryItem>();

            var field = typeof(FactoryItem).GetField("itemData",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            field?.SetValue(item, data);

            return item;
        }

        private List<Connectors> CreateConnectors(params (FactoryItem item, int qty)[] slots)
        {
            var connectors = new List<Connectors>();
            foreach (var (item, qty) in slots)
            {
                var connector = new Connectors { maxCapacity = 100 };
                if (item != null && qty > 0)
                    connector.Add(item, qty);
                connectors.Add(connector);
            }
            return connectors;
        }

        // --- HasValidRecipe ---

        [Test]
        public void HasValidRecipe_ReturnsRecipe_WhenIngredientsMatch()
        {
            var connectors = CreateConnectors(
                (null, 0),           // fuel slot
                (_ironOreItem, 1)    // ingredient
            );

            var result = _handler.HasValidRecipe(connectors);

            Assert.IsNotNull(result);
            Assert.AreEqual(_ironBarRecipe, result);
        }

        [Test]
        public void HasValidRecipe_ReturnsNull_WhenNoMatch()
        {
            var connectors = CreateConnectors(
                (null, 0),
                (_copperOreItem, 1)
            );

            var result = _handler.HasValidRecipe(connectors);

            Assert.IsNull(result);
        }

        [Test]
        public void HasValidRecipe_ReturnsNull_WhenInsufficientQuantity()
        {
            var connectors = CreateConnectors(
                (null, 0),
                (_ironBarItem, 1)  // need 2 for gear recipe
            );

            var result = _handler.HasValidRecipe(connectors);

            Assert.IsNull(result, "Should not match gear recipe with only 1 iron bar");
        }

        [Test]
        public void HasValidRecipe_MatchesGearRecipe_WhenEnoughBars()
        {
            var connectors = CreateConnectors(
                (null, 0),
                (_ironBarItem, 2)
            );

            var result = _handler.HasValidRecipe(connectors);

            Assert.IsNotNull(result);
            Assert.AreEqual(_gearRecipe, result);
        }

        [Test]
        public void HasValidRecipe_ReturnsNull_WhenConnectorsEmpty()
        {
            var connectors = CreateConnectors(
                (null, 0),
                (null, 0)
            );

            var result = _handler.HasValidRecipe(connectors);

            Assert.IsNull(result);
        }

        // --- MakeRecipe ---

        [Test]
        public void MakeRecipe_ReturnsOutputItem()
        {
            var connectors = CreateConnectors(
                (null, 0),
                (_ironOreItem, 3)
            );

            var result = _handler.MakeRecipe(_ironBarRecipe, connectors);

            Assert.IsNotNull(result);
            Assert.AreEqual(_ironBarData, result.GetItemData());
        }

        [Test]
        public void MakeRecipe_ConsumesIngredients()
        {
            var connectors = CreateConnectors(
                (null, 0),
                (_ironOreItem, 3)
            );

            _handler.MakeRecipe(_ironBarRecipe, connectors);

            Assert.AreEqual(2, connectors[1].Stack.Quantity,
                "Should consume 1 iron ore, leaving 2");
        }

        [Test]
        public void MakeRecipe_ConsumesCorrectAmount_ForGear()
        {
            var connectors = CreateConnectors(
                (null, 0),
                (_ironBarItem, 5)
            );

            _handler.MakeRecipe(_gearRecipe, connectors);

            Assert.AreEqual(3, connectors[1].Stack.Quantity,
                "Should consume 2 iron bars, leaving 3");
        }

        [Test]
        public void MakeRecipe_ReturnsNull_WhenRecipeIsNull()
        {
            var connectors = CreateConnectors(
                (null, 0),
                (_ironOreItem, 1)
            );

            var result = _handler.MakeRecipe(null, connectors);

            Assert.IsNull(result);
        }

        [Test]
        public void MakeRecipe_MultipleCalls_DepletesIngredients()
        {
            var connectors = CreateConnectors(
                (null, 0),
                (_ironOreItem, 3)
            );

            _handler.MakeRecipe(_ironBarRecipe, connectors);
            _handler.MakeRecipe(_ironBarRecipe, connectors);
            _handler.MakeRecipe(_ironBarRecipe, connectors);

            Assert.AreEqual(0, connectors[1].Stack.Quantity,
                "Should consume all 3 iron ore");
        }
    }
}