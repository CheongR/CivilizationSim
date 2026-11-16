using System;
using System.Collections.Generic;

namespace CivilizationSim.World
{
    /// <summary>
    /// 지역 지도의 변하지 않는 지형 분석 (GameIntent.md 6장 "시작할 때 한 번").
    /// 고도 → 웅덩이 메우기(Priority-Flood) → 흐름 방향 → 유역 면적 → 강 → 강에서의 높이(HAND).
    /// Unity를 참조하지 않는다. 배열 인덱스는 y * Width + x이다.
    /// </summary>
    public sealed class RegionTerrain
    {
        private static readonly int[] OffsetX = { 1, 1, 0, -1, -1, -1, 0, 1 };
        private static readonly int[] OffsetY = { 0, 1, 1, 1, 0, -1, -1, -1 };
        private static readonly double[] StepLength = { 1.0, 1.41421356, 1.0, 1.41421356, 1.0, 1.41421356, 1.0, 1.41421356 };

        public int Width { get; }
        public int Height { get; }
        public int TileCount => Width * Height;

        /// <summary>고도(m).</summary>
        public double[] Elevation { get; }
        /// <summary>웅덩이를 메운 고도(m). 항상 Elevation 이상이다.</summary>
        public double[] Filled { get; }
        /// <summary>물이 흘러가는 칸. 맵 가장자리는 -1(맵 밖으로 나간다).</summary>
        public int[] Downstream { get; }
        /// <summary>위에서 아래 순서의 칸 번호. 이 순서로 돌면 위쪽 물을 먼저 처리한다.</summary>
        public int[] UpstreamFirst { get; }
        /// <summary>이 칸으로 모이는 땅의 타일 수(자기 포함).</summary>
        public int[] Accumulation { get; }
        public bool[] IsRiver { get; }
        /// <summary>이 칸의 물이 처음 만나는 강 칸. 강을 만나지 않고 맵 밖으로 나가면 -1.</summary>
        public int[] NearestRiver { get; }
        /// <summary>그 강 칸에서의 높이(m). 강 칸은 0, 강을 만나지 않으면 +무한대.</summary>
        public double[] Hand { get; }
        /// <summary>물 흐름 방향의 경사(m/m).</summary>
        public double[] Slope { get; }
        /// <summary>강 칸마다 그 강으로 물이 모이는 땅(강 제외, HAND 오름차순). 강이 아니면 null.</summary>
        public int[][] FloodMembers { get; }
        /// <summary>메운 웅덩이마다 그 칸들. 한 웅덩이의 물은 함께 차고 빠진다.</summary>
        public int[][] Basins { get; private set; }

        public int RiverThreshold { get; private set; }

        public RegionTerrain(int width, int height, double[] elevation, RegionCoreSettings settings)
        {
            Width = width;
            Height = height;
            Elevation = elevation;
            int n = TileCount;
            Filled = new double[n];
            Downstream = new int[n];
            UpstreamFirst = new int[n];
            Accumulation = new int[n];
            IsRiver = new bool[n];
            NearestRiver = new int[n];
            Hand = new double[n];
            Slope = new double[n];
            FloodMembers = new int[n][];

            ComputeFlow(width, height, elevation, settings, Filled, Downstream, UpstreamFirst, Accumulation, Slope, new FlowWorkspace(n));
            RiverThreshold = MarkRivers(n, Accumulation, settings.RiverMinAreaTiles, IsRiver);
            ComputeHand(n, UpstreamFirst, Downstream, IsRiver, Filled, NearestRiver, Hand);
            BuildFloodMembers(settings.MaxFloodHandMeters);
            BuildBasins();
        }

        /// <summary>메운 깊이가 있는 칸을 이어진 덩어리로 묶는다.</summary>
        private void BuildBasins()
        {
            const double minDepth = 0.01;
            int n = TileCount;
            bool[] seen = new bool[n];
            List<int[]> basins = new List<int[]>();
            Stack<int> stack = new Stack<int>();

            for (int start = 0; start < n; start++)
            {
                if (seen[start] || Filled[start] - Elevation[start] < minDepth)
                {
                    continue;
                }

                List<int> members = new List<int>();
                seen[start] = true;
                stack.Push(start);

                while (stack.Count > 0)
                {
                    int tile = stack.Pop();
                    members.Add(tile);
                    int x = tile % Width;
                    int y = tile / Width;

                    for (int d = 0; d < 8; d++)
                    {
                        int nx = x + OffsetX[d];
                        int ny = y + OffsetY[d];

                        if (nx < 0 || ny < 0 || nx >= Width || ny >= Height)
                        {
                            continue;
                        }

                        int neighbor = ny * Width + nx;

                        if (!seen[neighbor] && Filled[neighbor] - Elevation[neighbor] >= minDepth)
                        {
                            seen[neighbor] = true;
                            stack.Push(neighbor);
                        }
                    }
                }

                basins.Add(members.ToArray());
            }

            Basins = basins.ToArray();
        }

