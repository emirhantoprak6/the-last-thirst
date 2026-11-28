using UnityEngine;
using UnityEngine.Events;
using Velum.Core;

namespace Velum.Interaction
{
    public class GridPuzzle : MonoBehaviour, IResettable, IWorldStateListener
    {
        [Header("Düzen")]
        [Tooltip("Satır 0 = en ileri. '.' zemin, '#' duvar, '~' buz, 'o' plaka, 'O' buzlu plaka, 'B' blok, 'D' buzda blok, '*' plakada blok.")]
        [SerializeField] private string[] _layout = { "o..", ".B.", "..." };
        [Tooltip("Hücre boyu (m). Blok bundan ~0.2 m küçük olmalı.")]
        [SerializeField] private float _cellSize = 2f;
        [Tooltip("Bloklar, düzendeki okunma sırasıyla (üst satırdan alta, soldan sağa).")]
        [SerializeField] private PushableBlock[] _blocks = new PushableBlock[0];
        [Tooltip("Plaka görselleri, düzendeki okunma sırasıyla. Üstünde blok varken hafifçe çöker.")]
        [SerializeField] private Transform[] _plates = new Transform[0];

        [Header("Sonuç")]
        [Tooltip("Çözülünce konan kalıcı bayrak (K-20 S4).")]
        [SerializeField] private WorldFlag _solvedFlag;
        [Tooltip("Çözülünce çağrılır (savak kolu kilidi açılır, kapı iner…).")]
        [SerializeField] private UnityEvent _onSolved = new UnityEvent();

        [Header("Geri bildirim")]
        [Tooltip("Plakanın blok altında çökme miktarı (m).")]
        [SerializeField] private float _plateSink = 0.04f;

        private const float PlayerProbeHeight = 1.7f;
        private static readonly Collider[] _probe = new Collider[2];

        private GridPuzzleModel _model;
        private GridCell[] _checkpointCells;
        private GridCell[] _moveFrom;
        private GridCell[] _moveDir;
        private GridCell[] _plateCells;
        private Vector3[] _plateRest;
        private int _playerMask;

        public bool IsSolved { get; private set; }
        public UnityEvent OnSolved => _onSolved;
        public string[] Layout => _layout;
        public float CellSize => _cellSize;

        private void Awake()
        {
            try
            {
                _model = GridPuzzleModel.Parse(_layout);
            }
            catch (System.ArgumentException e)
            {
                Debug.LogError($"[GridPuzzle] Düzen geçersiz: {e.Message}", this);
                enabled = false;
                return;
            }
            if (_model.BlockCount != _blocks.Length)
            {
                Debug.LogError($"[GridPuzzle] Düzende {_model.BlockCount} blok var, {_blocks.Length} PushableBlock bağlı.", this);
                enabled = false;
                return;
            }
            _playerMask = LayerMask.GetMask("Player");
            _checkpointCells = new GridCell[_model.BlockCount];
            _moveFrom = new GridCell[_model.BlockCount];
            _moveDir = new GridCell[_model.BlockCount];
            CachePlates();
        }

        private void CachePlates()
        {
            int count = _model.PlateCount;
            _plateCells = new GridCell[count];
            int k = 0;
            for (int y = _model.Height - 1; y >= 0 && k < count; y--)
                for (int x = 0; x < _model.Width && k < count; x++)
                    if (GridPuzzleModel.IsPlateTile(_model.TileAt(new GridCell(x, y)))) _plateCells[k++] = new GridCell(x, y);
            _plateRest = new Vector3[_plates.Length];
            for (int i = 0; i < _plates.Length; i++) if (_plates[i] != null) _plateRest[i] = _plates[i].localPosition;
        }

        private void OnEnable() => ResettableRegistry.Register(this);
        private void OnDisable() => ResettableRegistry.Unregister(this);

        private void Start()
        {
            if (_model == null) return;
            SnapAllBlocks();
            _model.CopyBlocksTo(_checkpointCells);
            if (WorldState.IsSet(_solvedFlag)) ApplyInstant();
        }

        public Vector3 CellToWorld(GridCell c) => transform.TransformPoint(new Vector3(c.X * _cellSize, 0f, c.Y * _cellSize));

        public GridCell WorldToCell(Vector3 world)
        {
            Vector3 local = transform.InverseTransformPoint(world);
            return new GridCell(Mathf.RoundToInt(local.x / _cellSize), Mathf.RoundToInt(local.z / _cellSize));
        }

        private int IndexOf(PushableBlock block)
        {
            for (int i = 0; i < _blocks.Length; i++) if (_blocks[i] == block) return i;
            return -1;
        }

        private GridCell DirectionToCell(Vector3 worldDir)
        {
            float x = Vector3.Dot(worldDir, transform.right);
            float z = Vector3.Dot(worldDir, transform.forward);
            if (Mathf.Abs(x) >= Mathf.Abs(z)) return x >= 0f ? GridCell.Right : GridCell.Left;
            return z >= 0f ? GridCell.Up : GridCell.Down;
        }

        public bool TryBeginPush(PushableBlock block, Vector3 worldDir, out Vector3 goal, out bool slides)
        {
            goal = block.transform.position;
            slides = false;
            if (IsSolved || _model == null) return false;
            int index = IndexOf(block);
            if (index < 0) return false;

            GridCell dir = DirectionToCell(worldDir);
            GridCell from = _model.BlockAt(index);
            if (!_model.TryGetPushTarget(index, dir, out GridCell target, PlayerOccupies)) return false;

            _model.SetBlock(index, target);
            _moveFrom[index] = from;
            _moveDir[index] = dir;
            goal = CellToWorld(target);

            slides = target != from + dir;
            return true;
        }

