using System;
using System.Collections.Generic;
using UnityEngine;

namespace CyberSiege
{
    public readonly struct ServerSlot
    {
        public readonly string Id;
        public readonly Vector2Int Cell;
        public readonly bool IsScheduledSlot;

        public ServerSlot(string id, Vector2Int cell, bool scheduled)
        {
            Id = id;
            Cell = cell;
            IsScheduledSlot = scheduled;
        }
    }

    /// <summary>
    /// Parsed `server_room_map` (30x18). Origin is the bottom-left cell; the text file lists the top row first.
    /// The same map drives the tilemap builder, the minimap, line of sight and the reachability tests.
    /// </summary>
    public sealed class RoomMap
    {
        public const int ExpectedWidth = 30;
        public const int ExpectedHeight = 18;
        public static readonly Vector2Int SpecStart = new Vector2Int(4, 4);
        public static readonly Vector2Int[] Neighbors4 =
        {
            new Vector2Int(0, -1), new Vector2Int(0, 1), new Vector2Int(-1, 0), new Vector2Int(1, 0)
        };

        readonly char[,] cells;

        RoomMap(char[,] cells, int width, int height, Vector2Int start)
        {
            this.cells = cells;
            Width = width;
            Height = height;
            Start = start;
        }

        public int Width { get; }
        public int Height { get; }
        public Vector2Int Start { get; }

        public static RoomMap Parse(string text)
        {
            if (text == null) throw new ArgumentNullException(nameof(text));
            var rows = new List<string>();
            foreach (var raw in text.TrimStart('﻿').Replace("\r", string.Empty).Split('\n'))
                if (raw.Length > 0) rows.Add(raw);
            if (rows.Count == 0) throw new FormatException("Room map is empty");

            int h = rows.Count;
            int w = rows[0].Length;
            var grid = new char[w, h];
            var start = SpecStart;
            bool foundStart = false;
            for (int r = 0; r < h; r++)
            {
                if (rows[r].Length != w) throw new FormatException($"Room map row {r} has width {rows[r].Length}, expected {w}");
                int y = h - 1 - r;
                for (int x = 0; x < w; x++)
                {
                    char c = rows[r][x];
                    grid[x, y] = c;
                    if (c == 'S' && !foundStart)
                    {
                        start = new Vector2Int(x, y);
                        foundStart = true;
                    }
                }
            }

            return new RoomMap(grid, w, h, start);
        }

        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        public char At(int x, int y) => InBounds(x, y) ? cells[x, y] : '#';

        public char At(Vector2Int c) => At(c.x, c.y);

        public static bool IsSolidChar(char c)
        {
            switch (c)
            {
                case '#':
                case 'R':
                case '1':
                case '2':
                case '3':
                case 'D': // desk
                case 'C': // PDU cabinet
                case 'P': // plant
                case 'H': // chair
                case 'X': // crates
                    return true;
                default:
                    return false;
            }
        }

        public static bool IsServerChar(char c) => c == 'R' || c == '1' || c == '2' || c == '3';

        public static string ScheduledIdFor(char c)
        {
            switch (c)
            {
                case '1': return "SRV-01";
                case '2': return "SRV-02";
                case '3': return "SRV-03";
                default: return null;
            }
        }

        public bool IsSolid(int x, int y) => IsSolidChar(At(x, y));

        public bool IsWalkable(Vector2Int c) => InBounds(c.x, c.y) && !IsSolidChar(cells[c.x, c.y]);

        /// <summary>All racks, scheduled slots first by id, decorative racks numbered top-left to bottom-right.</summary>
        public List<ServerSlot> GetServerSlots()
        {
            var list = new List<ServerSlot>();
            int rack = 1;
            for (int y = Height - 1; y >= 0; y--)
            {
                for (int x = 0; x < Width; x++)
                {
                    char c = cells[x, y];
                    if (!IsServerChar(c)) continue;
                    string id = ScheduledIdFor(c);
                    bool scheduled = id != null;
                    if (!scheduled) id = "RACK-" + (rack++).ToString("00");
                    list.Add(new ServerSlot(id, new Vector2Int(x, y), scheduled));
                }
            }
            return list;
        }

        public bool TryFindServer(string id, out Vector2Int cell)
        {
            foreach (var s in GetServerSlots())
            {
                if (s.Id != id) continue;
                cell = s.Cell;
                return true;
            }
            cell = default;
            return false;
        }

        /// <summary>Breadth-first search over walkable cells (4-neighbourhood).</summary>
        public HashSet<Vector2Int> ReachableFrom(Vector2Int start)
        {
            var seen = new HashSet<Vector2Int>();
            if (!IsWalkable(start)) return seen;
            var queue = new Queue<Vector2Int>();
            seen.Add(start);
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                foreach (var d in Neighbors4)
                {
                    var n = c + d;
                    if (seen.Contains(n) || !IsWalkable(n)) continue;
                    seen.Add(n);
                    queue.Enqueue(n);
                }
            }
            return seen;
        }

        public bool HasAdjacentCellIn(Vector2Int cell, HashSet<Vector2Int> region)
        {
            foreach (var d in Neighbors4)
                if (region.Contains(cell + d)) return true;
            return false;
        }

        /// <summary>Samples the segment; any solid cell other than the target's own cell blocks the view.</summary>
        public bool HasLineOfSight(Vector2 from, Vector2 to, Vector2Int targetCell)
        {
            float dist = Vector2.Distance(from, to);
            int steps = Mathf.Max(1, Mathf.CeilToInt(dist / 0.05f));
            for (int i = 1; i < steps; i++)
            {
                var p = Vector2.Lerp(from, to, i / (float)steps);
                var cell = new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));
                if (cell == targetCell) continue;
                if (IsSolid(cell.x, cell.y)) return false;
            }
            return true;
        }
    }

    public struct InteractionCandidate
    {
        public string Id;
        public Vector2 Center;
        public Vector2Int Cell;
    }

    /// <summary>Picks the nearest active server within range and with a clear line of sight; ties go to the lower id.</summary>
    public static class InteractionRules
    {
        const float TieEpsilon = 1e-4f;

        public static int SelectNearest(Vector2 point, IList<InteractionCandidate> candidates, float range, RoomMap map)
        {
            int best = -1;
            float bestDist = float.MaxValue;
            for (int i = 0; i < candidates.Count; i++)
            {
                var c = candidates[i];
                float d = Vector2.Distance(point, c.Center);
                if (d > range + TieEpsilon) continue;
                if (map != null && !map.HasLineOfSight(point, c.Center, c.Cell)) continue;
                bool better = best < 0
                              || d < bestDist - TieEpsilon
                              || (Mathf.Abs(d - bestDist) <= TieEpsilon && string.CompareOrdinal(c.Id, candidates[best].Id) < 0);
                if (!better) continue;
                best = i;
                bestDist = d;
            }
            return best;
        }
    }
}
