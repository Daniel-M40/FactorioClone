using System;
using System.Collections.Generic;
using AudioSystem;
using Components;
using JetBrains.Annotations;
using MapGenerationSystem;
using UnityEngine;
using UnityEngine.InputSystem;
using Utilities;

namespace Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(BasicMovement))]
    public class PlayerScript : MonoBehaviour
    {
        private static readonly string Direction = "Direction";
        private static readonly string Speed = "Speed";
        
        [Header("Animation")] 
        [SerializeField] private Animator _animator; 
        
        [Header("SFX")] 
        [SerializeField] private AudioClip[] grassFootstepsSfx;
        [SerializeField] private AudioClip[] dirtFootstepsSfx;
        [SerializeField] private AudioClip[] metalFootstepsSfx;
        [SerializeField] private AudioClip[] meleeMissSfx;
        
        private CountdownTimer _footstepTimer;
        [SerializeField] private float footstepTime = 0.2f;
    
        private IMovement _movement;
        private PlayerInput _playerInput;
    
        private SpriteRenderer _spriteRenderer;
        private Collider2D _collider;

        private int _lastDirection = 0;
        
        #region Lifecycle
    
        void Awake()
        {
            _playerInput = GetComponent<PlayerInput>();
            _movement = GetComponent<IMovement>();
            _collider = GetComponent<Collider2D>();
            _movement = GetComponent<BasicMovement>();
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _animator = GetComponent<Animator>();
        }

        private void Start()
        {
            if (_playerInput == null)
            {
                Debug.LogError("_playerInput is NULL");
            }

            if (_movement == null)
            {
                Debug.LogError("_movement is NULL");
            }

            if (_collider == null)
            {
                Debug.LogError("_collider is NULL");
            }

            if (_spriteRenderer == null)
            {
                Debug.LogError("_spriteRenderer is NULL");
            }

            if (_animator == null)
            {
                Debug.LogError("_animator is NULL");
            }

            _footstepTimer = new CountdownTimer(footstepTime);
            _footstepTimer.OnTimerStop += () =>
            {
                //check what tile the player is on
                var footstepSound = MapGeneration.Instance?.GetBiomeAtWorldPosition(transform.position);
                
                switch (footstepSound)
                {
                    case EBiomeType.Grass:
                        AudioManager.Instance?.PlayRandomSFX(grassFootstepsSfx);
                        break;
                    case EBiomeType.Ore:
                    case EBiomeType.Dirt:
                        AudioManager.Instance?.PlayRandomSFX(dirtFootstepsSfx);
                        break;
                }
            };

            MapGeneration.Instance.OnMapGeneratedFinished += MovePosToValidGrassPosition;
            
            Debug.Log(Application.persistentDataPath);
        }

        private void MovePosToValidGrassPosition()
        {
            Vector3 pos = (Vector3)MapGeneration.Instance?.FindBiomeTypeBasedOnRadius(50, EBiomeType.Grass);
            transform.position = pos;
        }

        private void Update()
        {
            _movement.Move();
    
            if (_movement.IsMoving)
            {
                _footstepTimer.Tick(Time.deltaTime);
                
                if (!_footstepTimer.IsRunning)
                    _footstepTimer.Start();
            }
            else
            {
                _footstepTimer.Stop();
            }
        }

        #endregion
    
        // -------------------- Input System Callbacks --------------------

        // Called by the Input System when movement input is received
        public void OnMove(InputAction.CallbackContext context)
        {
            Vector2 dir = context.ReadValue<Vector2>();
            
            //strict 4 directional movement
            if (Mathf.Abs(dir.x) > Mathf.Abs(dir.y))
            {
                dir.y = 0;
            }
            else
            {
                dir.x = 0;
            }
            
            Vector3 movement = new Vector3(dir.x, dir.y, 0);
            
            //set DIRECTION and SPEED for the animator
            _animator.SetFloat(Speed, movement.magnitude);

            //BACK
            if (dir.y > 0f)
            {
                _lastDirection = 1;
                _animator.SetInteger(Direction, _lastDirection);
            }
            //FRONT
            else if (dir.y < 0f)
            {
                _lastDirection = 0;
                _animator.SetInteger(Direction, _lastDirection);
            }
            //LEFT
            else if (dir.x < 0f)
            {
                _lastDirection = 2;
                _animator.SetInteger(Direction, _lastDirection);
            }
            //RIGHT
            else if (dir.x > 0f)
            {
                _lastDirection = 3;
                _animator.SetInteger(Direction, _lastDirection );
            }
            else
            {
                _animator.SetInteger(Direction, _lastDirection);
            }
            
            this._movement.UpdateInput(movement.normalized);
        }

        public void OnInteract(InputAction.CallbackContext context)
        {
            _animator.SetTrigger("Axe");
            
            AudioManager.Instance?.PlayRandomSFX(meleeMissSfx);
        }
    }
}
