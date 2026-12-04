using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace VEIL.UI
{
    /// <summary>
    /// Android/touch overlay: floating joystick plus Jump / Attack / Dash /
    /// Ability / Interact buttons. Feeds VEIL.Input touch injection; auto-activates
    /// on touch-capable devices. Adds a joystick dead zone, press feedback
    /// (scale + tint) and persisted opacity/scale from VeilSettings.
    /// </summary>
    public class TouchControls : MonoBehaviour
    {
        [SerializeField] private RectTransform joystickRoot;
        [SerializeField] private RectTransform joystickKnob;
        [SerializeField] private float joystickRadius = 90f;
        [SerializeField] private float deadZone = 0.12f;

        private Vector2 _raw;
        private Vector2 _move;
        private readonly HashSet<string> _held = new HashSet<string>();
        private CanvasGroup _canvasGroup;

        private void Start()
        {
            bool touch = UnityEngine.Input.touchSupported || Application.isMobilePlatform;
            gameObject.SetActive(touch);
            if (!touch) return;
            VEIL.Input.VeilInput.EnableTouchInjection();

            _canvasGroup = GetComponent<CanvasGroup>() ?? gameObject.AddComponent<CanvasGroup>();
            ApplyTouchSettings();
            WireRuntime();
            WirePressFeedback();
            Core.VeilSettings.SettingsChanged += ApplyTouchSettings;
        }

        private void OnDestroy()
        {
            Core.VeilSettings.SettingsChanged -= ApplyTouchSettings;
        }

        /// <summary>
        /// Scene EventTriggers carry empty callback lists; wire joystick and
        /// Touch_* controls by name here so the overlay actually drives input.
        /// </summary>
        private void WireRuntime()
        {
            foreach (Transform child in transform)
            {
                string n = child.name;
                if (n == "Joystick")
                {
                    var trigger = child.gameObject.GetComponent<EventTrigger>()
                        ?? child.gameObject.AddComponent<EventTrigger>();
                    AddEntry(trigger, EventTriggerType.PointerDown, OnJoystickDrag);
                    AddEntry(trigger, EventTriggerType.Drag, OnJoystickDrag);
                    AddEntry(trigger, EventTriggerType.PointerUp, OnJoystickRelease);
                    AddEntry(trigger, EventTriggerType.EndDrag, OnJoystickRelease);
                }
                else if (n.StartsWith("Touch_"))
                {
                    string action = n.Substring("Touch_".Length).ToLowerInvariant();
                    var trigger = child.gameObject.GetComponent<EventTrigger>()
                        ?? child.gameObject.AddComponent<EventTrigger>();
                    var graphic = child.GetComponent<Image>();
                    AddEntry(trigger, EventTriggerType.PointerDown, _ =>
                    {
                        OnButtonPress(action);
                        child.localScale = Vector3.one * 0.88f;
                        if (graphic != null) graphic.color = new Color(0.62f, 0.94f, 1f, graphic.color.a);
                    });
                    AddEntry(trigger, EventTriggerType.PointerUp, _ =>
                    {
                        OnButtonRelease(action);
                        child.localScale = Vector3.one;
                        if (graphic != null) graphic.color = Color.white;
                    });
                    AddEntry(trigger, EventTriggerType.PointerExit, _ => OnButtonRelease(action));
                }
            }
        }

        private static void AddEntry(EventTrigger trigger, EventTriggerType id,
            UnityEngine.Events.UnityAction<BaseEventData> handler)
        {
            foreach (var existing in trigger.triggers)
            {
                if (existing.eventID == id)
                {
                    existing.callback.AddListener(handler);
                    return;
                }
            }
            var entry = new EventTrigger.Entry
            {
                eventID = id,
                callback = new EventTrigger.TriggerEvent(),
            };
            entry.callback.AddListener(handler);
            trigger.triggers.Add(entry);
        }

        /// <summary>Applies persisted opacity/scale to the whole overlay.</summary>
        private void ApplyTouchSettings()
        {
            if (_canvasGroup != null) _canvasGroup.alpha = Core.VeilSettings.TouchOpacity;
            transform.localScale = Vector3.one * Core.VeilSettings.TouchScale;
        }

        /// <summary>Runtime press feedback for every UI Button under this overlay (no scene edits).</summary>
        private void WirePressFeedback()
        {
            foreach (var button in GetComponentsInChildren<Button>(true))
            {
                if (button.GetComponent<EventTrigger>() != null) continue;
                var target = button.transform;
                var graphic = button.targetGraphic as Image;
                var trigger = button.gameObject.AddComponent<EventTrigger>();

                var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
                down.callback.AddListener(_ =>
                {
                    target.localScale = Vector3.one * 0.9f;
                    if (graphic != null) graphic.color = new Color(0.62f, 0.94f, 1f, graphic.color.a);
                });
                trigger.triggers.Add(down);

                var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
                up.callback.AddListener(_ =>
                {
                    target.localScale = Vector3.one;
                    if (graphic != null) graphic.color = Color.white;
                });
                trigger.triggers.Add(up);
            }
        }

        public void OnJoystickDrag(BaseEventData data)
        {
            var pointer = (PointerEventData)data;
            Vector2 delta = pointer.position - (Vector2)joystickRoot.position;
            _raw = Vector2.ClampMagnitude(delta / joystickRadius, 1f);
            _move = _raw.magnitude < deadZone ? Vector2.zero : _raw;
            if (joystickKnob != null)
                joystickKnob.anchoredPosition = _raw * joystickRadius;
        }

        public void OnJoystickRelease(BaseEventData data)
        {
            _raw = Vector2.zero;
            _move = Vector2.zero;
            if (joystickKnob != null) joystickKnob.anchoredPosition = Vector2.zero;
        }

        public void OnButtonPress(string action)
        {
            _held.Add(action);
            VEIL.Input.VeilInput.PushTouchPress(action);
        }

        public void OnButtonRelease(string action) => _held.Remove(action);

        private void Update()
        {
            bool jump = _held.Contains("jump");
            VEIL.Input.VeilInput.PushTouchFrame(_move, jump);
        }
    }
}
