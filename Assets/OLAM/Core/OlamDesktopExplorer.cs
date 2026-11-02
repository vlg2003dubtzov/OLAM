using UnityEngine;
using UnityEngine.InputSystem;

namespace Olam.Core
{
    /// <summary>
    /// Ходьба WASD + обзор мышью на 360° для desktop-проверки пространств (без XR).
    /// Вешается на игрока с CharacterController; камера — дочерняя.
    /// Esc — освободить курсор; ПКМ — снова захватить. F11 / Alt+Enter — полный экран (OlamDisplayMode).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class OlamDesktopExplorer : MonoBehaviour
    {
        [SerializeField] Transform look;
        [SerializeField] float walkSpeed = 4.2f;
        [SerializeField] float sprintMul = 1.65f;
        [SerializeField] float mouseSensitivity = 0.12f;
        [SerializeField] float gravity = -18f;
        [SerializeField] float pitchMin = -85f;
        [SerializeField] float pitchMax = 85f;
        [SerializeField] bool lockCursorOnStart = true;
        [Tooltip("Если провалились ниже — подтянуть на пол.")]
        [SerializeField] float rescueBelowY = -0.5f;

        CharacterController controller;
        float yaw, pitch;
        float verticalVel;
        bool cursorLocked;
        float ungroundedTime;
        float nextRescueCheck;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (look == null)
            {
                var cam = GetComponentInChildren<Camera>();
                if (cam != null) look = cam.transform;
            }
            if (look != null)
            {
                var e = look.localEulerAngles;
                pitch = e.x > 180f ? e.x - 360f : e.x;
                yaw = transform.eulerAngles.y;
            }
        }

        void Start()
        {
            SnapToGround();
            if (lockCursorOnStart) SetCursorLock(true);
        }

        /// <summary>
        /// Самая верхняя твёрдая поверхность под XZ. Нужно, чтобы не «залипнуть» на WalkFloor
        /// под рельефом тугая/пустыни (видна изнанка меша).
        /// </summary>
        void SnapToGround()
        {
            var x = transform.position.x;
            var z = transform.position.z;
            // высокий старт — даже если уже под землёй
            var origin = new Vector3(x, Mathf.Max(transform.position.y + 40f, 40f), z);
            var hits = Physics.RaycastAll(origin, Vector3.down, 120f, ~0, QueryTriggerInteraction.Ignore);
            if (hits == null || hits.Length == 0) return;

            float bestY = float.NegativeInfinity;
            foreach (var hit in hits)
            {
                if (!IsWalkHit(hit)) continue;
                if (hit.point.y > bestY) bestY = hit.point.y;
            }
            if (float.IsNegativeInfinity(bestY)) return;

            float skin = controller != null ? Mathf.Max(0.05f, controller.skinWidth) : 0.08f;
            var target = new Vector3(x, bestY + skin, z);

            if (controller != null) controller.enabled = false;
            transform.position = target;
            if (controller != null) controller.enabled = true;
            verticalVel = -2f;
            ungroundedTime = 0f;
        }

        static bool IsWalkHit(RaycastHit hit)
        {
            if (hit.collider == null) return false;
            if (hit.collider is CharacterController) return false;
            var n = hit.collider.name ?? "";
            if (n.Contains("AmbientBackdrop")) return false;
            if (n.Contains("River")) return false;
            // односторонние UI / триггеры уже отфильтрованы QueryTriggerInteraction.Ignore
            return true;
        }

        void RescueIfFallen()
        {
            if (Time.unscaledTime < nextRescueCheck) return;
            nextRescueCheck = Time.unscaledTime + 0.2f;

            bool below = transform.position.y < rescueBelowY;
            bool longAir = ungroundedTime >= 0.45f;
            bool underMesh = HasCeilingAbove();

            if (!below && !longAir && !underMesh) return;
            SnapToGround();
        }

        /// <summary>Стоим на WalkFloor, а над головой — изнанка Relief/Ground.</summary>
        bool HasCeilingAbove()
        {
            var feet = transform.position + Vector3.up * 0.15f;
            if (!Physics.Raycast(feet, Vector3.up, out var upHit, 6f, ~0, QueryTriggerInteraction.Ignore))
                return false;
            if (!IsWalkHit(upHit)) return false;
            // потолок близко и это похоже на пол биома
            var n = upHit.collider.name ?? "";
            bool floorish = n.Contains("Relief") || n.Contains("Ground") || n.Contains("WalkFloor")
                            || n.Contains("Dome") || n.Contains("Platform");
            return floorish && upHit.distance < 5.5f;
        }

        void OnDisable() => SetCursorLock(false);

        void Update()
        {
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame)
                SetCursorLock(false);
            if (mouse != null && !cursorLocked && mouse.rightButton.wasPressedThisFrame)
                SetCursorLock(true);

            if (cursorLocked && mouse != null && look != null)
            {
                var d = mouse.delta.ReadValue();
                yaw += d.x * mouseSensitivity;
                pitch -= d.y * mouseSensitivity;
                pitch = Mathf.Clamp(pitch, pitchMin, pitchMax);
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                look.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }

            Vector2 move = Vector2.zero;
            if (keys != null)
            {
                if (keys.wKey.isPressed || keys.upArrowKey.isPressed) move.y += 1f;
                if (keys.sKey.isPressed || keys.downArrowKey.isPressed) move.y -= 1f;
                if (keys.aKey.isPressed || keys.leftArrowKey.isPressed) move.x -= 1f;
                if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) move.x += 1f;
            }
            float speed = walkSpeed;
            if (keys != null && keys.leftShiftKey.isPressed) speed *= sprintMul;

            var flat = transform.right * move.x + transform.forward * move.y;
            if (flat.sqrMagnitude > 1f) flat.Normalize();

            if (controller.isGrounded)
            {
                ungroundedTime = 0f;
                if (verticalVel < 0f) verticalVel = -2f;
            }
            else
            {
                ungroundedTime += Time.deltaTime;
            }

            verticalVel += gravity * Time.deltaTime;
            // не разгоняться в бездну — иначе туннель сквозь тонкий MeshCollider
            verticalVel = Mathf.Max(verticalVel, -16f);
            var vel = flat * speed + Vector3.up * verticalVel;
            controller.Move(vel * Time.deltaTime);

            RescueIfFallen();
        }

        void SetCursorLock(bool locked)
        {
            cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
