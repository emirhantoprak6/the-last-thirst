using System;
using System.Collections.Generic;
using UnityEngine;

namespace Velum.World.Sentinels
{
    public class SentinelRoute : MonoBehaviour
    {
        public enum Mode
        {
            [InspectorName("Döngü (son → ilk)")] Loop,
            [InspectorName("Gidiş-dönüş")] PingPong
        }

        [Serializable]
        public class RoutePoint
        {
            [Tooltip("Rota kökünden metre cinsinden konum (kökün yönüne göre). Gözcü bu noktaya NavMesh üzerinde en yakın yerden gider.")]
            public Vector3 localOffsetMeters;
            [Tooltip("Noktada durup etrafı taradığı süre (sn). Siyah ve kırmızı için gözcü ayarındaki çarpan uygulanır.")]
            [Min(0f)] public float dwellSeconds = 5.5f;
            [Tooltip("Tarama yayının toplam açısı (°): gözün sağa-sola süpürdüğü açı.")]
            [Range(0f, 360f)] public float scanArcDegrees = 90f;
            [Tooltip("Taramanın merkez yönü (°), rota kökünün ileri yönüne göre.")]
            public float lookYawDegrees;
            [Tooltip("İşaretliyse bu noktada durmaz, geçer.")]
            public bool skipScan;
        }

        [Tooltip("Döngü: son noktadan ilke döner. Gidiş-dönüş: uçlarda geri döner.")]
        [SerializeField] private Mode _mode = Mode.Loop;
        [Tooltip("Rota noktaları. Konum metre, bekleme saniye.")]
        [SerializeField] private List<RoutePoint> _points = new List<RoutePoint>();

        [Tooltip("Yalnız Scene çizimi için: görüş konisi, renk ve tur süresi bu ayara göre gösterilir (kırmızı ya da siyah gözcü ayarı).")]
        [SerializeField] private SentinelSettings _previewSettings;

        private bool _anchored;
        private Vector3 _anchorPos;
        private Quaternion _anchorRot;

        private void Awake() => Anchor();

        private void Anchor()
        {
            if (_anchored || !Application.isPlaying) return;
            _anchored = true;
            _anchorPos = transform.position;
            _anchorRot = transform.rotation;
        }

        private Vector3 RootPos { get { Anchor(); return _anchored ? _anchorPos : transform.position; } }
        private Quaternion RootRot { get { Anchor(); return _anchored ? _anchorRot : transform.rotation; } }

        public SentinelSettings PreviewSettings => _previewSettings;
        public Mode RouteMode => _mode;
        public int Count => _points.Count;
        public RoutePoint Point(int index) => _points[index];
        public List<RoutePoint> Points => _points;

        public void SetPreview(SentinelSettings settings) => _previewSettings = settings;

        public void Configure(Mode mode, IEnumerable<RoutePoint> points)
        {
            _mode = mode;
            _points.Clear();
            _points.AddRange(points);
        }

        public Vector3 WorldPoint(int index) => RootPos + RootRot * _points[index].localOffsetMeters;

        public float WorldLookYaw(int index) => RootRot.eulerAngles.y + _points[index].lookYawDegrees;

        public float SegmentLength(int a, int b)
        {
            Vector3 delta = WorldPoint(b) - WorldPoint(a);
            delta.y = 0f;
            return delta.magnitude;
        }

        public float TurnAngle(int index)
        {
            if (_points.Count < 3 && _mode == Mode.PingPong) return 0f;
            if (_points.Count < 2) return 0f;
            int prev = Wrap(index - 1);
            int next = Wrap(index + 1);
            if (_mode == Mode.PingPong && (index == 0 || index == _points.Count - 1)) return 0f;
            Vector3 a = WorldPoint(index) - WorldPoint(prev);
            Vector3 b = WorldPoint(next) - WorldPoint(index);
            a.y = 0f;
            b.y = 0f;
            if (a.sqrMagnitude < 0.0001f || b.sqrMagnitude < 0.0001f) return 0f;
            return Vector3.SignedAngle(a, b, Vector3.up);
        }

        public int Next(int index, ref int direction)
        {
            int count = _points.Count;
            if (count <= 1) return 0;
            if (_mode == Mode.Loop) return Wrap(index + 1);
            if (direction >= 0)
            {
                if (index >= count - 1) { direction = -1; return count - 2; }
                return index + 1;
            }
            if (index <= 0) { direction = 1; return 1; }
            return index - 1;
        }

        public int NearestIndex(Vector3 position)
        {
            int best = 0;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < _points.Count; i++)
            {
                Vector3 d = WorldPoint(i) - position;
                d.y = 0f;
                float sqr = d.sqrMagnitude;
                if (sqr >= bestSqr) continue;
                bestSqr = sqr;
                best = i;
            }
            return best;
        }

        public float EstimatedLapSeconds(float averageSpeed, float dwellScale)
        {
            float total = 0f;
            int count = _points.Count;
            for (int i = 0; i < count; i++)
            {
                int next = Wrap(i + 1);
                if (_mode == Mode.PingPong && i == count - 1) break;
                total += SegmentLength(i, next) / Mathf.Max(0.01f, averageSpeed);
                if (!_points[next].skipScan) total += _points[next].dwellSeconds * dwellScale;
            }
            return total;
        }

        private int Wrap(int index)
        {
            int count = _points.Count;
            return count == 0 ? 0 : ((index % count) + count) % count;
        }
    }
}
