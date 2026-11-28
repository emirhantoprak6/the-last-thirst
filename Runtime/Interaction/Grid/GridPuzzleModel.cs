using System;

namespace Velum.Interaction
{
    [Serializable]
    public struct GridCell : IEquatable<GridCell>
    {
        public int X;
        public int Y;

        public GridCell(int x, int y) { X = x; Y = y; }

        public static readonly GridCell Up = new GridCell(0, 1);
        public static readonly GridCell Down = new GridCell(0, -1);
        public static readonly GridCell Left = new GridCell(-1, 0);
        public static readonly GridCell Right = new GridCell(1, 0);
        public static readonly GridCell[] Directions = { Up, Right, Down, Left };

        public static GridCell operator +(GridCell a, GridCell b) => new GridCell(a.X + b.X, a.Y + b.Y);
        public static GridCell operator -(GridCell a, GridCell b) => new GridCell(a.X - b.X, a.Y - b.Y);
        public static bool operator ==(GridCell a, GridCell b) => a.X == b.X && a.Y == b.Y;
        public static bool operator !=(GridCell a, GridCell b) => !(a == b);
        public bool Equals(GridCell other) => this == other;
        public override bool Equals(object obj) => obj is GridCell c && this == c;
        public override int GetHashCode() => (X * 397) ^ Y;
        public override string ToString() => $"({X},{Y})";
    }

    public sealed class GridPuzzleModel
    {
        public enum Tile : byte { Floor, Wall, Ice, Plate, IcePlate }

        public int Width { get; }
        public int Height { get; }

        private readonly Tile[] _tiles;
        private readonly GridCell[] _start;
        private readonly GridCell[] _blocks;

        public int BlockCount => _blocks.Length;
        public int PlateCount { get; }

        private GridPuzzleModel(int width, int height, Tile[] tiles, GridCell[] start)
        {
            Width = width;
            Height = height;
            _tiles = tiles;
            _start = start;
            _blocks = (GridCell[])start.Clone();
            int plates = 0;
            for (int i = 0; i < tiles.Length; i++) if (IsPlateTile(tiles[i])) plates++;
            PlateCount = plates;
        }

        public static GridPuzzleModel Parse(string[] rows)
        {
            if (rows == null || rows.Length == 0) throw new ArgumentException("Boş düzen.");
            int h = rows.Length;
            int w = rows[0].Length;
            var tiles = new Tile[w * h];
            int blockCount = 0;
            foreach (string r in rows)
            {
                if (r.Length != w) throw new ArgumentException("Satır uzunlukları eşit değil.");
                foreach (char ch in r) if (ch == 'B' || ch == 'D' || ch == '*') blockCount++;
            }
            var blocks = new GridCell[blockCount];
            int b = 0;
            for (int row = 0; row < h; row++)
            {
                int y = h - 1 - row;
                for (int x = 0; x < w; x++)
                {
                    char ch = rows[row][x];
                    Tile t;
                    switch (ch)
                    {
                        case '.': t = Tile.Floor; break;
                        case '#': t = Tile.Wall; break;
                        case '~': t = Tile.Ice; break;
                        case 'o': t = Tile.Plate; break;
                        case 'O': t = Tile.IcePlate; break;
                        case 'B': t = Tile.Floor; blocks[b++] = new GridCell(x, y); break;
                        case 'D': t = Tile.Ice; blocks[b++] = new GridCell(x, y); break;
                        case '*': t = Tile.Plate; blocks[b++] = new GridCell(x, y); break;
                        default: throw new ArgumentException($"Bilinmeyen karakter '{ch}'.");
                    }
                    tiles[y * w + x] = t;
                }
            }
            return new GridPuzzleModel(w, h, tiles, blocks);
        }

        public bool InBounds(GridCell c) => c.X >= 0 && c.Y >= 0 && c.X < Width && c.Y < Height;

        public Tile TileAt(GridCell c) => InBounds(c) ? _tiles[c.Y * Width + c.X] : Tile.Wall;

        public GridCell BlockAt(int index) => _blocks[index];

        public GridCell StartOf(int index) => _start[index];

        public int BlockIndexAt(GridCell c)
        {
            for (int i = 0; i < _blocks.Length; i++) if (_blocks[i] == c) return i;
            return -1;
        }

        public bool IsFreeForBlock(GridCell c) => InBounds(c) && TileAt(c) != Tile.Wall && BlockIndexAt(c) < 0;

        public bool IsStandable(GridCell c)
        {
            if (c.X < -1 || c.Y < -1 || c.X > Width || c.Y > Height) return false;
            if (!InBounds(c)) return true;
            return TileAt(c) != Tile.Wall && BlockIndexAt(c) < 0;
        }

        public bool TryGetPushTarget(int blockIndex, GridCell dir, out GridCell target, Func<GridCell, bool> extraBlocked = null)
        {
            GridCell from = _blocks[blockIndex];
            target = from;
            GridCell next = from + dir;
            if (!IsFreeForBlock(next) || (extraBlocked != null && extraBlocked(next))) return false;
            target = next;
            while (IsSlippery(TileAt(target)))
            {
                next = target + dir;
                if (!IsFreeForBlock(next) || (extraBlocked != null && extraBlocked(next))) break;
                target = next;
            }
            return true;
        }

        public bool Push(int blockIndex, GridCell dir)
        {
            if (!TryGetPushTarget(blockIndex, dir, out GridCell target)) return false;
            _blocks[blockIndex] = target;
            return true;
        }

        public void SetBlock(int blockIndex, GridCell cell) => _blocks[blockIndex] = cell;

        public bool IsSolved
        {
            get
            {
                if (PlateCount == 0) return false;
                for (int i = 0; i < _tiles.Length; i++)
                {
                    if (!IsPlateTile(_tiles[i])) continue;
                    if (BlockIndexAt(new GridCell(i % Width, i / Width)) < 0) return false;
                }
                return true;
            }
        }

        public bool IsPlateCovered(GridCell plate) => IsPlateTile(TileAt(plate)) && BlockIndexAt(plate) >= 0;

        public static bool IsPlateTile(Tile t) => t == Tile.Plate || t == Tile.IcePlate;

        public static bool IsSlippery(Tile t) => t == Tile.Ice || t == Tile.IcePlate;

        public void Reset()
        {
            for (int i = 0; i < _blocks.Length; i++) _blocks[i] = _start[i];
        }

        public void CopyBlocksTo(GridCell[] buffer)
        {
            for (int i = 0; i < _blocks.Length; i++) buffer[i] = _blocks[i];
        }

        public void SetBlocks(GridCell[] cells)
        {
            for (int i = 0; i < _blocks.Length; i++) _blocks[i] = cells[i];
        }
    }
}
