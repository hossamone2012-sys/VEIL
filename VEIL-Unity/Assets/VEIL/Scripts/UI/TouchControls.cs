using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace VEIL.UI
{
    /// <summary>
    /// Android/touch overlay: floating joystick plus Jump / Attack / Dash /
    /// Ability / Interact buttons. Feeds VEIL.Input touch injection; auto-activates
    /// on touch-capable devices.
    /// </summary>
    public class TouchControls : MonoBehaviour
    {
        [SerializeField] private RectTransform joystickRoot;
        [SerializeField] private RectTransform joystickKnob;
        [SerializeField] private float joystickRadius = 90f;

        private Vector2 _move;
        private readonly HashSet<string> _held = new HashSet<string>();

        private void Start()
        {
            bool touch = UnityEngine.Input.touchSupported || Application.isMobilePlatform;
            gameObject.SetActive(touch);
            if (!touch) return;
            VEIL.Input.VeilInput.EnableTouchInjection();
        }

        public void OnJoystickDrag(BaseEventData data)
        {
            var pointer = (PointerEventData)data;
            Vector2 delta = pointer.position - (Vector2)joystickRoot.position;
            _move = Vector2.ClampMagnitude(delta / joystickRadius, 1f);
            if (joystickKnob != null)
                joystickKnob.anchoredPosition = _move * joystickRadius;
        }

        public void OnJoystickRelease(BaseEventData data)
        {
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