        /// <summary>
        /// 시드로 고도를 만든다. 노이즈 산지 → 물이 골짜기를 깎음 → 강을 따라 낮고 평평한 땅(범람원)을 만든다.
        /// 큰 지형은 노이즈가, 강의 자리와 범람원의 띠는 물의 흐름이 정한다.
        /// </summary>
        public static double[] GenerateElevation(int width, int height, int seed, RegionCoreSettings settings)
        {
            int n = width * height;
            double[] elevation = new double[n];
            Random random = new Random(seed);
            double angle = random.NextDouble() * Math.PI * 2.0;
            double tiltX = Math.Cos(angle);
            double tiltY = Math.Sin(angle);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    double nx = (double)x / width;
                    double ny = (double)y / height;
                    double noise = FractalNoise(nx * settings.NoiseScale, ny * settings.NoiseScale, seed, settings.NoiseOctaves, settings.NoisePersistence);
                    double tilt = ((nx - 0.5) * tiltX + (ny - 0.5) * tiltY + 0.75) * settings.TiltMeters;
                    elevation[y * width + x] = settings.ReliefMeters * Math.Pow(noise, settings.ReliefExponent) + tilt;
                }
            }

            double[] filled = new double[n];
            int[] down = new int[n];
            int[] order = new int[n];
            int[] accumulation = new int[n];
            double[] slope = new double[n];
            FlowWorkspace workspace = new FlowWorkspace(n);

            for (int iteration = 0; iteration < settings.ErosionIterations; iteration++)
            {
                ComputeFlow(width, height, elevation, settings, filled, down, order, accumulation, slope, workspace);
                Erode(n, order, down, accumulation, filled, settings);
                Array.Copy(filled, elevation, n);
            }

