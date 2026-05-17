using System;
using AudioSystem;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI_Toolkit.Common.Components.Button
{
    [UxmlElement]
    public partial class CustomButton : UnityEngine.UIElements.Button
    {
        public event Action OnClicked;
        public event Action OnHoverEnter;
        public event Action OnHoverExit;

        private static StyleSheet _cachedStyleSheet;
        
        public CustomButton()
        {
            //if we haven't loaded the style sheet, then load it
            if (_cachedStyleSheet == null)
            {
                _cachedStyleSheet = Resources.Load<StyleSheet>("Common/EnhancedButton");
            }
            
            // add it to the style sheets visual element
            if (_cachedStyleSheet != null)
                styleSheets.Add(_cachedStyleSheet);
            
            RegisterCallback<ClickEvent>(HandleClick);
            RegisterCallback<MouseEnterEvent>(HandleMouseEnter);
            RegisterCallback<MouseLeaveEvent>(HandleMouseLeave);
            RegisterCallback<NavigationSubmitEvent>(HandleSubmit);
            RegisterCallback<NavigationCancelEvent>(HandleCancel);
        }

        public CustomButton(Action clickEvt)
        {
            this.AddToClassList(UnityEngine.UIElements.Button.ussClassName);
            this.clickable = new Clickable(clickEvt);
        }

        private void HandleClick(ClickEvent evt)
        {
            AudioManager.Instance?.PlayButtonClick();
            OnClicked?.Invoke();
        }

        private void HandleMouseEnter(MouseEnterEvent evt)
        {
            AudioManager.Instance?.PlayButtonHover();
            OnHoverEnter?.Invoke();
        }

        private void HandleMouseLeave(MouseLeaveEvent evt)
        {
            OnHoverExit?.Invoke();
        }

        private void HandleSubmit(NavigationSubmitEvent evt)
        {
            // Trigger the same logic as click for controller/keyboard Submit action
            AudioManager.Instance?.PlayButtonClick();
            OnClicked?.Invoke();
            evt.StopPropagation();
        }

        private void HandleCancel(NavigationCancelEvent evt)
        {
            // Handle back/cancel button action
            evt.StopPropagation();
        }
    }
}