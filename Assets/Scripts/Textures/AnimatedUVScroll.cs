using UnityEngine;

namespace Showroom.Textures
{
    /// <summary>
    /// Animated UV offset & deliberate tiling controller (Lecture 03 - Texture Mapping).
    /// Drives the scrolling digital telemetry wall display in the showroom.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public class AnimatedUVScroll : MonoBehaviour
    {
        public Vector2 scrollSpeed = new Vector2(0.14f, 0.0f);
        public Vector2 tiling = new Vector2(2.0f, 1.0f);

        private Material _mat;
        private Vector2 _offset;
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int EmissionMapId = Shader.PropertyToID("_EmissionMap");

        private void Start()
        {
            Renderer rend = GetComponent<Renderer>();
            if (rend != null)
            {
                _mat = rend.material;
                if (_mat.HasProperty(BaseMapId)) _mat.SetTextureScale(BaseMapId, tiling);
                if (_mat.HasProperty(EmissionMapId)) _mat.SetTextureScale(EmissionMapId, tiling);
            }
        }

        private void Update()
        {
            if (_mat == null) return;
            _offset += scrollSpeed * Time.deltaTime;
            _offset.x = Mathf.Repeat(_offset.x, 1f);
            _offset.y = Mathf.Repeat(_offset.y, 1f);

            if (_mat.HasProperty(BaseMapId)) _mat.SetTextureOffset(BaseMapId, _offset);
            if (_mat.HasProperty(EmissionMapId)) _mat.SetTextureOffset(EmissionMapId, _offset);
        }
    }
}
