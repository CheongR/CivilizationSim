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
        public int WoodAmount;
        public int StoneAmount;
        public int OreAmount;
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
            WoodAmount = GetDefaultWood(terrainType);
            StoneAmount = GetDefaultStone(terrainType);
            OreAmount = GetDefaultOre(terrainType);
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
