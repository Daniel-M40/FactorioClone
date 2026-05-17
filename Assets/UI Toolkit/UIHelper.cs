using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;
using Button = UnityEngine.UIElements.Button;

namespace UI
{
    public static class UIHelper
    {
        public static void ValidateVisualElement(MonoBehaviour parentUI, VisualElement visualElement, string name)
        {
            if (visualElement == null)
            {
                Debug.LogError($"{parentUI.name}: Could not find Visual Element \"{name}\" in UXML.");
            }
        }
        
        public static void ValidateButton(MonoBehaviour parentUI, Button button, string name)
        {
            if (button == null)
            {
                Debug.LogError($"{nameof(parentUI.name)}: Could not find Button \"{name}\" in UXML.");
            }
        }
    }
}