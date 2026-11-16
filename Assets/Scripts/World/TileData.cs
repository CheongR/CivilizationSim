using System;
using CivilizationSim.Core;
using UnityEngine;

namespace CivilizationSim.World
{
    [Serializable]
    public class TileData
    {
        public Vector2Int Position;
        public TileType TerrainType;
        public bool IsWalkable;
        public int FoodAmount;
        public int MaxFoodAmount;
        public int WoodAmount;
        public int StoneAmount;
        public int OreAmount;

        // 농경(밭) 전용 — 지형이 아니라 그 타일에 완공된 Farm 건물이 있을 때만
        // FarmProductionSystem이 채워준다. 다른 자원처럼 지형 기본값이 없어 항상 0에서 시작한다.
        public int GrainAmount;
        public int OwnerTribeId;
        public int BuildingId;
        public int ReservedJobId;

        public bool HasOwner => SimulationIds.IsAssigned(OwnerTribeId);
        public bool HasBuilding => SimulationIds.IsAssigned(BuildingId);
        public bool HasReservedJob => SimulationIds.IsAssigned(ReservedJobId);
        public bool HasFood => FoodAmount > 0;
        public bool HasWood => WoodAmount > 0;
        public bool HasStone => StoneAmount > 0;
        public bool HasOre => OreAmount > 0;
        public bool HasGrain => GrainAmount > 0;

        public TileData(Vector2Int position, TileType terrainType)
        {
            Position = position;
            OwnerTribeId = SimulationIds.None;
            BuildingId = SimulationIds.None;
            ReservedJobId = SimulationIds.None;
            SetTerrain(terrainType);
        }

        public void SetTerrain(TileType terrainType)
        {
            TerrainType = terrainType;
            IsWalkable = GetDefaultWalkable(terrainType);
            FoodAmount = GetDefaultFood(terrainType);
            MaxFoodAmount = FoodAmount;
            WoodAmount = GetDefaultWood(terrainType);
            StoneAmount = GetDefaultStone(terrainType);
            OreAmount = GetDefaultOre(terrainType);
            GrainAmount = 0;
        }

        public int HarvestFood(int requestedAmount)
        {
            int taken = Mathf.Clamp(requestedAmount, 0, FoodAmount);
            FoodAmount -= taken;
            return taken;
        }

        public int HarvestWood(int requestedAmount)
        {
            int taken = Mathf.Clamp(requestedAmount, 0, WoodAmount);
            WoodAmount -= taken;
            return taken;
        }

        public int HarvestStone(int requestedAmount)
        {
            int taken = Mathf.Clamp(requestedAmount, 0, StoneAmount);
            StoneAmount -= taken;
            return taken;
        }

        public int HarvestOre(int requestedAmount)
        {
            int taken = Mathf.Clamp(requestedAmount, 0, OreAmount);
            OreAmount -= taken;
            return taken;
        }

        public int HarvestGrain(int requestedAmount)
        {
            int taken = Mathf.Clamp(requestedAmount, 0, GrainAmount);
            GrainAmount -= taken;
            return taken;
        }

        /// <summary>야생 식량이 고갈된 타일을 Max까지 서서히 되돌린다 (필수 20 "야생 식량 고갈·재생").</summary>
        public void RegenerateFood(int amount)
        {
            FoodAmount = Mathf.Min(MaxFoodAmount, FoodAmount + amount);
        }

        /// <summary>완공된 Farm 건물이 매일 곡물을 채워 넣을 때 쓴다. cap 없이 호출부에서 상한을 넘기지 않게 관리한다.</summary>
        public void AddGrain(int amount)
        {
            GrainAmount = Mathf.Max(0, GrainAmount + amount);
        }

        public void ReserveJob(int jobId)
        {
            ReservedJobId = jobId;
        }

        public void ClearReservation(int jobId)
        {
            if (ReservedJobId == jobId)
            {
                ReservedJobId = SimulationIds.None;
            }
        }

        private static bool GetDefaultWalkable(TileType terrainType)
        {
            switch (terrainType)
            {
                case TileType.Water:
                case TileType.River:
                case TileType.Mountain:
                    return false;
                default:
                    return true;
            }
        }

        private static int GetDefaultFood(TileType terrainType)
        {
            switch (terrainType)
            {
                case TileType.Plain:
                    return 6;
                case TileType.Forest:
                    return 8;
                case TileType.Coast:
                    return 5;
                case TileType.Shrub:
                    return 8;
                case TileType.Floodplain:
                    return 6;
                case TileType.Wetland:
                    return 5;
                case TileType.Hill:
                    return 2;
                default:
                    return 0;
            }
        }

        private static int GetDefaultWood(TileType terrainType)
        {
            switch (terrainType)
            {
                case TileType.Forest:
                    return 14;
                case TileType.Plain:
                    return 2;
                case TileType.Hill:
                    return 3;
                case TileType.Shrub:
                    return 4;
                default:
                    return 0;
            }
        }

        // 돌/광석은 지금 언덕(Hill)에서만 난다. 산(Mountain)이 자원 지형으로는 더 그럴듯하지만
        // 아직 통행 불가(IsWalkable=false)라서 아무도 그 타일에 서서 캘 수 없다 — 채굴 가능한
        // 지형이 생기기 전까지는 산에 자원을 심어봤자 아무도 못 캐는 죽은 데이터라 의도적으로 뺐다.
        private static int GetDefaultStone(TileType terrainType)
        {
            return terrainType == TileType.Hill ? 10 : 0;
        }

        private static int GetDefaultOre(TileType terrainType)
        {
            return terrainType == TileType.Hill ? 8 : 0;
        }
    }
}
