using UnityEngine;

namespace Components
{
    public interface IMovement
    {
        bool IsMoving { get; }
        
        void Move();
        void UpdateInput(Vector3 movementNormalised);
        void SetMaxSpeed(float maxSpeed);
    }
}