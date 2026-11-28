using UnityEngine;
using UnityEngine.UI;

namespace Velum.UI
{
    [RequireComponent(typeof(Text))]
    public sealed class HarfAraligi : BaseMeshEffect
    {
        [Tooltip("Harfler arası ek boşluk (UI birimi).")]
        [SerializeField] private float _aralik = 4f;

        private Text _text;

        public float Aralik
        {
            get => _aralik;
            set { _aralik = value; if (graphic != null) graphic.SetVerticesDirty(); }
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            if (_text == null) _text = GetComponent<Text>();

            int quads = vh.currentVertCount / 4;
            float hiza = 0f;
            switch (_text.alignment)
            {
                case TextAnchor.UpperCenter:
                case TextAnchor.MiddleCenter:
                case TextAnchor.LowerCenter: hiza = 0.5f; break;
                case TextAnchor.UpperRight:
                case TextAnchor.MiddleRight:
                case TextAnchor.LowerRight: hiza = 1f; break;
            }
            float kaydir = -hiza * (quads - 1) * _aralik;

            UIVertex v = default;
            for (int q = 0; q < quads; q++)
            {
                float dx = q * _aralik + kaydir;
                for (int k = 0; k < 4; k++)
                {
                    int i = q * 4 + k;
                    vh.PopulateUIVertex(ref v, i);
                    v.position.x += dx;
                    vh.SetUIVertex(v, i);
                }
            }
        }
    }
}
