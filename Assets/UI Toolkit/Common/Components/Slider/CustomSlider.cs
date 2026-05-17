using System;
using AudioSystem;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI.Common.Components.Slider
{
    [UxmlElement]
    public partial class CustomSlider : UnityEngine.UIElements.Slider
    {
        public event Action<float> OnValueChanged;
    
        private float _lastValue;

        [UxmlAttribute("SliderType")]
        public string SliderType { get; set; } = "";
        
        public CustomSlider()
        {
            AddToClassList("custom-slider");
        
            var dragger = this.Q("unity-dragger");
            dragger?.AddToClassList("slider-thumb");
        
            var tracker = this.Q("unity-tracker");
            tracker?.AddToClassList("slider-track");
        
            RegisterCallback<ChangeEvent<float>>(evt => {
                if (Mathf.Abs(evt.newValue - _lastValue) >= 20f) {

                    if (SliderType == "sfx")
                    {
                        AudioManager.Instance?.PlaySliderTick();
                    }
                    
                    _lastValue = evt.newValue;
                }
                OnValueChanged?.Invoke(evt.newValue);
            });
        }
    }
}