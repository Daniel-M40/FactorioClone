using System.Collections.Generic;
using AudioSystem;
using CameraSystem;
using Factory;
using GridSystem;
using JetBrains.Annotations;
using Machines;
using Machines.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Building
{
    public class BuildManager : MonoBehaviour
    {
        [CanBeNull] public static BuildManager Instance { get; private set; }

        [Header("Machine Palette")]
        [SerializeField] private List<BuilderMachineDataSO> availableMachines;

        [Header("References")]
        [SerializeField] private MachinePlacementGrid placementGrid;
        [SerializeField] private PlayerInput playerInput;

        [Header("Ghost Settings")]
        [SerializeField] private Color ghostValidColor = new Color(0f, 1f, 0f, 0.4f);
        [SerializeField] private Color ghostInvalidColor = new Color(1f, 0f, 0f, 0.4f);

        [Header("Audio Settings")]
        [SerializeField] private AudioClip[] placementSfx;
        [SerializeField] private AudioClip[] invalidPlacementSfx;
        [SerializeField] private AudioClip[] removeSfx;
        
        // Runtime state
        private int _selectedMachineIndex = 0;
        private int _currentRotation = 0; // 0-3 (x 90 degrees)
        private Camera _camera;

        // Ghost preview
        private GameObject _ghostInstance;
        private SpriteRenderer _ghostRenderer;
        private Vector2Int _currentGridPos;
        private bool _canPlace;

        // Drag state (for conveyors)
        private bool _isDragging;
        private Vector2Int _dragStartPos;
        private List<Vector2Int> _dragPath = new List<Vector2Int>();
        private List<GameObject> _dragGhosts = new List<GameObject>();

        // Input action references
        private InputAction _placeAction;
        private InputAction _removeAction;
        private InputAction _rotateAction;
        private InputAction _cycleNextAction;
        private InputAction _cyclePrevAction;
        private InputAction _mousePositionAction;
        private InputAction _zoomAction;

        public IReadOnlyList<BuilderMachineDataSO> AvailableMachines => availableMachines;
        public event System.Action<int> OnMachineSelected;
        
        public BuilderMachineDataSO SelectedMachine =>
            availableMachines != null && availableMachines.Count > 0
                ? availableMachines[_selectedMachineIndex]
                : null;

        #region Lifecycle

        private void Awake()
        {
            Instance = Instance ?? this;
            if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _camera = Camera.main;

            // Cache input actions
            var buildingMap = playerInput.actions.FindActionMap("Building");
            _placeAction = buildingMap.FindAction("Place");
            _removeAction = buildingMap.FindAction("Remove");
            _rotateAction = buildingMap.FindAction("Rotate");
            _cycleNextAction = buildingMap.FindAction("CycleMachineNext");
            _cyclePrevAction = buildingMap.FindAction("CycleMachinePrev");
            _mousePositionAction = buildingMap.FindAction("MousePosition");

            var cameraMap = playerInput.actions.FindActionMap("Camera");
            _zoomAction = cameraMap.FindAction("Zoom");
        }

        private void Start()
        {
            // Ensure action maps are enabled
            playerInput.actions.FindActionMap("Building").Enable();
            playerInput.actions.FindActionMap("Camera").Enable();

            RefreshGhost();
        }

        private void OnEnable()
        {
            //Place Action
            _placeAction.started += OnPlaceStarted;
            _placeAction.canceled += OnPlaceCanceled;
            
            //Remove Action
            _removeAction.performed += OnRemovePerformed;
            
            //Rotate Action
            _rotateAction.performed += OnRotatePerformed;
            
            //Cycle Next / Previous Action
            _cycleNextAction.performed += OnCycleNextPerformed;
            _cyclePrevAction.performed += OnCyclePrevPerformed;
            
            //Zoom In / Out Action
            _zoomAction.performed += OnScrollPerformed;
        }

        private void OnDisable()
        {
            _placeAction.started -= OnPlaceStarted;
            _placeAction.canceled -= OnPlaceCanceled;
            _removeAction.performed -= OnRemovePerformed;
            _rotateAction.performed -= OnRotatePerformed;
            _cycleNextAction.performed -= OnCycleNextPerformed;
            _cyclePrevAction.performed -= OnCyclePrevPerformed;
            _zoomAction.performed -= OnScrollPerformed;
        }

        private void Update()
        {
            UpdateGhostPosition();

            if (_isDragging)
            {
                UpdateDragPath();
            }

            if (_removeAction.IsPressed())
            {
                RemoveMachine();
            }
            
            for (int i = 0; i < Mathf.Min(availableMachines.Count, 9); i++)
            {
                if (Keyboard.current[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame)
                {
                    SelectMachine(i);
                    return;
                }
            }
        }

        private void OnDestroy()
        {
            if (_ghostInstance != null) Destroy(_ghostInstance);
            ClearDragGhosts();
            Instance = Instance == this ? null : Instance;
        }

        #endregion

        #region Ghost Preview

        private void RefreshGhost()
        {
            if (_ghostInstance != null)
                Destroy(_ghostInstance);

            var machineData = SelectedMachine;
            if (machineData == null || machineData.prefab == null) return;

            _ghostInstance = Instantiate(machineData.prefab);
            _ghostInstance.name = "GhostPreview";

            // Disable all behaviour components (ghost is visual only)
            foreach (var mb in _ghostInstance.GetComponentsInChildren<MonoBehaviour>())
            {
                if (mb != null)
                    mb.enabled = false;
            }
            foreach (var col in _ghostInstance.GetComponentsInChildren<Collider2D>())
            {
                if (col != null)
                    col.enabled = false;
            }
            
            _ghostRenderer = _ghostInstance.GetComponent<SpriteRenderer>();
            
            if (_ghostRenderer != null)
            {
                _ghostRenderer.color = ghostValidColor;
                _ghostRenderer.sortingOrder = 100;
            }

            ApplyRotationToGhost();
        }

        private void UpdateGhostPosition()
        {
            if (_ghostInstance == null) return;

            Vector2 mouseScreen = _mousePositionAction.ReadValue<Vector2>();
            Vector2 worldPos = _camera.ScreenToWorldPoint(mouseScreen);

            Vector2Int gridPos = placementGrid.WorldToGrid(worldPos);
            _currentGridPos = gridPos;

            Vector3 snappedWorld = placementGrid.GridToWorld(gridPos);
            _ghostInstance.transform.position = snappedWorld;

            var ghostMachine = _ghostInstance.GetComponent<BaseMachine>();
            _canPlace = placementGrid.CanBuildAt(gridPos, ghostMachine.GridSize) && ghostMachine.BuildRequirements;
            
            if (_ghostRenderer != null)
                _ghostRenderer.color = _canPlace ? ghostValidColor : ghostInvalidColor;
        }

        private void ApplyRotationToGhost()
        {
            if (_ghostInstance == null) return;
            _ghostInstance.transform.rotation = Quaternion.Euler(0, 0, -_currentRotation * 90f);
        }

        #endregion

        #region Placement

        private void OnPlaceStarted(InputAction.CallbackContext ctx)
        {
            if (SelectedMachine == null) return;

            if (SelectedMachine.isConveyor)
            {
                _isDragging = true;
                _dragStartPos = _currentGridPos;
                _dragPath.Clear();
                _dragPath.Add(_dragStartPos);
            }
            else
            {
                PlaceMachineAt(_currentGridPos);
            }
        }

        private void OnPlaceCanceled(InputAction.CallbackContext ctx)
        {
            if (_isDragging)
            {
                PlaceConveyorPath();
                _isDragging = false;
                ClearDragGhosts();
            }
        }

        private void PlaceMachineAt(Vector2Int gridPos)
        {
            var ghostMachine = _ghostInstance.GetComponent<BaseMachine>();
            
            if (!placementGrid.CanBuildAt(gridPos, ghostMachine.GridSize) || !ghostMachine.BuildRequirements)
            {
                AudioManager.Instance?.PlayRandomSFX(invalidPlacementSfx);
                return;
            }
            
            AudioManager.Instance?.PlayRandomSFX(placementSfx);
            
            if (SelectedMachine == null || SelectedMachine.prefab == null) return;

            Vector3 worldPos = placementGrid.GridToWorld(gridPos);
            Quaternion rotation = SelectedMachine.isConveyor 
                ? Quaternion.identity 
                : Quaternion.Euler(0, 0, -_currentRotation * 90f);
            var placed = Instantiate(SelectedMachine.prefab, worldPos, rotation);
            
            // Machine self-registers with FactoryManager via BaseMachine.Start()
        }


        #endregion

        #region Removal

        private void RemoveMachine()
        {
            Vector2 mouseScreen = _mousePositionAction.ReadValue<Vector2>();
            Vector2 worldPos = _camera.ScreenToWorldPoint(mouseScreen);
            Vector2Int gridPos = placementGrid.WorldToGrid(worldPos);

            IMachine machine = placementGrid.GetMachineAtTargetPosition(gridPos);
            if (machine == null) return;

            AudioManager.Instance?.PlayRandomSFX(removeSfx);
            FactoryManager.Instance?.RemoveMachine(machine);

            if (machine.Transform != null)
                Destroy(machine.Transform.gameObject);
        }
        
        private void OnRemovePerformed(InputAction.CallbackContext ctx)
        {
            RemoveMachine();
        }
        
        #endregion

        #region Rotation

        private void OnRotatePerformed(InputAction.CallbackContext ctx)
        {
            _currentRotation = (_currentRotation + 1) % 4;
            ApplyRotationToGhost();
        }

        private void OnScrollPerformed(InputAction.CallbackContext ctx)
        {
            // Only handle rotation if Shift is held
            if (Keyboard.current == null || !Keyboard.current.shiftKey.isPressed) return;

            Vector2 scroll = ctx.ReadValue<Vector2>();
            if (scroll.y > 0)
                _currentRotation = (_currentRotation + 1) % 4;
            else if (scroll.y < 0)
                _currentRotation = (_currentRotation + 3) % 4;

            ApplyRotationToGhost();
            CameraController.Instance?.ConsumeZoomThisFrame();
        }

        #endregion

        #region Machine Cycling

        private void OnCycleNextPerformed(InputAction.CallbackContext ctx)
        {
            if (availableMachines == null || availableMachines.Count == 0) return;
            SelectMachine((_selectedMachineIndex + 1) % availableMachines.Count);
        }

        private void OnCyclePrevPerformed(InputAction.CallbackContext ctx)
        {
            if (availableMachines == null || availableMachines.Count == 0) return;
            SelectMachine((_selectedMachineIndex - 1 + availableMachines.Count) % availableMachines.Count);
        }

        #endregion

        #region Conveyor Drag-to-Place

        private void UpdateDragPath()
        {
            Vector2Int endPos = _currentGridPos;
    
            if (_dragPath.Count == 0)
            {
                _dragPath.Add(endPos);
                UpdateDragGhosts();
                return;
            }

            Vector2Int last = _dragPath[^1];
            if (endPos == last) return;

            // Only allow orthogonal single-step moves
            Vector2Int diff = endPos - last;
            if (Mathf.Abs(diff.x) + Mathf.Abs(diff.y) != 1)
            {
                // Mouse jumped multiple cells — fill in the gap along the dominant axis
                FillGap(last, endPos);
            }
            else
            {
                AppendPosition(endPos);
            }

            UpdateDragGhosts();
        }

        private void FillGap(Vector2Int from, Vector2Int to)
        {
            Vector2Int current = from;
            while (current != to)
            {
                Vector2Int diff = to - current;
                Vector2Int step;

                if (Mathf.Abs(diff.x) >= Mathf.Abs(diff.y))
                    step = new Vector2Int(diff.x > 0 ? 1 : -1, 0);
                else
                    step = new Vector2Int(0, diff.y > 0 ? 1 : -1);

                current += step;
                AppendPosition(current);
            }
        }

        private void AppendPosition(Vector2Int pos)
        {
            // If backtracking, remove last instead of adding
            if (_dragPath.Count >= 2 && pos == _dragPath[_dragPath.Count - 2])
            {
                _dragPath.RemoveAt(_dragPath.Count - 1);
            }
            else if (!_dragPath.Contains(pos))
            {
                _dragPath.Add(pos);
            }
        }

        /// <summary>
        /// Place conveyor path based on drag path generated by the user
        /// </summary>
        private void PlaceConveyorPath()
        {
            if (SelectedMachine == null || SelectedMachine.prefab == null) return;

            //dirt flag to check if we successfully place anything
            bool successfullyPlaced = false;
            
            for (int i = 0; i < _dragPath.Count; i++)
            {
                Vector2Int pos = _dragPath[i];
                
                //check if this particular conveyor can build here
                if (!placementGrid.CanBuildAt(pos, Vector2Int.one) || !_ghostInstance.GetComponent<BaseMachine>().BuildRequirements) continue;

                successfullyPlaced = true;
                
                Vector3 worldPos = placementGrid.GridToWorld(pos);
                GameObject placed = Instantiate(SelectedMachine.prefab, worldPos, Quaternion.identity);

                Conveyor conveyor = placed.GetComponent<Conveyor>();
                if (conveyor != null)
                {
                    var direction = DetermineConveyorDirection(i, _dragPath);
                    conveyor.SetDirection(direction);
                }
            }
            
            
            foreach (var pos in _dragPath)
            {
                var machine = FactoryManager.Instance?.GetMachineAt(pos);
                if (machine is Conveyor belt)
                {
                    belt.RecalculateDirection();

                    NotifyNeighbourConveyors(pos);
                }
            }

            if (successfullyPlaced)
            {
                AudioManager.Instance?.PlayRandomSFX(placementSfx);
            }
        }
        
        private void NotifyNeighbourConveyors(Vector2Int pos)
        {
            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            for (int i = 0; i < dirs.Length; i++)
            {
                var neighbour = FactoryManager.Instance?.GetMachineAt(pos + dirs[i]);
                if (neighbour is Conveyor belt)
                    belt.RecalculateDirection();
            }
        }

        private Conveyor.EConveyorIODirection DetermineConveyorDirection(int index, List<Vector2Int> path)
        {
            Vector2Int curr = path[index];

            // Input direction = where items come FROM
            Vector2Int inputDir;
            // Output direction = where items GO TO
            Vector2Int outputDir;

            if (path.Count == 1)
            {
                // Single belt, use current rotation to determine direction
                return RotationToConveyorDirection(_currentRotation);
            }

            if (index == 0)
            {
                // First belt: input = opposite of output
                outputDir = path[1] - curr;
                inputDir = -outputDir;
            }
            else if (index == path.Count - 1)
            {
                // Last belt: output = opposite of input
                inputDir = path[index - 1] - curr;
                outputDir = -inputDir;
            }
            else
            {
                // Middle belt: direction from neighbours
                inputDir = path[index - 1] - curr;
                outputDir = path[index + 1] - curr;
            }

            return MapToConveyorDirection(inputDir, outputDir);
        }

        private Conveyor.EConveyorIODirection RotationToConveyorDirection(int rotation)
        {
            return rotation switch
            {
                0 => Conveyor.EConveyorIODirection.LeftRight,
                1 => Conveyor.EConveyorIODirection.DownUp,
                2 => Conveyor.EConveyorIODirection.RightLeft,
                3 => Conveyor.EConveyorIODirection.UpDown,
                _ => Conveyor.EConveyorIODirection.LeftRight
            };
        }

        private Conveyor.EConveyorIODirection MapToConveyorDirection(Vector2Int input, Vector2Int output)
        {
            // Straight cases
            if (input == Vector2Int.left && output == Vector2Int.right)
                return Conveyor.EConveyorIODirection.LeftRight;
            if (input == Vector2Int.right && output == Vector2Int.left)
                return Conveyor.EConveyorIODirection.RightLeft;
            if (input == Vector2Int.down && output == Vector2Int.up)
                return Conveyor.EConveyorIODirection.DownUp;
            if (input == Vector2Int.up && output == Vector2Int.down)
                return Conveyor.EConveyorIODirection.UpDown;

            // Corner cases
            if (input == Vector2Int.left && output == Vector2Int.up)
                return Conveyor.EConveyorIODirection.CornerLeftUp;
            if (input == Vector2Int.left && output == Vector2Int.down)
                return Conveyor.EConveyorIODirection.CornerLeftDown;
            if (input == Vector2Int.right && output == Vector2Int.up)
                return Conveyor.EConveyorIODirection.CornerRightUp;
            if (input == Vector2Int.right && output == Vector2Int.down)
                return Conveyor.EConveyorIODirection.CornerRightDown;
            if (input == Vector2Int.up && output == Vector2Int.left)
                return Conveyor.EConveyorIODirection.CornerUpLeft;
            if (input == Vector2Int.up && output == Vector2Int.right)
                return Conveyor.EConveyorIODirection.CornerUpRight;
            if (input == Vector2Int.down && output == Vector2Int.left)
                return Conveyor.EConveyorIODirection.CornerDownLeft;
            if (input == Vector2Int.down && output == Vector2Int.right)
                return Conveyor.EConveyorIODirection.CornerDownRight;

            // Fallback
            return Conveyor.EConveyorIODirection.LeftRight;
        }

        private void UpdateDragGhosts()
        {
            ClearDragGhosts();

            if (SelectedMachine == null || SelectedMachine.prefab == null) return;

            foreach (var pos in _dragPath)
            {
                Vector3 worldPos = placementGrid.GridToWorld(pos);
                var ghost = Instantiate(SelectedMachine.prefab, worldPos, Quaternion.identity);
                ghost.name = "DragGhost";

                foreach (var mb in ghost.GetComponentsInChildren<MonoBehaviour>())
                    mb.enabled = false;
                foreach (var col in ghost.GetComponentsInChildren<Collider2D>())
                    col.enabled = false;

                var sr = ghost.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    bool canBuild = placementGrid.CanBuildAt(pos, new Vector2Int(1, 1));
                    sr.color = canBuild ? ghostValidColor : ghostInvalidColor;
                    sr.sortingOrder = 100;
                }

                _dragGhosts.Add(ghost);
            }
        }

        private void ClearDragGhosts()
        {
            foreach (var ghost in _dragGhosts)
                if (ghost != null) Destroy(ghost);
            _dragGhosts.Clear();
        }

        private bool PathEquals(List<Vector2Int> a, List<Vector2Int> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++)
            {
                if (a[i] != b[i]) return false;
            }
            return true;
        }

        #endregion
        
        public void SelectMachine(int index)
        {
            if (index < 0 || index >= availableMachines.Count) return;
            _selectedMachineIndex = index;
            _currentRotation = 0;
            RefreshGhost();
            OnMachineSelected?.Invoke(index);
        }
    }
}