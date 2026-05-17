using UnityEngine;
using UnityEngine.UIElements;

namespace UI_Toolkit.Machine
{
    public class MachineTooltipController : MonoBehaviour
    {
        [SerializeField] private UIDocument uiDocument;
        [SerializeField] private Camera mainCamera;

        private Label _tooltip;
        private BaseMachine _hoveredMachine;

        private void Start()
        {
            if (mainCamera == null)
                mainCamera = Camera.main;

            if (uiDocument == null)
                return;
            
            var root = uiDocument.rootVisualElement;

            _tooltip = new Label();
            _tooltip.AddToClassList("machine-tooltip");
            _tooltip.pickingMode = PickingMode.Ignore;
            _tooltip.style.display = DisplayStyle.None;
            _tooltip.style.position = Position.Absolute;
            root.Add(_tooltip);
        }

        private void Update()
        {
            var worldPos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
            var hit = Physics2D.OverlapPoint(worldPos);

            if (hit != null && hit.TryGetComponent(out BaseMachine machine))
            {
                _hoveredMachine = machine;

                if (_hoveredMachine != null && _tooltip != null)
                {
                    _tooltip.text = machine?.GetStatusText() ?? "NULL";
                    _tooltip.style.display = DisplayStyle.Flex;

                    var screenPos = Input.mousePosition;
                    var panelPos = RuntimePanelUtils.ScreenToPanel(
                        uiDocument.rootVisualElement.panel,
                        new Vector2(screenPos.x, Screen.height - screenPos.y)
                    );
                    
                    _tooltip.style.left = panelPos.x + 15;
                    _tooltip.style.top = panelPos.y - 25;
                }
            }
            else
            {
                if (_hoveredMachine != null && _tooltip != null)
                {
                    _hoveredMachine = null;
                    _tooltip.style.display = DisplayStyle.None;
                }
            }
        }
    }
}