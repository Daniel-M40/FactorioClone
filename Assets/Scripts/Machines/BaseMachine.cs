using System.Collections.Generic;
using Factory;
using GameResources.Factory;
using JetBrains.Annotations;
using Machines;
using Machines.Data;
using UnityEngine;
using UpgradeSystem.Data;

[RequireComponent(typeof(BoxCollider2D))]
[RequireComponent(typeof(SpriteRenderer))]
public abstract class BaseMachine : MonoBehaviour, IMachine
{
    [SerializeField] protected MachineConfigData machineData;
    [SerializeField] protected bool debugLog = false;
    
    [CanBeNull] protected Animator Animator;
    protected SpriteRenderer SpriteRenderer;
    protected BoxCollider2D BoxCollider2D;
    
    
    [Header("Connectors")]
    [SerializeField] protected List<Connectors> inputConnectors;
    [SerializeField] protected List<Connectors> outputConnectors;
    
    [Header("Debug Resource")]
    [SerializeField] protected GameObject resourcePrefab;
    
    //----------------
    // GRID SETTINGS
    //----------------
    [Header("Grid Settings")]
    [SerializeField] protected Vector2Int gridPosition;
    
    private bool _isQuitting = false;

    //as this machine spawns resources when being destroyed, we need to check if the application is closing as well
    private void OnApplicationQuit() => _isQuitting = true;
    
    public Vector2Int GridSize
    {
        get
        {
            bool rotated = Mathf.RoundToInt(transform.eulerAngles.z / 90f) % 2 != 0;
            var size = machineData.gridSize;
            return rotated ? new Vector2Int(size.y, size.x) : size;
        }
    }
    private float _cellSize = FactoryManager.Instance?.CellSize ?? 1f;
    public float CellSize { get => _cellSize; set => _cellSize = value; }
    public Vector2Int GridPosition { get => gridPosition; set => gridPosition = value; }
    
    
    //----------------
    // I/O SETTINGS
    //----------------
    public int MaxInputCapacity => machineData.maxInputCapacity;
    public int MaxOutputCapacity => machineData.maxOutputCapacity;
    public List<Connectors> OutputConnectors => outputConnectors;
    public List<Connectors> InputConnectors => inputConnectors;
    public bool IgnoreTargetInputSlot => machineData.ignoreTargetInputSlot;
    public bool InputsAcceptMultipleResourceTypes => machineData.inputsAcceptMultipleResourceTypes;
    
    protected EUpgradeCategory UpgradeCategory => machineData.upgradeCategory;
    
    //----------------
    // MACHINE SETTINGS
    //----------------
    public bool IsActive { get; protected set; }
    public bool BuildRequirements => CheckBuildRequirements();

    public Transform Transform => transform;
    public bool DebugLog => debugLog;

    #region Lifecycle

    protected virtual void Awake()
    {
        Animator = GetComponent<Animator>();
        BoxCollider2D = GetComponent<BoxCollider2D>();
        SpriteRenderer = GetComponent<SpriteRenderer>();
        
        int steps = Mathf.RoundToInt(transform.eulerAngles.z / 90f) % 4;
        if (steps < 0) steps += 4;
        
        foreach (var c in inputConnectors)
        {
            c.offset = RotateVector2Int(c.offset, steps);
            c.direction = RotateVector2Int(c.direction, steps);
            if (c.maxCapacity <= 0) c.maxCapacity = MaxInputCapacity;
        }
        foreach (var c in outputConnectors)
        {
            c.offset = RotateVector2Int(c.offset, steps);
            c.direction = RotateVector2Int(c.direction, steps);
            if (c.maxCapacity <= 0) c.maxCapacity = MaxOutputCapacity;
        }
    }

