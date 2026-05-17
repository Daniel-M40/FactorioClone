using Factory;
using GameResources.Factory;

namespace Machines
{
    public class Merger : BaseMachine
    {
        private int _nextInput;

        protected override void Start()
        {
            base.Start();

            foreach (var input in inputConnectors)
                input.OnItemAdded += OnInputReceived;
        }

        private void OnInputReceived(FactoryItem item)
        {
            TryMerge();
        }

        private void TryMerge()
        {
            if (outputConnectors[0].IsBlocked) return;

            for (int i = 0; i < inputConnectors.Count; i++)
            {
                int index = (_nextInput + i) % inputConnectors.Count;
                if (inputConnectors[index].IsEmpty) continue;

                TryAddOutput(0, inputConnectors[index].Stack.Type);
                RemoveInput(index);
                _nextInput = (index + 1) % inputConnectors.Count;
                return;
            }
        }
    }
}