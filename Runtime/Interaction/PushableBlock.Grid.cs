using UnityEngine;
using Velum.Core;

namespace Velum.Interaction
{
    public enum PushMode { SingleTarget, Grid, Ice }

    public partial class PushableBlock
    {
        [Header("İtme v2 (K-20 S5)")]
        [Tooltip("SingleTarget: tek yüz, tek hedef (Durum 2). Grid: 4 yüz, hücre hücre. Ice: buz hücrelerinde engele kadar kayar.")]
        [SerializeField] private PushMode _mode = PushMode.SingleTarget;
        [Tooltip("Grid/Ice modunda bağlı olduğu bulmaca (hücre modeli, plakalar, sıfırlama).")]
        [SerializeField] private GridPuzzle _puzzle;

        private const float GridZoneDepth = 1.8f;
        private const float GridLateralSlack = 0.35f;
        private const float GridArriveEpsilon = 0.0004f;
        private const float GridSettleSpeedFactor = 0.6f;

        private static readonly Collider[] _playerHits = new Collider[2];

        private Vector3 _halfSize;
        private bool _moving;
        private bool _sliding;
        private bool _awaitRelease;
        private Vector3 _gridGoal;
        private int _playerMask;

        public PushMode Mode => _mode;
        public GridPuzzle Puzzle => _puzzle;

        public bool IsMoving => _moving;

        public bool AcceptsPusher => !_sliding;

        private Vector3 GridSurfacePoint
        {
            get
            {
                Vector3 c = _rb.position;
                c.y -= _halfSize.y;
                return c - PushDirection * HalfDepth(PushDirection);
            }
        }

        private void AwakeGrid()
        {
            if (_puzzle == null)
            {
                Debug.LogError("[PushableBlock] Grid/Ice modunda GridPuzzle atanmalı.", this);
                enabled = false;
                return;
            }
            var box = GetComponent<BoxCollider>();
            _halfSize = box != null ? Vector3.Scale(box.size, transform.lossyScale) * 0.5f : transform.lossyScale * 0.5f;
            _playerMask = LayerMask.GetMask("Player");
            PushDirection = _puzzle.transform.forward;
        }

        private float HalfDepth(Vector3 dir) => Mathf.Abs(Vector3.Dot(dir, transform.right)) > 0.5f ? _halfSize.x : _halfSize.z;

        public void OnPushBegin(Vector3 playerPosition)
        {
            if (_mode == PushMode.SingleTarget) return;
            if (TryGridDirection(playerPosition, out Vector3 dir)) PushDirection = dir;
            _awaitRelease = false;
        }

        private bool TryGridDirection(Vector3 playerPosition, out Vector3 dir)
        {
            Transform frame = _puzzle.transform;
            Vector3 offset = Vector3.ProjectOnPlane(playerPosition - _rb.position, Vector3.up);
            float x = Vector3.Dot(offset, frame.right);
            float z = Vector3.Dot(offset, frame.forward);
            bool alongX = Mathf.Abs(x) >= Mathf.Abs(z);
            float along = alongX ? x : z;
            float lateral = alongX ? z : x;
            dir = alongX ? -Mathf.Sign(x) * frame.right : -Mathf.Sign(z) * frame.forward;

            float half = HalfDepth(dir);
            float halfSide = alongX ? HalfDepth(frame.forward) : HalfDepth(frame.right);
            float dist = Mathf.Abs(along);
            return dist >= half - FaceTolerance && dist <= half + GridZoneDepth && Mathf.Abs(lateral) <= halfSide + GridLateralSlack;
        }

        private bool GridApproachDirection(Vector3 playerPosition, out Vector3 dir, out Vector3 surface)
        {
            dir = default;
            surface = default;
            if (_moving || _puzzle == null || !RegenerationSettings.Active.pushV2Enabled) return false;

            Transform frame = _puzzle.transform;
            Vector3 offset = Vector3.ProjectOnPlane(playerPosition - _rb.position, Vector3.up);
            float x = Vector3.Dot(offset, frame.right);
            float z = Vector3.Dot(offset, frame.forward);
            bool alongX = Mathf.Abs(x) >= Mathf.Abs(z);
            dir = alongX ? -Mathf.Sign(x) * frame.right : -Mathf.Sign(z) * frame.forward;

            surface = _rb.position;
            surface.y -= _halfSize.y;
            surface -= dir * HalfDepth(dir);
            return true;
        }

