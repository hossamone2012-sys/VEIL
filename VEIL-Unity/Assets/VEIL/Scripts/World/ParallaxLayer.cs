using UnityEngine;

namespace VEIL.World
{
    /// <summary>Depth layer that shifts relative to camera movement for cinematic parallax.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class ParallaxLayer : MonoBehaviour
    {
        [Range(0f, 1f)] public float parallaxFactor = 0.3f;
        [Range(0f, 1f)] public float verticalFactor = 0.15f;
        public bool wrap = true;

        private Transform _cam;
        private Vector3 _camStart;
        private Vector3 _start;
        private float _width;

        private void Start()
        {
            var cam = UnityEngine.Camera.main;
            if (cam != null) _cam = cam.transform;
            _camStart = _cam != null ? _cam.position : Vector3.zero;
            _start = transform.position;
            _width = GetComponent<SpriteRenderer>().bounds.size.x;
        }

        private void LateUpdate()
        {
            if (_cam == null)
            {
                var cam = UnityEngine.Camera.main;
                if (cam == null) return;
                _cam = cam.transform;
                _camStart = _cam.position;
            }

            Vector3 delta = _cam.position - _camStart;
            Vector3 target = _start + new Vector3(delta.x * parallaxFactor, delta.y * verticalFactor, 0f);
            if (wrap && _width > 0.01f && _cam != null)
            {
                float halfView = _cam.GetComponent<UnityEngine.Camera>().orthographicSize *
                                 _cam.GetComponent<UnityEngine.Camera>().aspect + _width * 0.5f;
                float offset = Mathf.Repeat(target.x - _cam.position.x + halfView, _width);
                if (offset < _width) target.x = _cam.position.x + offset - halfView;
            }
            transform.position = target;
        }
    }
}
