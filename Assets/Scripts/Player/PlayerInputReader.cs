using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class PlayerInputReader : MonoBehaviour
{
    [SerializeField] private InputActionReference moveAction;

    private InputAction ownedMoveAction;

    public Vector2 Movement { get; private set; }

    private void OnEnable()
    {
        if (moveAction == null || moveAction.action == null ||
            moveAction.action.expectedControlType != "Vector2")
        {
            Debug.LogError("Assign the Player/Move Vector2 action to the input reader.", this);
            enabled = false;
            return;
        }

        // Own the lifecycle without toggling the shared project-wide action.
        ownedMoveAction = moveAction.action.Clone();
        ownedMoveAction.performed += ReadMovement;
        ownedMoveAction.canceled += ReadMovement;
        ownedMoveAction.Enable();
    }

    private void ReadMovement(InputAction.CallbackContext context)
    {
        Movement = Vector2.ClampMagnitude(context.ReadValue<Vector2>(), 1f);
    }

    private void OnDisable()
    {
        if (ownedMoveAction != null)
        {
            ownedMoveAction.performed -= ReadMovement;
            ownedMoveAction.canceled -= ReadMovement;
            ownedMoveAction.Disable();
            ownedMoveAction.Dispose();
            ownedMoveAction = null;
        }

        Movement = Vector2.zero;
    }
}
