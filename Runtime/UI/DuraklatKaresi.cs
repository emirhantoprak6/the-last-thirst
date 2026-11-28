using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Velum.UI
{
    public sealed class DuraklatKaresi : MonoBehaviour
    {
        private RenderTexture _rt;
        private Coroutine _is;
        private readonly WaitForEndOfFrame _kareSonu = new WaitForEndOfFrame();

        public Texture Doku => _rt;

        public void Yakala(RawImage hedef, Action bitti)
        {
            if (_is != null) StopCoroutine(_is);
            _is = StartCoroutine(YakalaIs(hedef, bitti));
        }

        private IEnumerator YakalaIs(RawImage hedef, Action bitti)
        {
            yield return _kareSonu;
            int w = Mathf.Max(Screen.width, 2), h = Mathf.Max(Screen.height, 2);
            if (_rt == null || _rt.width != w || _rt.height != h)
            {
                if (_rt != null) _rt.Release();
                _rt = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32) { name = "DuraklatKaresi", wrapMode = TextureWrapMode.Clamp };
                _rt.Create();
            }
            ScreenCapture.CaptureScreenshotIntoRenderTexture(_rt);
            if (hedef != null)
            {
                hedef.texture = _rt;

                Rect r = hedef.rectTransform.rect;
                float panel = r.height > 1f ? r.width / r.height : 1f;
                float ekran = (float)w / h;
                float gx = panel < ekran ? panel / ekran : 1f;
                float gy = panel < ekran ? 1f : ekran / panel;
                float x = (1f - gx) * 0.5f, y = (1f - gy) * 0.5f;

                hedef.uvRect = SystemInfo.graphicsUVStartsAtTop ? new Rect(x, 1f - y, gx, -gy) : new Rect(x, y, gx, gy);
            }
            _is = null;
            bitti?.Invoke();
        }

        private void OnDestroy()
        {
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
        }
    }
}
