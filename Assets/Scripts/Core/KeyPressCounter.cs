// Test component for the play bot's sample script (order 176).
// develop has no value that a key changes, so this counter stands in as the bot's evidence until the jam's own code lands.
// Read through an Input System action, so it hears every keyboard, the bot's virtual one too, by the real input path.
using UnityEngine;
using UnityEngine.InputSystem;

namespace Core
{
    /// <summary>Counts how many times a key is pressed, through an Input System action bound to one control path.</summary>
    public sealed class KeyPressCounter : MonoBehaviour
    {
        [Tooltip("The Input System control path whose presses are counted, such as <Keyboard>/space.")]
        [SerializeField] private string _controlPath = "<Keyboard>/space";

        private InputAction _action;

        /// <summary>How many presses came since the scene started.</summary>
        public int Count { get; private set; }

        private void OnEnable()
        {
            _action = new InputAction("KeyPressCounter", InputActionType.Button, _controlPath);
            _action.performed += OnPerformed;
            _action.Enable();
        }

        private void OnDisable()
        {
            if (_action == null)
            {
                return;
            }

            _action.performed -= OnPerformed;
            _action.Disable();
            _action.Dispose();
            _action = null;
        }

        private void OnPerformed(InputAction.CallbackContext context)
        {
            Count++;
        }
    }
}
