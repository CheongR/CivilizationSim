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
        public int OwnerTribeId;
        public int BuildingId;
        public int ReservedJobId;

        public bool HasOwner => SimulationIds.IsAssigned(OwnerTribeId);
        public bool HasBuilding => SimulationIds.IsAssigned(BuildingId);
        public bool HasReservedJob => SimulationIds.IsAssigned(ReservedJobId);
        public bool HasFood => FoodAmount > 0;
        public bool HasWood => WoodAmount > 0;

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
    }
}
