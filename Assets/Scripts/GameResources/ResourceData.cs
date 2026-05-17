using UnityEngine;

namespace GameResources
{
    [CreateAssetMenu(menuName = "GameResources/Resource Item Data")]
    public class ResourceData : ScriptableObject
    {
        public string itemName;
        public Sprite itemSprite;
    }
}