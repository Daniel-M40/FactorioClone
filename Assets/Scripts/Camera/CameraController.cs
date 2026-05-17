using JetBrains.Annotations;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CameraSystem
{
    public class CameraController : MonoBehaviour
    {
        [CanBeNull] public static CameraController Instance { get; private set; }

        [Header("Follow Target")]
        [SerializeField] private Transform playerTransform;

        [Header("Zoom Settings")]
        [SerializeField] private float defaultZoom = 5f;
        [SerializeField] private float minZoom = 2f;
        [SerializeField] private float maxZoom = 15f;
        [SerializeField] private float zoomSpeed = 2f;
        [SerializeField] private float zoomSmoothTime = 0.15f;

        [Header("Pan Settings")]
        [SerializeField] private float panSpeed = 0.5f;

        [Header("Follow Settings")]
        [SerializeField] private float followSmoothTime = 0.2f;

        [Header("Input")]
        [SerializeField] private PlayerInput playerInput;

        // Runtime state
        private Camera _camera;
        private float _targetZoom;
        private float _currentZoomVelocity;
        private Vector3 _panOffset = Vector3.zero;
        private Vector3 _followVelocity = Vector3.zero;
        private bool _isPanning;
        private bool _zoomConsumedThisFrame;

        // Input actions (from Camera action map)
        private InputAction _zoomAction;
        private InputAction _panToggleAction;
        private InputAction _panDeltaAction;

        private void Awake()
        {
            Instance = Instance ?? this;
            if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _camera = GetComponentInChildren<Camera>();
            _targetZoom = defaultZoom;

            if (_camera != null)
            {
                _camera.orthographicSize = defaultZoom;
            }

            var cameraMap = playerInput.actions.FindActionMap("Camera");
            _zoomAction = cameraMap.FindAction("Zoom");
            _panToggleAction = cameraMap.FindAction("PanToggle");
            _panDeltaAction = cameraMap.FindAction("PanDelta");
        }

        private void OnEnable()
        {
            _zoomAction.performed += OnZoom;
            _panToggleAction.started += OnPanStarted;
            _panToggleAction.canceled += OnPanCanceled;
        }

        private void OnDisable()
        {
            _zoomAction.performed -= OnZoom;
            _panToggleAction.started -= OnPanStarted;
            _panToggleAction.canceled -= OnPanCanceled;
        }

        private void LateUpdate()
        {
            if (playerTransform == null) return;

            // Follow player + pan offset
            Vector3 targetPos = playerTransform.position + _panOffset;
            targetPos.z = transform.position.z;

            transform.position = Vector3.SmoothDamp(
                transform.position, targetPos, ref _followVelocity, followSmoothTime);

            // Smooth zoom
            if (_camera != null)
            {
                _camera.orthographicSize = Mathf.SmoothDamp(
                    _camera.orthographicSize, _targetZoom, ref _currentZoomVelocity, zoomSmoothTime);
            }

            // Pan via mouse delta while middle mouse held
            if (_isPanning)
            {
                Vector2 delta = _panDeltaAction.ReadValue<Vector2>();
                float scale = _camera != null ? _camera.orthographicSize / defaultZoom : 1f;
                _panOffset -= new Vector3(delta.x, delta.y, 0f) * (panSpeed * scale * Time.deltaTime);
            }

            _zoomConsumedThisFrame = false;
        }

        private void OnDestroy()
        {
            Instance = Instance == this ? null : Instance;
        }

        #region Input Callbacks

        private void OnZoom(InputAction.CallbackContext ctx)
        {
            if (_zoomConsumedThisFrame) return;

            // Skip zoom if Shift is held (Shift+Scroll = rotate in BuildManager)
            if (Keyboard.current != null && Keyboard.current.shiftKey.isPressed) return;

            Vector2 scroll = ctx.ReadValue<Vector2>();
            _targetZoom -= scroll.y * zoomSpeed * 0.01f;
            _targetZoom = Mathf.Clamp(_targetZoom, minZoom, maxZoom);
        }

        private void OnPanStarted(InputAction.CallbackContext ctx)
        {
            _isPanning = true;
        }

        private void OnPanCanceled(InputAction.CallbackContext ctx)
        {
            _isPanning = false;
        }

        #endregion

        #region PUBLIC API

        /// <summary>
        /// Called by BuildManager when Shift+Scroll is used for rotation.
        /// Prevents the same scroll event from also zooming.
        /// </summary>
        public void ConsumeZoomThisFrame()
        {
            _zoomConsumedThisFrame = true;
        }

        /// <summary>
        /// Recenters the camera on the player, clearing any pan offset.
        /// </summary>
        public void ResetPan()
        {
            _panOffset = Vector3.zero;
        }

        #endregion
    }
}
