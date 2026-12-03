using Tumble.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Tumble.Presentation
{
    // The only place gameplay input is read.
    public sealed class LocalCommandSource : MonoBehaviour, ICommandSource
    {
        [SerializeField] InputActionAsset actions;
        [SerializeField] float lookDegreesPerPixel = 0.12f;
        [SerializeField] float stickLookDegreesPerSecond = 180f;
        [SerializeField] float startPitch = 20f;
        [SerializeField] float minPitch = -20f;
        [SerializeField] float maxPitch = 60f;

        InputActionMap map;
        InputAction move;
        InputAction look;
        InputAction lookStick;
        InputAction jump;
        InputAction dive;
        InputAction grab;
        InputAction recenter;
        bool jumpLatched;
        bool diveLatched;
        bool recenterLatched;

        public float LookYaw { get; private set; }
        public float LookPitch { get; private set; }
        public float MaxPitch => maxPitch;
        public float TimeSinceLookInput { get; private set; } = 10f;

        void Awake()
        {
            BindActions();
            LookPitch = startPitch;
        }

        void BindActions()
        {
            if (actions == null)
                return;
            map = actions.FindActionMap("Runner", true);
            move = map.FindAction("Move", true);
            look = map.FindAction("Look", true);
            lookStick = map.FindAction("LookStick", false);
            jump = map.FindAction("Jump", true);
            dive = map.FindAction("Dive", true);
            grab = map.FindAction("Grab", true);
            recenter = map.FindAction("Recenter", false);
        }

        void OnEnable()
        {
            if (map == null)
                BindActions();
            if (map != null && map.asset != null)
                map.Enable();
            SetCursorLocked(true);
        }

        void OnDisable()
        {
            if (map != null && map.asset != null)
                map.Disable();
            SetCursorLocked(false);
        }

        void Update()
        {
            TimeSinceLookInput += Time.deltaTime;

            if (jump.WasPressedThisFrame())
                jumpLatched = true;
            if (dive.WasPressedThisFrame())
                diveLatched = true;
            if (recenter != null && recenter.WasPressedThisFrame())
                recenterLatched = true;

            if (lookStick != null)
            {
                Vector2 stick = lookStick.ReadValue<Vector2>();
                if (stick.sqrMagnitude > 0.0001f)
                {
                    TimeSinceLookInput = 0f;
                    float step = stickLookDegreesPerSecond * Time.deltaTime;
                    LookYaw = Mathf.Repeat(LookYaw + stick.x * step, 360f);
                    LookPitch = Mathf.Clamp(LookPitch - stick.y * step, minPitch, maxPitch);
                }
            }

            UpdateCursorLock();
            if (Cursor.lockState != CursorLockMode.Locked)
                return;

            Vector2 delta = look.ReadValue<Vector2>();
            if (delta.sqrMagnitude > 0.0001f)
                TimeSinceLookInput = 0f;
            LookYaw = Mathf.Repeat(LookYaw + delta.x * lookDegreesPerPixel, 360f);
            LookPitch = Mathf.Clamp(LookPitch - delta.y * lookDegreesPerPixel, minPitch, maxPitch);
        }

        public void SetLookYaw(float yaw)
        {
            LookYaw = Mathf.Repeat(yaw, 360f);
        }

        public void SetLook(float yaw, float pitch)
        {
            LookYaw = Mathf.Repeat(yaw, 360f);
            LookPitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }

        public bool ConsumeRecenterPressed()
        {
            if (!recenterLatched)
                return false;
            recenterLatched = false;
            return true;
        }

        public PlayerCommand CreateCommand(int tick)
        {
            var command = new PlayerCommand
            {
                Tick = tick,
                Move = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f),
                LookYaw = LookYaw,
                JumpPressed = jumpLatched,
                JumpHeld = jump.IsPressed(),
                DivePressed = diveLatched,
                GrabHeld = grab.IsPressed(),
            };
            jumpLatched = false;
            diveLatched = false;
            return command;
        }

        void UpdateCursorLock()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                SetCursorLocked(false);
            else if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
                SetCursorLocked(true);
        }

        static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
