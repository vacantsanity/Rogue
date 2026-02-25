using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RogueDice.UI
{
    /// <summary>
    /// Touch-based virtual joystick for mobile dungeon exploration.
    /// Attach to a UI Image that serves as the joystick background.
    /// </summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private RectTransform background;
        [SerializeField] private RectTransform handle;
        [SerializeField] private float handleRange = 1f;
        [SerializeField] private float deadZone = 0.1f;

        private Canvas canvas;
        private Camera cam;

        /// <summary>Current joystick direction (-1..1 on each axis).</summary>
        public Vector2 Direction { get; private set; }

        /// <summary>Static accessor for PlayerController to read.</summary>
        public static VirtualJoystick Instance { get; private set; }

        void Awake()
        {
            Instance = this;
            canvas = GetComponentInParent<Canvas>();
            if (canvas.renderMode == RenderMode.ScreenSpaceCamera)
                cam = canvas.worldCamera;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                background, eventData.position, cam, out Vector2 localPoint);

            Vector2 bgSize = background.sizeDelta;
            Vector2 normalized = new Vector2(
                localPoint.x / (bgSize.x * 0.5f),
                localPoint.y / (bgSize.y * 0.5f)
            );

            normalized = Vector2.ClampMagnitude(normalized, 1f);

            if (normalized.magnitude < deadZone)
                normalized = Vector2.zero;

            Direction = normalized;

            // Move handle visual
            if (handle != null)
                handle.anchoredPosition = normalized * bgSize * 0.5f * handleRange;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            Direction = Vector2.zero;
            if (handle != null)
                handle.anchoredPosition = Vector2.zero;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
