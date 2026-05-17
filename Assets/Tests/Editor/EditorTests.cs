using GameResources.Factory;
using Machines;
using Machines.Behaviour;
using NUnit.Framework;
using UnityEngine;
using UpgradeSystem;
using UpgradeSystem.Data;
using Utilities;

namespace Tests.Editor
{
    public class FuelHandlerTests
    {
        [Test]
        public void NewFuelHandler_IsEmpty()
        {
            var handler = new FuelHandler(0.5f);
            Assert.IsTrue(handler.IsEmpty);
        }

        [Test]
        public void AddFuel_IsNotEmpty()
        {
            var handler = new FuelHandler(0.5f);
            handler.AddFuel(5);
            Assert.IsFalse(handler.IsEmpty);
        }

        [Test]
        public void HasFuel_ReturnsTrueWhenFuelled()
        {
            var handler = new FuelHandler(0.5f);
            handler.AddFuel(3);
            Assert.IsTrue(handler.HasFuel());
        }

        [Test]
        public void HasFuel_ReturnsFalseWhenEmpty()
        {
            var handler = new FuelHandler(0.5f);
            Assert.IsFalse(handler.HasFuel());
        }

        [Test]
        public void HasFuel_FiresOnFuelEmpty_WhenEmpty()
        {
            var handler = new FuelHandler(0.5f);
            bool fired = false;
            handler.OnFuelEmpty += () => fired = true;
            handler.HasFuel();
            Assert.IsTrue(fired);
        }

        [Test]
        public void ConsumeFuel_DecreasesCount()
        {
            var handler = new FuelHandler(1f);
            handler.AddFuel(3);
            handler.ConsumeFuel();
            Assert.IsFalse(handler.IsEmpty);
        }

        [Test]
        public void ConsumeFuel_FullRate_RemovesOneFuel()
        {
            var handler = new FuelHandler(1f);
            handler.AddFuel(1);
            handler.ConsumeFuel();
            Assert.IsTrue(handler.IsEmpty);
        }

        [Test]
        public void ConsumeFuel_HalfRate_TakesTwoCallsToRemoveOne()
        {
            var handler = new FuelHandler(0.5f);
            handler.AddFuel(1);
            handler.ConsumeFuel();
            Assert.IsFalse(handler.IsEmpty);
            handler.ConsumeFuel();
            Assert.IsTrue(handler.IsEmpty);
        }
    }

    public class CountdownTimerTests
    {
        [Test]
        public void NewTimer_IsNotRunning()
        {
            var timer = new CountdownTimer(5f);
            Assert.IsFalse(timer.IsRunning);
        }

        [Test]
        public void Start_SetsRunning()
        {
            var timer = new CountdownTimer(5f);
            timer.Start();
            Assert.IsTrue(timer.IsRunning);
        }

        [Test]
        public void Tick_DecreasesTime()
        {
            var timer = new CountdownTimer(5f);
            timer.Start();
            timer.Tick(2f);
            Assert.AreEqual(3f, timer.Time, 0.001f);
        }

        [Test]
        public void Tick_StopsAtZero()
        {
            var timer = new CountdownTimer(1f);
            timer.Start();
            timer.Tick(2f);
            Assert.IsFalse(timer.IsRunning);
            Assert.IsTrue(timer.IsFinished);
        }

        [Test]
        public void Stop_FiresOnTimerStop()
        {
            var timer = new CountdownTimer(1f);
            bool fired = false;
            timer.OnTimerStop += () => fired = true;
            timer.Start();
            timer.Tick(2f);
            Assert.IsTrue(fired);
        }

        [Test]
        public void Reset_RestoresInitialTime()
        {
            var timer = new CountdownTimer(5f);
            timer.Start();
            timer.Tick(3f);
            timer.Reset();
            Assert.AreEqual(5f, timer.Time, 0.001f);
        }

        [Test]
        public void Reset_WithNewTime_ChangesInitialTime()
        {
            var timer = new CountdownTimer(5f);
            timer.Reset(10f);
            Assert.AreEqual(10f, timer.Time, 0.001f);
        }
    }

