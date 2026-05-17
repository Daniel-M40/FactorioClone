using Factory;
using GameResources.Factory;

namespace Machines
{
    public class Splitter : BaseMachine
    {
        private int _nextOutput;

        protected override void Start()
        {
            base.Start();

            foreach (var input in inputConnectors)
                input.OnItemAdded += RouteToOutput;
        }

        private void RouteToOutput(FactoryItem item)
        {
            // Try the next output, if blocked try the other
            for (int i = 0; i < outputConnectors.Count; i++)
            {
                int index = (_nextOutput + i) % outputConnectors.Count;
                if (TryAddOutput(index, item))
                {
                    _nextOutput = (index + 1) % outputConnectors.Count;
                    RemoveInput(0);
                    return;
                }
            }
        }
    }
}