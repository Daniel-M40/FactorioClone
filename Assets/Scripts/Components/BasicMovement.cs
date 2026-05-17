using System;
using UnityEngine;

namespace Components
{
    [Serializable]
    [RequireComponent(typeof(Rigidbody2D))]
    public class BasicMovement : MonoBehaviour, IMovement
    {
        [Tooltip("Maximum speed the player can reach")]
        [SerializeField] private float maxSpeed = 5f;
        
        private Rigidbody2D _rb;
    
        // Current movement input vector
        private Vector3 _movementInput = Vector3.zero; 
        public bool bStopMoving = false;

        private void Start()
        {
            // Initialise runtime values
            _rb = GetComponent<Rigidbody2D>();
        }

        public bool IsMoving => _movementInput.sqrMagnitude > 0.01f;

        public void Move()
        {
            _rb.linearVelocity = _movementInput * maxSpeed;
        }

        public void UpdateInput(Vector3 movementNormalised)
        {
            _movementInput = movementNormalised;
        }

        public void SetMaxSpeed(float maxSpeed) => this.maxSpeed = maxSpeed;

        public void IncreaseMoveSpeed(float value)
        {
            maxSpeed += value;
        }
    }
}