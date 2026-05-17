using System.Collections.Generic;
using Building;
using Machines.Data;
using UnityEngine.UIElements;

namespace UI_Toolkit.MainGameUI.MachineToolbarUI
{
    public class MachineToolbar
    {
        private readonly VisualElement _slotsContainer;
        private readonly List<VisualElement> _slots = new();
        private readonly Label _tooltip;
        private int _selectedIndex;

        public MachineToolbar(VisualElement root)
        {
            _slotsContainer = root.Q<VisualElement>("MachineToolbarSlots");

            _tooltip = new Label();
            _tooltip.AddToClassList("toolbar-tooltip");
            _tooltip.pickingMode = PickingMode.Ignore;
            _tooltip.style.display = DisplayStyle.None;
            _tooltip.style.position = Position.Absolute;
            root.Add(_tooltip);
        }

        public void Build(IReadOnlyList<BuilderMachineDataSO> machines)
        {
            _slotsContainer.Clear();
            _slots.Clear();

            for (int i = 0; i < machines.Count; i++)
            {
                var machine = machines[i];

                var slot = new VisualElement();
                slot.AddToClassList("toolbar-slot");

                var keyLabel = new Label((i + 1).ToString());
                keyLabel.AddToClassList("toolbar-key-label");
                slot.Add(keyLabel);

                if (machine.icon != null)
                {
                    var icon = new VisualElement();
                    icon.AddToClassList("toolbar-icon");
                    icon.style.backgroundImage = new StyleBackground(machine.icon);
                    slot.Add(icon);
                }

                int index = i;
                string machineName = machine.machineName;
                
                slot.RegisterCallback<ClickEvent>(_ =>
                {
                    BuildManager.Instance?.SelectMachine(index);
                });

                slot.RegisterCallback<MouseEnterEvent>(_ =>
                {
                    _tooltip.text = machineName;
                    _tooltip.style.display = DisplayStyle.Flex;
                });

                slot.RegisterCallback<MouseMoveEvent>(evt =>
                {
                    _tooltip.style.left = evt.mousePosition.x + 10;
                    _tooltip.style.top = evt.mousePosition.y - 25;
                });

                slot.RegisterCallback<MouseLeaveEvent>(_ =>
                {
                    _tooltip.style.display = DisplayStyle.None;
                });
                
                _slotsContainer.Add(slot);
                _slots.Add(slot);
            }

            SelectSlot(0);
        }

        public void SelectSlot(int index)
        {
            if (index < 0 || index >= _slots.Count) return;

            if (_selectedIndex < _slots.Count)
                _slots[_selectedIndex].RemoveFromClassList("toolbar-slot--selected");

            _selectedIndex = index;
            _slots[_selectedIndex].AddToClassList("toolbar-slot--selected");
        }
    }
}