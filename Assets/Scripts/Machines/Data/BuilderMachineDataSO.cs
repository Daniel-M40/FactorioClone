using UnityEngine;

namespace Machines.Data
{
    [CreateAssetMenu(menuName = "Machine/Machine Data")]
    public class BuilderMachineDataSO : ScriptableObject
    {
        [Header("Identity")]
        public string machineName;
        public Sprite icon;

        [Header("Placement")]
        public GameObject prefab;
        public Vector2Int size = Vector2Int.one;
        public bool isConveyor = false;
    }
}
