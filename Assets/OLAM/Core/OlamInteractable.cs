using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace Olam.Core
{
    /// <summary>
    /// Локальный интерактабл (без XRI): ЛКМ в Editor.
    /// Когда XR Interaction Toolkit станет совместим с Unity 6000.6 — обернём его сюда.
    /// </summary>
    public class OlamInteractable : MonoBehaviour
    {
        [SerializeField] UnityEvent onSelected;
        [SerializeField] bool grabbable;
        [SerializeField] bool throwOnDetach;

        public event Action Selected;
        public event Action Deselected;

        public bool Grabbable => grabbable;
        public bool ThrowOnDetach => throwOnDetach;

        Camera cam;
        bool holding;
        float holdDistance;
        Rigidbody rb;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            cam = Camera.main;
        }

        void Update()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            if (mouse.leftButton.wasPressedThisFrame)
            {
                // при захвате курсора (WASD-обзор) клик — из центра экрана, иначе с позиции мыши
                var ray = Cursor.lockState == CursorLockMode.Locked
                    ? cam.ViewportPointToRay(new Vector2(0.5f, 0.5f))
                    : cam.ScreenPointToRay(mouse.position.ReadValue());
                // 80 м: хаб смотрит на арки с ~8 м; RaycastAll — не дать декору перехватить клик.
                var hits = Physics.RaycastAll(ray, 80f);
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                foreach (var hit in hits)
                {
                    if (!hit.collider.transform.IsChildOf(transform)) continue;
                    NotifySelected();
                    if (grabbable && rb != null)
                    {
                        holding = true;
                        holdDistance = hit.distance;
                        rb.isKinematic = true;
                    }
                    break;
                }
            }

            if (holding && mouse.leftButton.isPressed)
            {
                var ray = cam.ScreenPointToRay(mouse.position.ReadValue());
                transform.position = ray.GetPoint(holdDistance);
            }

            if (holding && mouse.leftButton.wasReleasedThisFrame)
            {
                holding = false;
                if (rb != null)
                {
                    rb.isKinematic = false;
                    if (throwOnDetach)
                        rb.linearVelocity = cam.transform.forward * 3f;
                }
                Deselected?.Invoke();
            }
        }

        public void NotifySelected()
        {
            onSelected?.Invoke();
            Selected?.Invoke();
        }

        public void OnSelect() => NotifySelected();
    }
}
