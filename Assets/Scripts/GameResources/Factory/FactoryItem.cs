using System.Collections.Generic;
using UnityEngine;

namespace GameResources.Factory
{
    public class FactoryItem : MonoBehaviour
    {
        [SerializeField] private FactoryItemData itemData;
        
        private SpriteRenderer _spriteRenderer;

        //value to be updated by the machine using this
        public float Progress = 0f;
        public float CompletedProgress = 1f;
        public bool Completed => Progress >= CompletedProgress;

        #region Lifecycle

        private void Start()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();

            if (itemData == null)
            {
                Debug.LogError($"[ResourceData] {name} has no {nameof(itemData)}!");
                return;
            }

            if (_spriteRenderer == null)
            {
                Debug.LogError($"[ResourceData] {name} has no {nameof(_spriteRenderer)}!");
                return;
            }
            
            _spriteRenderer.sprite = itemData.itemSprite;
        }

        #endregion

        #region PUBLIC API

        public bool IsType(FactoryResourceType type)
        {
            return itemData.resourceTypes.Contains(type);
        }

        public FactoryItemData GetItemData()
        {
            return itemData;
        }
        
        public void ResetItem()
        {
            Progress = 0f;
        }
        
        #endregion

    }
}