    public class StopwatchTimerTests
    {
        [Test]
        public void NewStopwatch_TimeIsZero()
        {
            var timer = new StopwatchTimer();
            Assert.AreEqual(0f, timer.GetTime(), 0.001f);
        }

        [Test]
        public void Tick_IncreasesTime()
        {
            var timer = new StopwatchTimer();
            timer.Start();
            timer.Tick(3f);
            Assert.AreEqual(3f, timer.GetTime(), 0.001f);
        }

        [Test]
        public void Tick_DoesNothing_WhenNotRunning()
        {
            var timer = new StopwatchTimer();
            timer.Tick(5f);
            Assert.AreEqual(0f, timer.GetTime(), 0.001f);
        }

        [Test]
        public void Reset_SetsTimeToZero()
        {
            var timer = new StopwatchTimer();
            timer.Start();
            timer.Tick(5f);
            timer.Reset();
            Assert.AreEqual(0f, timer.GetTime(), 0.001f);
        }
    }

    public class ProcessingTimerTests
    {
        [Test]
        public void Start_SetsRunning()
        {
            var timer = new ProcessingTimer(2f);
            timer.Start();
            Assert.IsTrue(timer.IsRunning);
        }

        [Test]
        public void Tick_FiresOnCycleComplete_WhenFinished()
        {
            var timer = new ProcessingTimer(1f);
            bool fired = false;
            timer.OnCycleComplete += () => fired = true;
            timer.Start();
            timer.Tick(2f);
            Assert.IsTrue(fired);
        }

        [Test]
        public void Tick_DoesNotFire_BeforeComplete()
        {
            var timer = new ProcessingTimer(5f);
            bool fired = false;
            timer.OnCycleComplete += () => fired = true;
            timer.Start();
            timer.Tick(2f);
            Assert.IsFalse(fired);
        }
    }

    public class ConnectorsTests
    {
        private FactoryItem CreateTestItem(string name = "TestItem")
        {
            var go = new GameObject(name);
            var item = go.AddComponent<FactoryItem>();
            return item;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in Object.FindObjectsOfType<GameObject>())
            {
                if (go.name.StartsWith("TestItem"))
                    Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void NewConnector_IsEmpty()
        {
            var connector = new Connectors { maxCapacity = 10 };
            Assert.IsTrue(connector.IsEmpty);
            Assert.IsFalse(connector.IsBlocked);
        }

        [Test]
        public void Add_IncreasesQuantity()
        {
            var connector = new Connectors { maxCapacity = 10 };
            var item = CreateTestItem();
            connector.Add(item, 3);
            Assert.AreEqual(3, connector.Stack.Quantity);
            Assert.IsFalse(connector.IsEmpty);
        }

        [Test]
        public void Add_FiresOnItemAdded()
        {
            var connector = new Connectors { maxCapacity = 10 };
            var item = CreateTestItem();
            bool fired = false;
            connector.OnItemAdded += _ => fired = true;
            connector.Add(item);
            Assert.IsTrue(fired);
        }

        [Test]
        public void Remove_DecreasesQuantity()
        {
            var connector = new Connectors { maxCapacity = 10 };
            var item = CreateTestItem();
            connector.Add(item, 5);
            connector.Remove(2);
            Assert.AreEqual(3, connector.Stack.Quantity);
        }

        [Test]
        public void Remove_ClearsType_WhenEmpty()
        {
            var connector = new Connectors { maxCapacity = 10 };
            var item = CreateTestItem();
            connector.Add(item, 1);
            connector.Remove(1);
            Assert.IsTrue(connector.IsEmpty);
            Assert.IsNull(connector.Stack.Type);
        }

        [Test]
        public void IsBlocked_WhenAtCapacity()
        {
            var connector = new Connectors { maxCapacity = 3 };
            var item = CreateTestItem();
            connector.Add(item, 3);
            Assert.IsTrue(connector.IsBlocked);
        }

        [Test]
        public void Clear_ResetsEverything()
        {
            var connector = new Connectors { maxCapacity = 10 };
            var item = CreateTestItem();
            connector.Add(item, 5);
            connector.Clear();
            Assert.IsTrue(connector.IsEmpty);
            Assert.AreEqual(0, connector.Stack.Quantity);
        }
    }
}
