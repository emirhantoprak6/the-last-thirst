using System;
using System.Collections.Generic;
using System.Text;

namespace Velum.Interaction
{
    public static class GridPuzzleSolver
    {
        public struct Move
        {
            public int Block;
            public GridCell Direction;
            public GridCell From;
            public GridCell To;
        }

        public sealed class Result
        {
            public bool Solvable;
            public int ShortestPushes = -1;
            public int StateCount;

            public int DeadEndStates;
            public bool StateLimitHit;
            public readonly List<Move> Solution = new List<Move>();

            public override string ToString()
            {
                var sb = new StringBuilder();
                sb.Append(Solvable ? $"ÇÖZÜLEBİLİR · en kısa {ShortestPushes} itme" : "ÇÖZÜLEMEZ");
                sb.Append($" · durum {StateCount} · çıkmaz durum {DeadEndStates}");
                if (StateLimitHit) sb.Append(" · DURUM SINIRI AŞILDI (sonuç eksik)");
                return sb.ToString();
            }
        }

        private sealed class Node
        {
            public GridCell[] Blocks;
            public int Parent;
            public Move Move;
            public readonly List<int> Next = new List<int>();
        }

        public static Result Solve(string[] layout, int maxStates = 200000)
        {
            GridPuzzleModel model = GridPuzzleModel.Parse(layout);
            var result = new Result();
            int n = model.BlockCount;
            var start = new GridCell[n];
            model.CopyBlocksTo(start);

            var nodes = new List<Node>();
            var index = new Dictionary<string, int>();
            var queue = new Queue<int>();
            var solvedNodes = new List<int>();

            string startKey = Key(model, start);
            nodes.Add(new Node { Blocks = start, Parent = -1 });
            index[startKey] = 0;
            queue.Enqueue(0);

            HashSet<GridCell> reach = Reachable(model);
            int firstSolved = -1;
            while (queue.Count > 0)
            {
                int id = queue.Dequeue();
                Node node = nodes[id];
                model.SetBlocks(node.Blocks);
                if (model.IsSolved)
                {
                    solvedNodes.Add(id);
                    if (firstSolved < 0) firstSolved = id;
                }

                for (int b = 0; b < n; b++)
                {
                    foreach (GridCell dir in GridCell.Directions)
                    {
                        model.SetBlocks(node.Blocks);
                        GridCell from = node.Blocks[b];
                        GridCell behind = from - dir;
                        if (!reach.Contains(behind) || !model.IsStandable(behind)) continue;
                        if (!model.TryGetPushTarget(b, dir, out GridCell to)) continue;

                        var next = (GridCell[])node.Blocks.Clone();
                        next[b] = to;
                        model.SetBlocks(next);
                        string key = Key(model, next);
                        if (!index.TryGetValue(key, out int nextId))
                        {
                            if (nodes.Count >= maxStates)
                            {
                                result.StateLimitHit = true;
                                continue;
                            }
                            nextId = nodes.Count;
                            nodes.Add(new Node { Blocks = next, Parent = id, Move = new Move { Block = b, Direction = dir, From = from, To = to } });
                            index[key] = nextId;
                            queue.Enqueue(nextId);
                        }
                        node.Next.Add(nextId);
                    }
                }
            }

            result.StateCount = nodes.Count;
            result.Solvable = firstSolved >= 0;
            if (result.Solvable)
            {
                var path = new List<Move>();
                for (int id = firstSolved; nodes[id].Parent >= 0; id = nodes[id].Parent) path.Add(nodes[id].Move);
                path.Reverse();
                result.Solution.AddRange(path);
                result.ShortestPushes = path.Count;
            }
            result.DeadEndStates = CountDeadEnds(nodes, solvedNodes);
            model.Reset();
            return result;
        }

        private static int CountDeadEnds(List<Node> nodes, List<int> solved)
        {
            var reverse = new List<int>[nodes.Count];
            for (int i = 0; i < nodes.Count; i++) reverse[i] = new List<int>();
            for (int i = 0; i < nodes.Count; i++)
                foreach (int j in nodes[i].Next) reverse[j].Add(i);

            var good = new bool[nodes.Count];
            var stack = new Stack<int>(solved);
            foreach (int s in solved) good[s] = true;
            while (stack.Count > 0)
            {
                int id = stack.Pop();
                foreach (int p in reverse[id])
                {
                    if (good[p]) continue;
                    good[p] = true;
                    stack.Push(p);
                }
            }
            int dead = 0;
            for (int i = 0; i < good.Length; i++) if (!good[i]) dead++;
            return dead;
        }

        private static HashSet<GridCell> Reachable(GridPuzzleModel model)
        {
            var seen = new HashSet<GridCell>();
            var open = new Queue<GridCell>();
            var origin = new GridCell(-1, -1);
            seen.Add(origin);
            open.Enqueue(origin);
            while (open.Count > 0)
            {
                GridCell c = open.Dequeue();
                foreach (GridCell d in GridCell.Directions)
                {
                    GridCell n = c + d;
                    if (seen.Contains(n) || !IsWalkable(model, n)) continue;
                    seen.Add(n);
                    open.Enqueue(n);
                }
            }
            return seen;
        }

        private static bool IsWalkable(GridPuzzleModel model, GridCell c)
        {
            if (c.X < -1 || c.Y < -1 || c.X > model.Width || c.Y > model.Height) return false;
            return !model.InBounds(c) || model.TileAt(c) != GridPuzzleModel.Tile.Wall;
        }

        private static string Key(GridPuzzleModel model, GridCell[] blocks)
        {
            var sorted = (GridCell[])blocks.Clone();
            Array.Sort(sorted, (a, b) => a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.X.CompareTo(b.X));
            var sb = new StringBuilder();
            foreach (GridCell c in sorted) sb.Append(c.X).Append(',').Append(c.Y).Append(';');
            return sb.ToString();
        }
    }
}
