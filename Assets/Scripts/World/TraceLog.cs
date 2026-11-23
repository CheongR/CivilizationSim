using System.Collections.Generic;
using UnityEngine;

namespace CivilizationSim.World
{
    /// <summary>
    /// 흔적 기록 (1층, 재설계 계획 3.5). 무리가 땅에 남긴 것을 칸 단위로 쌓는다 — 나중에 소급할 수 없어서 무리 명령이 생기는 단계부터 기록한다.
    /// - 오래 산 터: 정착지가 있던 칸과 머문 날(<see cref="Sites"/>)
    /// - 반복해서 다닌 길: 사람이 칸에 들어선 횟수(<see cref="Footfalls"/>)
    /// - 불 놓은 땅: 불을 놓은 칸과 날(<see cref="Burns"/>)
    /// 화면에 점수나 목록으로 보여 주지 않는다. 시대 전환(R5)이 이 기록을 읽어 지도의 모습으로 바꾼다.
    /// 화면과 분리된 순수 데이터라 headless로도 쓸 수 있다.
    /// </summary>
    public sealed class TraceLog
    {
        /// <summary>정착지가 한 자리에 머문 기록 하나.</summary>
        public sealed class Site
        {
            public int TribeId;
            public Vector2Int Position;
            public int FromDay;
            /// <summary>떠난 날. 아직 머무는 중이면 −1.</summary>
            public int ToDay = -1;

            public bool IsOpen => ToDay < 0;

            public int DaysLived(int today)
            {
                return Mathf.Max(0, (IsOpen ? today : ToDay) - FromDay);
            }
        }

        /// <summary>불을 놓은 기록 하나.</summary>
        public sealed class Burn
        {
            public int TribeId;
            public Vector2Int Position;
            public int Day;
            /// <summary>탄 칸의 수.</summary>
            public int Tiles;
        }

        public int Width { get; }
        public int Height { get; }
        /// <summary>칸마다 사람이 들어선 횟수(y * Width + x).</summary>
        public int[] Footfalls { get; }
        public List<Site> Sites { get; } = new List<Site>();
        public List<Burn> Burns { get; } = new List<Burn>();
        /// <summary>불에 탄 적이 있는 칸(y * Width + x).</summary>
        public HashSet<int> BurnedTiles { get; } = new HashSet<int>();
        /// <summary>무리 명령으로 개간한 칸(y * Width + x) — 나무·덤불을 베어 풀밭으로 연 칸.</summary>
        public HashSet<int> ClearedTiles { get; } = new HashSet<int>();
        /// <summary>개간한 기록(자리·날·벤 칸 수). Burn과 같은 형식이다.</summary>
        public List<Burn> Clearings { get; } = new List<Burn>();

        public TraceLog(int width, int height)
        {
            Width = Mathf.Max(1, width);
            Height = Mathf.Max(1, height);
            Footfalls = new int[Width * Height];
        }

        public void AddFootfall(Vector2Int tile)
        {
            if (tile.x >= 0 && tile.y >= 0 && tile.x < Width && tile.y < Height)
            {
                Footfalls[tile.y * Width + tile.x]++;
            }
        }

        /// <summary>그 부족이 지금 머무는 터의 기록. 없으면 null.</summary>
        public Site GetOpenSite(int tribeId)
        {
            for (int i = Sites.Count - 1; i >= 0; i--)
            {
                if (Sites[i].TribeId == tribeId && Sites[i].IsOpen)
                {
                    return Sites[i];
                }
            }

            return null;
        }

        /// <summary>
        /// 그 부족의 정착지가 지금 <paramref name="position"/>에 있다고 적는다. 같은 자리면 아무 일도 없고,
        /// 자리가 바뀌었으면 앞의 기록을 닫고(떠난 날) 새 기록을 연다.
        /// </summary>
        public void NoteSettlement(int tribeId, Vector2Int position, int today)
        {
            Site open = GetOpenSite(tribeId);

            if (open != null && open.Position == position)
            {
                return;
            }

            if (open != null)
            {
                open.ToDay = today;
            }

            Sites.Add(new Site { TribeId = tribeId, Position = position, FromDay = today });
        }

        /// <summary>그 부족의 열린 터 기록을 닫는다(정착지가 없어졌을 때).</summary>
        public void CloseSite(int tribeId, int today)
        {
            Site open = GetOpenSite(tribeId);

            if (open != null)
            {
                open.ToDay = today;
            }
        }

