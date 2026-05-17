using System.Collections.Generic;
using GameResources.Factory;
using UnityEngine;
using UnityEngine.Pool;

namespace Factory
{
    public class FactoryItemPool : MonoBehaviour
    {
        public static FactoryItemPool Instance;

        [SerializeField] private int defaultCapacity = 100;    
        [SerializeField] private int maxCapacity = 1000;    
        
        [SerializeField] private List<FactoryItem> itemPrefabs;

        //store an object pool for each factory item we need
        private Dictionary<FactoryItemData, ObjectPool<FactoryItem>> _pools;

        private void Awake()
        {
            Instance = this;

            _pools = new Dictionary<FactoryItemData, ObjectPool<FactoryItem>>();
            
            foreach (var item in itemPrefabs)
            {
                var captured = item;
                _pools[item.GetItemData()] = new ObjectPool<FactoryItem>(
                    () => Instantiate(captured),
                    OnGet,
                    OnRelease,
                    OnDestroyItem,
                    true,
                    defaultCapacity,
                    maxCapacity
                );                
            }
        }

        public FactoryItem Get(FactoryItem item)
        {
            return _pools[item.GetItemData()].Get();
        }

        public void Release(FactoryItem item)
        {
            _pools[item.GetItemData()].Release(item);
        }

        private void OnGet(FactoryItem item)
        {
            item.gameObject.SetActive(true);
        }

        private void OnRelease(FactoryItem item)
        {
            item.ResetItem();
            item.gameObject.SetActive(false);
        }

        private void OnDestroyItem(FactoryItem item)
        {
            Destroy(item.gameObject);
        }
    }
}