            ComputeFlow(width, height, elevation, settings, filled, down, order, accumulation, slope, workspace);
            FlattenFloodplains(n, order, down, accumulation, filled, elevation, settings);
            ComputeFlow(width, height, elevation, settings, filled, down, order, accumulation, slope, workspace);
            CarveBasins(width, height, seed, elevation, filled, order, down, accumulation, settings);
            return elevation;
        }

        /// <summary>
        /// 호수와 습지의 분지를 판다. 호수는 큰 강 위에, 습지는 강가의 낮은 땅에 놓는다. 물은 물 수지가 채우므로 메마른 기후에서는 마른 분지로 남는다.
        /// 주변보다 많이 높은 땅은 깎지 않아 분지 모양이 골짜기를 따른다.
        /// </summary>
        private static void CarveBasins(int width, int height, int seed, double[] elevation, double[] filled, int[] order, int[] down, int[] accumulation, RegionCoreSettings settings)
        {
            int n = width * height;
            Random random = new Random(seed ^ 0x2f6e2b1);
            bool[] isRiver = new bool[n];
            int threshold = MarkRivers(n, accumulation, settings.RiverMinAreaTiles, isRiver);
            int[] nearest = new int[n];
            double[] hand = new double[n];
            ComputeHand(n, order, down, isRiver, filled, nearest, hand);
            List<int> placed = new List<int>();

            List<int> lakeSites = new List<int>();
            List<int> wetlandSites = new List<int>();

            for (int i = 0; i < n; i++)
            {
                int x = i % width;
                int y = i / width;
                int margin = Math.Min(Math.Min(x, y), Math.Min(width - 1 - x, height - 1 - y));

                if (isRiver[i] && margin >= settings.LakeRadiusMax + 6 && accumulation[i] >= threshold * 2 && accumulation[i] <= threshold * 16)
                {
                    lakeSites.Add(i);
                }
                else if (!isRiver[i] && margin >= settings.WetlandRadiusMax + 2 && hand[i] <= settings.WetlandMaxHandMeters)
                {
                    wetlandSites.Add(i);
                }
            }

            PlaceBasins(width, height, seed, random, lakeSites, placed, settings.LakeCount, 50, settings.LakeRadiusMin, settings.LakeRadiusMax, settings.LakeDepthMeters, settings.LakeRimMeters, elevation);
            PlaceBasins(width, height, seed + 7, random, wetlandSites, placed, settings.WetlandPatchCount, 16, settings.WetlandRadiusMin, settings.WetlandRadiusMax, settings.WetlandDepthMeters, settings.WetlandRimMeters, elevation);
        }

        private static void PlaceBasins(int width, int height, int seed, Random random, List<int> sites, List<int> placed, int count, int spacing, int radiusMin, int radiusMax, double depth, double rim, double[] elevation)
        {
            int made = 0;

            for (int attempt = 0; attempt < count * 40 && made < count && sites.Count > 0; attempt++)
            {
                int site = sites[random.Next(sites.Count)];
                int sx = site % width;
                int sy = site / width;
                bool tooClose = false;

                foreach (int other in placed)
                {
                    int dx = other % width - sx;
                    int dy = other / width - sy;

                    if (dx * dx + dy * dy < spacing * spacing)
                    {
                        tooClose = true;
                        break;
                    }
                }

                if (!tooClose)
                {
                    placed.Add(site);
                    CarveBasin(width, height, sx, sy, random.Next(radiusMin, radiusMax + 1), depth, rim, seed + made * 17, elevation);
                    made++;
                }
            }
        }

        private static void CarveBasin(int width, int height, int cx, int cy, int radius, double depth, double rim, int noiseSeed, double[] elevation)
        {
            double center = elevation[cy * width + cx];
            int minX = Math.Max(0, cx - radius * 2);
            int maxX = Math.Min(width - 1, cx + radius * 2);
            int minY = Math.Max(0, cy - radius * 2);
            int maxY = Math.Min(height - 1, cy + radius * 2);

            // 물이 고이는 높이는 둘레에서 가장 낮은 곳이다 — 바닥을 그보다 낮게 파야 물이 고인다. 둘레는 건드리지 않아 물길을 막지 않는다
            double spill = center;

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    double distance = Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    double reach = BasinReach(radius, x - cx, y - cy, noiseSeed);

                    if (distance >= reach && distance < reach + 1.5)
                    {
                        spill = Math.Min(spill, elevation[y * width + x]);
                    }
                }
            }

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    double distance = Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    double reach = BasinReach(radius, x - cx, y - cy, noiseSeed);
                    int tile = y * width + x;

                    if (distance >= reach || elevation[tile] > center + rim)
                    {
                        continue;
                    }

                    double t = distance / reach;
                    elevation[tile] = Math.Min(elevation[tile], spill - 0.05 - depth * (1.0 - t * t));
                }
            }
        }

        /// <summary>분지의 가장자리가 둥글기만 하지 않게 방향마다 반지름을 달리한다.</summary>
        private static double BasinReach(int radius, double dx, double dy, int noiseSeed)
        {
            double angle = Math.Atan2(dy, dx);
            return radius * (0.7 + 0.9 * ValueNoise(Math.Cos(angle) * 1.5 + 5.0, Math.Sin(angle) * 1.5 + 5.0, noiseSeed));
        }

        /// <summary>
        /// 물이 땅을 깎는다(스트림 파워 모형의 음해법 — 큰 값에서도 안정하다). 모이는 물이 많을수록 아래 칸 높이에 가까워져
        /// 큰 물길은 깊은 골짜기가 되고 비탈은 거의 그대로 남는다. 아래쪽 칸부터 처리한다. 결과는 filled에 쓴다.
        /// </summary>
        private static void Erode(int n, int[] order, int[] down, int[] accumulation, double[] filled, RegionCoreSettings settings)
        {
            for (int k = n - 1; k >= 0; k--)
            {
                int tile = order[k];
                int next = down[tile];

                if (next < 0)
                {
                    continue;
                }

                double factor = settings.ErosionStrength * Math.Pow(accumulation[tile], settings.ErosionAreaExponent);
                double carved = (filled[tile] + factor * filled[next]) / (1.0 + factor);
                filled[tile] = Math.Max(carved, filled[next] + settings.FillEpsilon);
            }
        }

        /// <summary>
        /// 강 가까이의 낮은 땅을 눌러 평평한 띠로 만든다. 강에서의 높이가 띠 안이면 줄이고, 띠 밖은 그만큼만 낮춰
        /// 물이 흐르는 방향의 높낮이 순서는 그대로 둔다. 띠는 큰 강일수록 넓다.
        /// </summary>
        private static void FlattenFloodplains(int n, int[] order, int[] down, int[] accumulation, double[] filled, double[] elevation, RegionCoreSettings settings)
        {
            bool[] isRiver = new bool[n];
            int threshold = MarkRivers(n, accumulation, settings.RiverMinAreaTiles, isRiver);
            int[] nearest = new int[n];
            double[] hand = new double[n];
            ComputeHand(n, order, down, isRiver, filled, nearest, hand);

            for (int i = 0; i < n; i++)
            {
                int river = nearest[i];

                if (river < 0 || river == i)
                {
                    elevation[i] = filled[i];
                    continue;
                }

                double band = settings.FloodplainBandMeters * Math.Pow(accumulation[river] / (double)threshold, settings.FloodplainBandExponent);
                double flattened = hand[i] < band
                    ? hand[i] * settings.FloodplainCompress
                    : band * settings.FloodplainCompress + (hand[i] - band);
                elevation[i] = filled[river] + flattened;
            }
        }

        public bool IsEdge(int index)
        {
            return IsEdge(index, Width, Height);
        }

        private static bool IsEdge(int index, int width, int height)
        {
            int x = index % width;
            int y = index / width;
            return x == 0 || y == 0 || x == width - 1 || y == height - 1;
        }

        /// <summary>
        /// Priority-Flood로 웅덩이를 메우고 흐름 방향과 유역 면적을 구한다.
        /// 맵 가장자리부터 낮은 칸을 먼저 넓혀 가며, 안쪽의 웅덩이를 넘치는 높이까지 메운다. 메운 칸에는 epsilon을 더해 모든 칸이 맵 밖까지 내리막이 되게 한다.
        /// 칸이 큐에서 나온 순서는 아래에서 위 순서이므로, 뒤집으면 위쪽 먼저(order)가 된다.
        /// </summary>
        private static void ComputeFlow(int width, int height, double[] elevation, RegionCoreSettings settings,
            double[] filled, int[] down, int[] order, int[] accumulation, double[] slope, FlowWorkspace workspace)
        {
            int n = width * height;
            bool[] visited = workspace.Visited;
            Array.Clear(visited, 0, n);
            MinHeap heap = workspace.Heap;
            heap.Clear();

            for (int i = 0; i < n; i++)
            {
                if (IsEdge(i, width, height))
                {
                    filled[i] = elevation[i];
                    visited[i] = true;
                    heap.Push(i, filled[i]);
                }
            }

            int popped = 0;

            while (heap.Count > 0)
            {
                int current = heap.Pop();
                order[n - 1 - popped] = current;
                popped++;
                int cx = current % width;
                int cy = current / width;

                for (int d = 0; d < 8; d++)
                {
                    int nx = cx + OffsetX[d];
                    int ny = cy + OffsetY[d];

                    if (nx < 0 || ny < 0 || nx >= width || ny >= height)
                    {
                        continue;
                    }

                    int neighbor = ny * width + nx;

                    if (!visited[neighbor])
                    {
                        visited[neighbor] = true;
                        filled[neighbor] = Math.Max(elevation[neighbor], filled[current] + settings.FillEpsilon);
                        heap.Push(neighbor, filled[neighbor]);
                    }
                }
            }

            for (int i = 0; i < n; i++)
            {
                down[i] = -1;
                slope[i] = 0.0;
                accumulation[i] = 1;

                if (IsEdge(i, width, height))
                {
                    continue;
                }

                int x = i % width;
                int y = i / width;
                double best = 0.0;

                for (int d = 0; d < 8; d++)
                {
                    int neighbor = (y + OffsetY[d]) * width + x + OffsetX[d];
                    double drop = (filled[i] - filled[neighbor]) / (StepLength[d] * settings.TileSizeMeters);

                    if (drop > best)
                    {
                        best = drop;
                        down[i] = neighbor;
                    }
                }

                slope[i] = best;
            }

            for (int k = 0; k < n; k++)
            {
                int tile = order[k];

                if (down[tile] >= 0)
                {
                    accumulation[down[tile]] += accumulation[tile];
                }
            }
        }

        /// <summary>강을 표시하고 기준 면적을 돌려준다. 어떤 시드에도 강이 하나는 있도록, 가장 큰 유역의 절반을 상한으로 둔다.</summary>
        private static int MarkRivers(int n, int[] accumulation, int minArea, bool[] isRiver)
        {
            int largest = 0;

            for (int i = 0; i < n; i++)
            {
                largest = Math.Max(largest, accumulation[i]);
            }

            int threshold = Math.Max(2, Math.Min(minArea, largest / 2));

            for (int i = 0; i < n; i++)
            {
                isRiver[i] = accumulation[i] >= threshold;
            }

            return threshold;
        }

        private static void ComputeHand(int n, int[] order, int[] down, bool[] isRiver, double[] filled, int[] nearest, double[] hand)
        {
            for (int k = n - 1; k >= 0; k--)
            {
                int tile = order[k];

                if (isRiver[tile])
                {
                    nearest[tile] = tile;
                    hand[tile] = 0.0;
                    continue;
                }

                int river = down[tile] >= 0 ? nearest[down[tile]] : -1;
                nearest[tile] = river;
                hand[tile] = river >= 0 ? filled[tile] - filled[river] : double.PositiveInfinity;
            }
        }

        private void BuildFloodMembers(double maxHand)
        {
            Dictionary<int, List<int>> members = new Dictionary<int, List<int>>();

            for (int i = 0; i < TileCount; i++)
            {
                int river = NearestRiver[i];

                if (river < 0 || river == i || Hand[i] > maxHand)
                {
                    continue;
                }

                if (!members.TryGetValue(river, out List<int> list))
                {
                    list = new List<int>();
                    members[river] = list;
                }

                list.Add(i);
            }

            foreach (KeyValuePair<int, List<int>> pair in members)
            {
                pair.Value.Sort((a, b) => Hand[a].CompareTo(Hand[b]));
                FloodMembers[pair.Key] = pair.Value.ToArray();
            }
        }

        private static double FractalNoise(double x, double y, int seed, int octaves, double persistence)
        {
            double total = 0.0;
            double amplitude = 1.0;
            double frequency = 1.0;
            double max = 0.0;

            for (int i = 0; i < octaves; i++)
            {
                total += ValueNoise(x * frequency, y * frequency, seed + i * 1013) * amplitude;
                max += amplitude;
                amplitude *= persistence;
                frequency *= 2.0;
            }

            return total / max;
        }

        private static double ValueNoise(double x, double y, int seed)
        {
            int x0 = (int)Math.Floor(x);
            int y0 = (int)Math.Floor(y);
            double tx = Smooth(x - x0);
            double ty = Smooth(y - y0);
            double bottom = Lerp(Hash(x0, y0, seed), Hash(x0 + 1, y0, seed), tx);
            double top = Lerp(Hash(x0, y0 + 1, seed), Hash(x0 + 1, y0 + 1, seed), tx);
            return Lerp(bottom, top, ty);
        }

        private static double Smooth(double t) => t * t * (3.0 - 2.0 * t);

        private static double Lerp(double a, double b, double t) => a + (b - a) * t;

        private static double Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)seed;
                h = (h ^ (uint)x) * 0x01000193u;
                h = (h ^ (uint)y) * 0x01000193u;
                h ^= h >> 13;
                h *= 0x5bd1e995u;
                h ^= h >> 15;
                return (h & 0xFFFFFF) / (double)0xFFFFFF;
            }
        }

        /// <summary>반복 계산마다 배열을 새로 만들지 않게 묶어 둔다.</summary>
        private sealed class FlowWorkspace
        {
            public readonly bool[] Visited;
            public readonly MinHeap Heap;

            public FlowWorkspace(int capacity)
            {
                Visited = new bool[capacity];
                Heap = new MinHeap(capacity);
            }
        }

        /// <summary>최소 힙. .NET Standard 2.1에는 PriorityQueue가 없다.</summary>
        private sealed class MinHeap
        {
            private readonly int[] items;
            private readonly double[] priorities;

            public int Count { get; private set; }

            public MinHeap(int capacity)
            {
                items = new int[capacity];
                priorities = new double[capacity];
            }

            public void Clear()
            {
                Count = 0;
            }

            public void Push(int item, double priority)
            {
                int i = Count++;

                while (i > 0)
                {
                    int parent = (i - 1) / 2;

                    if (priorities[parent] <= priority)
                    {
                        break;
                    }

                    items[i] = items[parent];
                    priorities[i] = priorities[parent];
                    i = parent;
                }

                items[i] = item;
                priorities[i] = priority;
            }

            public int Pop()
            {
                int top = items[0];
                Count--;
                int lastItem = items[Count];
                double lastPriority = priorities[Count];
                int i = 0;

                while (true)
                {
                    int child = 2 * i + 1;

                    if (child >= Count)
                    {
                        break;
                    }

                    if (child + 1 < Count && priorities[child + 1] < priorities[child])
                    {
                        child++;
                    }

                    if (priorities[child] >= lastPriority)
                    {
                        break;
                    }

                    items[i] = items[child];
                    priorities[i] = priorities[child];
                    i = child;
                }

                items[i] = lastItem;
                priorities[i] = lastPriority;
                return top;
            }
        }
    }
}
