using System;
using System.Collections.Generic;
using UnityEngine;

namespace CivilizationSim.World
{
    /// <summary>
    /// 떠나온 땅의 기록 (1층, 재설계 계획 3.9 E "방문 기록"). 무리가 다른 세계 타일로 떠날 때 그 타일의 지형 지도에서
    /// 사람이 바꾼 것만 남긴다 — 땅 자체는 시드로 다시 만들 수 있어서 저장하지 않는다.
    /// - 식생 상태(벤 자리·탄 자리·회복 단계), 지역 코어의 해
    /// - 구역별 사슴·늑대 수(사냥한 터가 줄어든 채로 남는다)
    /// - 흔적 기록(TraceLog), 길로 남은 칸, 지은 건물의 자리, 사람이 만든 장소(무덤 터)
    /// 돌아오면 같은 시드로 땅을 만들고, 이 기록을 덮고, 흐른 해만큼 땅을 돌린다(따라잡기).
    /// 화면에 목록이나 점수로 보여 주지 않는다. Unity 형식은 Vector2Int만 쓴다.
    /// </summary>
    public sealed class RegionMemory
    {
        /// <summary>남긴 건물 하나.</summary>
        public sealed class BuildingMark
        {
            /// <summary>BuildingType 값(Society를 참조하지 않으려고 정수로 둔다).</summary>
            public int Type;
            public Vector2Int Position;
            /// <summary>떠날 때 남은 갈래의 것이었는가(아니면 이미 버려진 건물).</summary>
            public bool OwnedByStayers;
        }

        /// <summary>사람이 만든 장소 하나(무덤 터).</summary>
        public sealed class PlaceMark
        {
            public int Kind;
            public string Name;
            public Vector2Int Position;
        }

        public int Tile;
        /// <summary>떠난 게임의 해(SimulationClock.Year).</summary>
        public int LeftYear;
        /// <summary>떠날 때 지역 코어의 해(RegionSimulation.Year).</summary>
        public int RegionYear;
        public int Width;
        public int Height;

        public int[] Stage;
        public RegionVegetationCause[] Cause;
        public int[] CauseYear;
        public double[] Progress;
        public int[] Stress;
        public double[] Herbivores;
        public double[] Predators;

        public TraceLog Trace;
        public List<Vector2Int> PathTiles = new List<Vector2Int>();
        public List<BuildingMark> Buildings = new List<BuildingMark>();
        public List<PlaceMark> Places = new List<PlaceMark>();

        /// <summary>마지막 터(정착지가 있던 칸). 없으면 (−1, −1).</summary>
        public Vector2Int LastSite = new Vector2Int(-1, -1);

        /// <summary>떠날 때 숲·덤불이었던 칸 수와, 땅이 정한 원래 식생으로 숲·덤불인 칸 수 — 세계 지도의 말("숲이 성겨 보인다")에 쓴다.</summary>
        public int WoodedTiles;
        public int PotentialWoodedTiles;
        /// <summary>떠날 때 지역의 사슴 수.</summary>
        public double DeerAtLeave;

        /// <summary>지역 코어의 지금 상태를 남긴다. 흔적·건물·장소는 부르는 쪽이 채운다.</summary>
        public static RegionMemory Capture(int tile, int gameYear, RegionSimulation region)
        {
            if (region == null)
            {
                throw new ArgumentNullException(nameof(region));
            }

            RegionVegetation vegetation = region.Vegetation;
            int n = vegetation.Stage.Length;
            RegionMemory memory = new RegionMemory
            {
                Tile = tile,
                LeftYear = gameYear,
                RegionYear = region.Year,
                Width = region.Terrain.Width,
                Height = region.Terrain.Height,
                Stage = new int[n],
                Cause = new RegionVegetationCause[n],
                CauseYear = new int[n],
                Progress = new double[n],
                Stress = new int[n],
                Herbivores = (double[])region.Fauna.Herbivores.Clone(),
                Predators = (double[])region.Fauna.Predators.Clone(),
                DeerAtLeave = region.Fauna.TotalHerbivores(),
            };

            vegetation.CopyChangeableState(memory.Stage, memory.Cause, memory.CauseYear, memory.Progress, memory.Stress);

            for (int i = 0; i < n; i++)
            {
                if (vegetation.Stage[i] >= RegionVegetation.StageShrub && vegetation.Potential[i] != RegionVegetationType.Marsh)
                {
                    memory.WoodedTiles++;
                }

                if (vegetation.Potential[i] == RegionVegetationType.Shrub || vegetation.Potential[i] == RegionVegetationType.Forest)
                {
                    memory.PotentialWoodedTiles++;
                }
            }

            return memory;
        }