        /// <summary>열린 터 기록을 모두 닫는다(무리가 이 땅을 떠날 때). 다시 돌아오면 새 기록이 열린다.</summary>
        public void CloseAllSites(int today)
        {
            for (int i = 0; i < Sites.Count; i++)
            {
                if (Sites[i].IsOpen)
                {
                    Sites[i].ToDay = today;
                }
            }
        }

        public void AddClearedTile(Vector2Int tile)
        {
            if (tile.x >= 0 && tile.y >= 0 && tile.x < Width && tile.y < Height)
            {
                ClearedTiles.Add(tile.y * Width + tile.x);
            }
        }

        public void AddClearing(int tribeId, Vector2Int position, int day, int tiles)
        {
            Clearings.Add(new Burn { TribeId = tribeId, Position = position, Day = day, Tiles = tiles });
        }

        public void AddBurnedTile(Vector2Int tile)
        {
            if (tile.x >= 0 && tile.y >= 0 && tile.x < Width && tile.y < Height)
            {
                BurnedTiles.Add(tile.y * Width + tile.x);
            }
        }

        public void AddBurn(int tribeId, Vector2Int position, int day, int tiles)
        {
            Burns.Add(new Burn { TribeId = tribeId, Position = position, Day = day, Tiles = tiles });
        }

        /// <summary>저장 파일에 적는다(SaveSystem).</summary>
        public void Write(System.IO.BinaryWriter writer)
        {
            writer.Write(Width);
            writer.Write(Height);

            for (int i = 0; i < Footfalls.Length; i++)
            {
                writer.Write(Footfalls[i]);
            }

            writer.Write(Sites.Count);

            foreach (Site site in Sites)
            {
                writer.Write(site.TribeId);
                writer.Write(site.Position.x);
                writer.Write(site.Position.y);
                writer.Write(site.FromDay);
                writer.Write(site.ToDay);
            }

            writer.Write(Burns.Count);

            foreach (Burn burn in Burns)
            {
                writer.Write(burn.TribeId);
                writer.Write(burn.Position.x);
                writer.Write(burn.Position.y);
                writer.Write(burn.Day);
                writer.Write(burn.Tiles);
            }

            writer.Write(BurnedTiles.Count);

            foreach (int tile in BurnedTiles)
            {
                writer.Write(tile);
            }

            writer.Write(Clearings.Count);

            foreach (Burn clearing in Clearings)
            {
                writer.Write(clearing.TribeId);
                writer.Write(clearing.Position.x);
                writer.Write(clearing.Position.y);
                writer.Write(clearing.Day);
                writer.Write(clearing.Tiles);
            }

            writer.Write(ClearedTiles.Count);

            foreach (int tile in ClearedTiles)
            {
                writer.Write(tile);
            }
        }

        public static TraceLog Read(System.IO.BinaryReader reader)
        {
            TraceLog trace = new TraceLog(reader.ReadInt32(), reader.ReadInt32());

            for (int i = 0; i < trace.Footfalls.Length; i++)
            {
                trace.Footfalls[i] = reader.ReadInt32();
            }

            int sites = reader.ReadInt32();

            for (int i = 0; i < sites; i++)
            {
                trace.Sites.Add(new Site
                {
                    TribeId = reader.ReadInt32(),
                    Position = new Vector2Int(reader.ReadInt32(), reader.ReadInt32()),
                    FromDay = reader.ReadInt32(),
                    ToDay = reader.ReadInt32(),
                });
            }

            int burns = reader.ReadInt32();

            for (int i = 0; i < burns; i++)
            {
                trace.Burns.Add(new Burn
                {
                    TribeId = reader.ReadInt32(),
                    Position = new Vector2Int(reader.ReadInt32(), reader.ReadInt32()),
                    Day = reader.ReadInt32(),
                    Tiles = reader.ReadInt32(),
                });
            }

            int burned = reader.ReadInt32();

            for (int i = 0; i < burned; i++)
            {
                trace.BurnedTiles.Add(reader.ReadInt32());
            }

            int clearings = reader.ReadInt32();

            for (int i = 0; i < clearings; i++)
            {
                trace.Clearings.Add(new Burn
                {
                    TribeId = reader.ReadInt32(),
                    Position = new Vector2Int(reader.ReadInt32(), reader.ReadInt32()),
                    Day = reader.ReadInt32(),
                    Tiles = reader.ReadInt32(),
                });
            }

            int cleared = reader.ReadInt32();

            for (int i = 0; i < cleared; i++)
            {
                trace.ClearedTiles.Add(reader.ReadInt32());
            }

            return trace;
        }
    }
}
