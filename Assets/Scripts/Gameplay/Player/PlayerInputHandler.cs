
using UnityEngine;
using UnityEngine.InputSystem;


    public class PlayerInputHandler : MonoBehaviour
    {
        [Tooltip("Sensitivity multiplier for moving the camera around")]
        public float LookSensitivity = 1f;

        [Tooltip("Additional sensitivity multiplier for WebGL")]
        public float WebglLookSensitivityMultiplier = 0.25f;

        [Tooltip("Limit to consider an input when using a trigger on a controller")]
        public float TriggerAxisThreshold = 0.4f;

        [Tooltip("Used to flip the vertical input axis")]
        public bool InvertYAxis = false;

        [Tooltip("Used to flip the horizontal input axis")]
        public bool InvertXAxis = false;

        GameFlowManager m_GameFlowManager;
        PlayerCharacterController m_PlayerCharacterController;
        bool m_FireInputWasHeld;

        private InputAction m_MoveAction;
        private InputAction m_LookAction;
        private InputAction m_JumpAction;
        private InputAction m_AimAction;
        private InputAction m_SprintAction;
        private InputAction m_CrouchAction;
        private bool m_GameplayInputLocked;
        private bool m_MovementInputLocked;

        public bool GameplayInputLocked => m_GameplayInputLocked;
        public bool MovementInputLocked => m_MovementInputLocked;

        void Start()
        {
            m_PlayerCharacterController = GetComponent<PlayerCharacterController>();
           
            m_GameFlowManager = FindFirstObjectByType<GameFlowManager>();
         
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            m_MoveAction = InputSystem.actions.FindAction("Player/Move");
            m_LookAction = InputSystem.actions.FindAction("Player/Look");
            m_JumpAction = InputSystem.actions.FindAction("Player/Jump");
            m_AimAction = InputSystem.actions.FindAction("Player/Aim");
            m_SprintAction = InputSystem.actions.FindAction("Player/Sprint");
            m_CrouchAction = InputSystem.actions.FindAction("Player/Crouch");

            m_MoveAction.Enable();
            m_LookAction.Enable();
            m_JumpAction.Enable();
         
            m_SprintAction.Enable();
            m_CrouchAction.Enable();
          
        }

        void LateUpdate()
        {
           
        }

        public bool CanProcessInput()
        {
            return !m_GameplayInputLocked &&
                   Cursor.lockState == CursorLockMode.Locked &&
                   !m_GameFlowManager.GameIsEnding;
        }

        public bool CanProcessMovementInput()
        {
            return CanProcessInput() && !m_MovementInputLocked;
        }

        public void SetGameplayInputLocked(bool locked)
        {
            m_GameplayInputLocked = locked;
        }

        public void SetMovementInputLocked(bool locked)
        {
            m_MovementInputLocked = locked;
        }

        public Vector3 GetMoveInput()
        {
            if (CanProcessMovementInput())
            {
                var input = m_MoveAction.ReadValue<Vector2>();
                Vector3 move = new Vector3(input.x, 0f, input.y);

                // constrain move input to a maximum magnitude of 1, otherwise diagonal movement might exceed the max move speed defined
                move = Vector3.ClampMagnitude(move, 1);

                return move;
            }

            return Vector3.zero;
        }

        public float GetLookInputsHorizontal()
        {
            if (!CanProcessInput())
                return 0.0f;
            
            float input = m_LookAction.ReadValue<Vector2>().x;

            if (InvertXAxis)
                input *= -1;

            input *= LookSensitivity;
            
#if UNITY_WEBGL
            // Mouse tends to be even more sensitive in WebGL due to mouse acceleration, so reduce it even more
            input *= WebglLookSensitivityMultiplier;
#endif

            return input;
        }

        public float GetLookInputsVertical()
        {
            if (!CanProcessInput())
                return 0.0f;
            
            float input = m_LookAction.ReadValue<Vector2>().y;

            if (InvertYAxis)
                input *= -1;

            input *= LookSensitivity;
            
#if UNITY_WEBGL
            // Mouse tends to be even more sensitive in WebGL due to mouse acceleration, so reduce it even more
            input *= WebglLookSensitivityMultiplier;
#endif

            return input;
        }

        public bool GetJumpInputDown()
        {
            if (CanProcessMovementInput())
            {
                return m_JumpAction.WasPressedThisFrame();
            }

            return false;
        }

        public bool GetJumpInputHeld()
        {
            if (CanProcessMovementInput())
            {
                return m_JumpAction.IsPressed();
            }

            return false;
        }

    
       

        public bool GetAimInputHeld()
        {
            if (CanProcessInput())
            {
                return m_AimAction.IsPressed();
            }

            return false;
        }

        public bool GetSprintInputHeld()
        {
            if (CanProcessMovementInput())
            {
                return m_SprintAction.IsPressed();
            }

            return false;
        }

        public bool GetCrouchInputDown()
        {
            if (CanProcessMovementInput())
            {
                return m_CrouchAction.WasPressedThisFrame();
            }

            return false;
        }

        public bool GetCrouchInputReleased()
        {
            if (CanProcessMovementInput())
            {
                return m_CrouchAction.WasReleasedThisFrame();
            }

            return false;
        }

    
    }