        private bool PlayerOccupies(GridCell c) => PlayerLocator.Exists && WorldToCell(PlayerLocator.Position) == c;

        public Vector3 HaltBlock(PushableBlock block, Vector3 currentWorld)
        {
            int index = IndexOf(block);
            if (index < 0) return currentWorld;

            GridCell from = _moveFrom[index], dir = _moveDir[index];
            Vector3 dirWorld = transform.right * dir.X + transform.forward * dir.Y;
            float travelled = Vector3.Dot(currentWorld - CellToWorld(from), dirWorld) / _cellSize;
            int steps = Mathf.Max(0, Mathf.FloorToInt(travelled + 0.001f));
            GridCell here = from;
            for (int k = 0; k < steps; k++) here = here + dir;
            _model.SetBlock(index, here);
            return CellToWorld(here);
        }

        public void NotifyArrived(PushableBlock block)
        {
            UpdatePlates();
            if (IsSolved || !_model.IsSolved) return;
            Solve(true);
        }

        private void Solve(bool invoke)
        {
            IsSolved = true;
            for (int i = 0; i < _blocks.Length; i++) if (_blocks[i] != null) _blocks[i].LockAsSolved();
            WorldState.Set(_solvedFlag);
            if (invoke) _onSolved.Invoke();
        }

        private void UpdatePlates()
        {
            for (int i = 0; i < _plates.Length && i < _plateCells.Length; i++)
            {
                if (_plates[i] == null) continue;
                bool pressed = _model.IsPlateCovered(_plateCells[i]);
                _plates[i].localPosition = _plateRest[i] + (pressed ? Vector3.down * _plateSink : Vector3.zero);
            }
        }

        private void SnapAllBlocks()
        {
            for (int i = 0; i < _blocks.Length; i++)
                if (_blocks[i] != null) _blocks[i].SnapTo(CellToWorld(_model.BlockAt(i)));
            UpdatePlates();
        }

        private bool AnyBlockMoving()
        {
            for (int i = 0; i < _blocks.Length; i++) if (_blocks[i] != null && _blocks[i].IsMoving) return true;
            return false;
        }

        private bool PlayerBlocksReset()
        {
            if (_playerMask == 0) return false;
            Vector3 half = new Vector3(_cellSize * 0.45f, PlayerProbeHeight * 0.5f, _cellSize * 0.45f);
            for (int i = 0; i < _blocks.Length; i++)
            {
                if (_blocks[i] == null) continue;
                Vector3 onTop = _blocks[i].transform.position + Vector3.up * PlayerProbeHeight;
                if (Physics.OverlapBoxNonAlloc(onTop, half, _probe, transform.rotation, _playerMask, QueryTriggerInteraction.Ignore) > 0) return true;
                Vector3 start = CellToWorld(_model.StartOf(i)) + Vector3.up * (PlayerProbeHeight * 0.5f);
                if (Physics.OverlapBoxNonAlloc(start, half, _probe, transform.rotation, _playerMask, QueryTriggerInteraction.Ignore) > 0) return true;
            }
            return false;
        }

        public void ResetPuzzle()
        {
            if (_model == null || IsSolved || AnyBlockMoving() || PlayerBlocksReset()) return;
            _model.Reset();
            SnapAllBlocks();
        }

        public void CaptureCheckpoint()
        {
            if (_model == null || IsSolved || AnyBlockMoving()) return;
            _model.CopyBlocksTo(_checkpointCells);
        }

        public void ResetToCheckpoint()
        {
            if (_model == null || IsSolved) return;
            _model.SetBlocks(_checkpointCells);
            SnapAllBlocks();
        }

        public void ApplyInstant()
        {
            if (_model == null || IsSolved) return;
            int p = 0;
            for (int i = 0; i < _blocks.Length; i++)
            {
                GridCell cell = p < _plateCells.Length ? _plateCells[p++] : _model.StartOf(i);
                _model.SetBlock(i, cell);
            }
            SnapAllBlocks();
            Solve(false);
        }

#if UNITY_EDITOR
        public void EditorConfigure(string[] layout, float cellSize, PushableBlock[] blocks, Transform[] plates, WorldFlag flag)
        {
            _layout = layout;
            _cellSize = cellSize;
            _blocks = blocks;
            _plates = plates;
            _solvedFlag = flag;
        }

        public WorldFlag EditorFlag => _solvedFlag;

        private void OnDrawGizmos()
        {
            if (_layout == null || _layout.Length == 0) return;
            int h = _layout.Length, w = _layout[0].Length;
            Gizmos.matrix = transform.localToWorldMatrix;
            for (int row = 0; row < h; row++)
            {
                for (int x = 0; x < w && x < _layout[row].Length; x++)
                {
                    char ch = _layout[row][x];
                    Gizmos.color = ch == '#' ? new Color(0.3f, 0.3f, 0.3f, 0.6f)
                        : ch == 'o' || ch == 'O' || ch == '*' ? new Color(0.9f, 0.7f, 0.2f, 0.6f)
                        : ch == '~' || ch == 'D' || ch == 'O' ? new Color(0.6f, 0.85f, 1f, 0.4f)
                        : new Color(1f, 1f, 1f, 0.15f);
                    Gizmos.DrawWireCube(new Vector3(x * _cellSize, 0.02f, (h - 1 - row) * _cellSize), new Vector3(_cellSize * 0.96f, 0.04f, _cellSize * 0.96f));
                }
            }
            Gizmos.matrix = Matrix4x4.identity;
        }
#endif
    }
}
