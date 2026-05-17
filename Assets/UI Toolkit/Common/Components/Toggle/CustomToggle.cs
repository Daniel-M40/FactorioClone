using System;
using AudioSystem;
using UnityEngine;
using UnityEngine.UIElements;


namespace UI.Common.Components.Toggle
{
    [UxmlElement]
    public partial class CustomToggle : UnityEngine.UIElements.Toggle
    {
        public event Action<bool> OnValueChanged;
        public event Action OnHoverEnter;
        public event Action OnHoverExit;

        public CustomToggle()
        {
            var checkmark = this.Q("unity-checkmark");
            if (checkmark != null) 
                checkmark.style.display = DisplayStyle.None;
    
            AddToClassList("custom-toggle");
            
            var thumb = new VisualElement();
            thumb.AddToClassList("toggle-thumb");
            Add(thumb);

            RegisterCallback<ChangeEvent<bool>>(evt => {
                thumb.EnableInClassList("toggle-thumb--checked", evt.newValue);
                AudioManager.Instance?.PlayToggleClick();
                OnValueChanged?.Invoke(evt.newValue);
            });
            
            RegisterCallback<MouseEnterEvent>(evt => OnHoverEnter?.Invoke());
            RegisterCallback<MouseLeaveEvent>(evt => OnHoverExit?.Invoke());
        }
    }
}