    /// <summary>
    /// Rotates a Vector2Int counter-clockwise by 90° * steps.
    /// </summary>
    private static Vector2Int RotateVector2Int(Vector2Int v, int steps)
    {
        steps = ((steps % 4) + 4) % 4;
        for (int i = 0; i < steps; i++)
            v = new Vector2Int(-v.y, v.x);
        return v;
    }

    protected virtual void Start()
    {
        FactoryManager.Instance?.AddMachine(this);
    }

    protected virtual void OnDestroy()
    {
        FactoryManager.Instance?.RemoveMachine(this);
        
        // release resources back to the item pool
        if (!_isQuitting)
        {
            for (int i = 0; i < inputConnectors.Count; i++)
            {
                var connector = inputConnectors[i];
                if (connector.IsEmpty) continue;
            }
            
            for (int i = 0; i < outputConnectors.Count; i++)
            {
                var connector = outputConnectors[i];
                if (connector.IsEmpty) continue;
            }
        }   
    }

    #endregion

    #region PUBLIC API

    public virtual bool TryAddInput(int slotIndex, FactoryItem itemData, int amount = 1)
    {
        var connector = inputConnectors[slotIndex];

        // Direct slot works
        if (InputsAcceptMultipleResourceTypes || connector.CanAccept(itemData))
        {
            connector.Add(itemData, amount);
            IsActive = true;
            return true;
        }

        // Find another slot with same type
        for (int i = 0; i < inputConnectors.Count; i++)
        {
            if (inputConnectors[i].CanAccept(itemData))
            {
                inputConnectors[i].Add(itemData, amount);
                IsActive = true;
                return true;
            }
        }

        return false;
    }

    public bool TryAddOutput(int slotIndex, FactoryItem itemData, int amount = 1)
    {
        var connector = outputConnectors[slotIndex];
        if (connector.IsBlocked) return false;

        connector.Add(itemData, amount);
        IsActive = true;
        return true;
    }

    public virtual void RemoveInput(int slotIndex, int amount = 1)
    {
        inputConnectors[slotIndex].Remove(amount);
        RecalculateActiveState();
    }

    public void RemoveOutput(int slotIndex, int amount = 1)
    {
        outputConnectors[slotIndex].Remove(amount);
        RecalculateActiveState();
    }

    public bool HasValidInputSlot(Vector2Int direction, out int slotIndex)
    {
        slotIndex = -1;
        for (int i = 0; i < inputConnectors.Count; i++)
        {
            if (inputConnectors[i].direction == direction && !inputConnectors[i].IsBlocked)
            {
                slotIndex = i;
                return true;
            }
        }
        return false;
    }

    #endregion

    public virtual void Action() { }

    protected void RecalculateActiveState()
    {
        for (int i = 0; i < inputConnectors.Count; i++)
            if (!inputConnectors[i].IsEmpty) { IsActive = true; return; }
        for (int i = 0; i < outputConnectors.Count; i++)
            if (!outputConnectors[i].IsEmpty) { IsActive = true; return; }

        IsActive = false;
    }

    protected virtual bool CheckBuildRequirements() => true;

    #region DEBUG
#if UNITY_EDITOR
    protected void OnDrawGizmos()
    {
        float size = _cellSize > 0 ? _cellSize :1f;
        
        foreach (var input in inputConnectors)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawSphere(transform.position + (Vector3)(Vector2)input.offset * size, 0.1f);
            Gizmos.DrawRay(transform.position + (Vector3)(Vector2)input.offset * size, (Vector3)(Vector2)input.direction * 0.3f);
        }

        foreach (var output in outputConnectors)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawSphere(transform.position + (Vector3)(Vector2)output.offset * size, 0.1f);
            Gizmos.DrawRay(transform.position + (Vector3)(Vector2)output.offset * size, (Vector3)(Vector2)output.direction * 0.3f);
        }
    }
#endif
    #endregion

    public virtual string GetStatusText()
    {
        if (inputConnectors[1].IsEmpty)
            return "Waiting for input";
        return "Idle";
    }
}