        private bool CanPushFromGrid(Vector3 playerPosition, Vector3 playerForward)
        {
            if (!enabled || IsSolved || _moving || _puzzle == null) return false;
            if (!RegenerationSettings.Active.pushV2Enabled) return false;
            if (!TryGridDirection(playerPosition, out Vector3 dir)) return false;
            return Vector3.Angle(Vector3.ProjectOnPlane(playerForward, Vector3.up), dir) <= _maxFacingAngle;
        }

        private void DriveGrid(float speed)
        {
            _driveSpeed = Mathf.Max(0f, speed);
            if (_driveSpeed <= 0f)
            {
                _awaitRelease = false;
                return;
            }
            if (_moving || _awaitRelease || IsSolved) return;

            _awaitRelease = true;
            if (!_puzzle.TryBeginPush(this, PushDirection, out Vector3 goal, out bool slides)) return;

            _gridGoal = goal;
            _gridGoal.y = _rb.position.y;
            _moving = true;
            _sliding = slides;
            _speed = 0f;
        }

        private void FixedUpdateGrid()
        {
            if (!_moving)
            {
                UpdateFeedback(false);
                return;
            }

            var tuning = RegenerationSettings.Active.push;

            float target = _sliding ? tuning.iceSlideSpeed
                : _driveSpeed > 0.05f ? Mathf.Min(_driveSpeed, tuning.gridMaxSpeed) : tuning.gridMaxSpeed * GridSettleSpeedFactor;
            float rate = Mathf.Max(tuning.iceSlideSpeed, tuning.gridMaxSpeed) / Mathf.Max(0.01f, _accelerationTime);
            _speed = Mathf.MoveTowards(_speed, target, rate * Time.fixedDeltaTime);
            UpdateFeedback(_speed > 0.05f);
            if (_speed <= 0f) return;

            Vector3 next = Vector3.MoveTowards(_rb.position, _gridGoal, _speed * Time.fixedDeltaTime);

            if (_sliding && TouchesPlayer(next))
            {
                _gridGoal = _puzzle.HaltBlock(this, _rb.position);
                _gridGoal.y = _rb.position.y;
                _sliding = false;
                _driveSpeed = 0f;
                return;
            }

            _rb.MovePosition(next);
            if ((next - _gridGoal).sqrMagnitude < GridArriveEpsilon) ArriveGrid();
        }

        private bool TouchesPlayer(Vector3 position)
        {
            if (_playerMask == 0) return false;
            Vector3 half = _halfSize * 0.95f;
            return Physics.OverlapBoxNonAlloc(position, half, _playerHits, transform.rotation, _playerMask, QueryTriggerInteraction.Ignore) > 0;
        }

        private void ArriveGrid()
        {
            _rb.MovePosition(_gridGoal);
            _moving = false;
            _sliding = false;
            _speed = 0f;
            UpdateFeedback(false);
            _puzzle.NotifyArrived(this);
        }

        public void LockAsSolved()
        {
            IsSolved = true;
            _driveSpeed = 0f;
            int layer = string.IsNullOrEmpty(_solvedLayerName) ? -1 : LayerMask.NameToLayer(_solvedLayerName);
            if (layer >= 0) gameObject.layer = layer;
        }

        public void SnapTo(Vector3 worldPosition)
        {
            _moving = false;
            _sliding = false;
            _speed = 0f;
            _driveSpeed = 0f;
            _awaitRelease = false;
            worldPosition.y = _rb.position.y;
            _rb.position = worldPosition;
            transform.position = worldPosition;
            UpdateFeedback(false);
        }
    }
}