        /// <summary>저장 파일에 적는다(SaveSystem).</summary>
        public void Write(System.IO.BinaryWriter writer)
        {
            writer.Write(Tile);
            writer.Write(LeftYear);
            writer.Write(RegionYear);
            writer.Write(Width);
            writer.Write(Height);
            writer.Write(Stage.Length);

            for (int i = 0; i < Stage.Length; i++)
            {
                writer.Write((byte)Stage[i]);
                writer.Write((byte)Cause[i]);
                writer.Write(CauseYear[i]);
                writer.Write(Progress[i]);
                writer.Write(Stress[i]);
            }

            writer.Write(Herbivores.Length);

            for (int i = 0; i < Herbivores.Length; i++)
            {
                writer.Write(Herbivores[i]);
                writer.Write(Predators[i]);
            }

            writer.Write(Trace != null);
            Trace?.Write(writer);
            writer.Write(PathTiles.Count);

            foreach (Vector2Int tile in PathTiles)
            {
                writer.Write(tile.x);
                writer.Write(tile.y);
            }

            writer.Write(Buildings.Count);

            foreach (BuildingMark mark in Buildings)
            {
                writer.Write(mark.Type);
                writer.Write(mark.Position.x);
                writer.Write(mark.Position.y);
                writer.Write(mark.OwnedByStayers);
            }

            writer.Write(Places.Count);

            foreach (PlaceMark place in Places)
            {
                writer.Write(place.Kind);
                writer.Write(place.Name ?? string.Empty);
                writer.Write(place.Position.x);
                writer.Write(place.Position.y);
            }

            writer.Write(LastSite.x);
            writer.Write(LastSite.y);
            writer.Write(WoodedTiles);
            writer.Write(PotentialWoodedTiles);
            writer.Write(DeerAtLeave);
        }

        public static RegionMemory Read(System.IO.BinaryReader reader)
        {
            RegionMemory memory = new RegionMemory
            {
                Tile = reader.ReadInt32(),
                LeftYear = reader.ReadInt32(),
                RegionYear = reader.ReadInt32(),
                Width = reader.ReadInt32(),
                Height = reader.ReadInt32(),
            };

            int n = reader.ReadInt32();
            memory.Stage = new int[n];
            memory.Cause = new RegionVegetationCause[n];
            memory.CauseYear = new int[n];
            memory.Progress = new double[n];
            memory.Stress = new int[n];

            for (int i = 0; i < n; i++)
            {
                memory.Stage[i] = reader.ReadByte();
                memory.Cause[i] = (RegionVegetationCause)reader.ReadByte();
                memory.CauseYear[i] = reader.ReadInt32();
                memory.Progress[i] = reader.ReadDouble();
                memory.Stress[i] = reader.ReadInt32();
            }

            int zones = reader.ReadInt32();
            memory.Herbivores = new double[zones];
            memory.Predators = new double[zones];

            for (int i = 0; i < zones; i++)
            {
                memory.Herbivores[i] = reader.ReadDouble();
                memory.Predators[i] = reader.ReadDouble();
            }

            if (reader.ReadBoolean())
            {
                memory.Trace = TraceLog.Read(reader);
            }

            int paths = reader.ReadInt32();

            for (int i = 0; i < paths; i++)
            {
                memory.PathTiles.Add(new Vector2Int(reader.ReadInt32(), reader.ReadInt32()));
            }

            int buildings = reader.ReadInt32();

            for (int i = 0; i < buildings; i++)
            {
                memory.Buildings.Add(new BuildingMark
                {
                    Type = reader.ReadInt32(),
                    Position = new Vector2Int(reader.ReadInt32(), reader.ReadInt32()),
                    OwnedByStayers = reader.ReadBoolean(),
                });
            }

            int places = reader.ReadInt32();

            for (int i = 0; i < places; i++)
            {
                memory.Places.Add(new PlaceMark
                {
                    Kind = reader.ReadInt32(),
                    Name = reader.ReadString(),
                    Position = new Vector2Int(reader.ReadInt32(), reader.ReadInt32()),
                });
            }

            memory.LastSite = new Vector2Int(reader.ReadInt32(), reader.ReadInt32());
            memory.WoodedTiles = reader.ReadInt32();
            memory.PotentialWoodedTiles = reader.ReadInt32();
            memory.DeerAtLeave = reader.ReadDouble();
            return memory;
        }

        /// <summary>같은 시드로 다시 만든 땅에 남긴 상태를 덮는다(사전 실행이 끝난 직후에 부른다). 크기가 다르면 아무것도 하지 않는다.</summary>
        public bool RestoreLand(RegionSimulation region)
        {
            if (region == null || region.Terrain.Width != Width || region.Terrain.Height != Height
                || region.Vegetation.Stage.Length != Stage.Length || region.Fauna.Herbivores.Length != Herbivores.Length)
            {
                return false;
            }

            region.Vegetation.RestoreChangeableState(Stage, Cause, CauseYear, Progress, Stress);
            Array.Copy(Herbivores, region.Fauna.Herbivores, Herbivores.Length);
            Array.Copy(Predators, region.Fauna.Predators, Predators.Length);
            region.RestoreYear(RegionYear);
            region.Zones.MarkDirty();
            region.Fauna.MarkDirty();
            return true;
        }
    }
}
