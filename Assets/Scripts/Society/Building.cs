using System;
using System.Collections.Generic;
using UnityEngine;

namespace CivilizationSim.Society
{
    /// <summary>
    /// 건물 하나. 부품(기초/골조/벽/지붕)마다 재료를 따로 들고 있어서, 나중에 재료 종류가
    /// 늘어나면 플레이어가 부품별로 다른 재료를 고르게 할 수 있다 — 지금은 재료가 Wood
    /// 하나뿐이라 4개 부품이 전부 Wood로 고정된다.
    ///
    /// 비용/공사량/내구도/화재저항은 저장해두지 않고, 부품 4개의 재료 스탯을 그때그때
    /// 합치거나 평균 내서 계산한다 — 나중에 재료 종류가 늘어 부품 조합이 바뀌어도
    /// 이 계산 로직만 그대로 다시 쓰면 된다.
    ///
    /// <see cref="Position"/>은 건물이 차지하는 타일 사각형의 왼쪽 아래(좌하단) 모서리다.
    /// 크기(<see cref="Size"/>)는 용도(BuildingType)마다 고정값 — 지금은 거주지/창고가
    /// 1x1, 작업장이 2x2다(2026-09-22 확정). 비용/공사량은 재료 스탯에 차지하는 타일 수를
    /// 곱해서 늘어나고, 내구도/화재저항은 "단위 면적당" 값이라 크기와 무관하다.
    /// </summary>
    [Serializable]
    public class Building
    {
        public int Id;
        public BuildingType Type;
        public int TribeId;
        public Vector2Int Position;
        public bool IsComplete;
        /// <summary>부족이 터를 옮기며 두고 간 건물. 어느 부족의 것도 아니고(TribeId 없음) 옛 터에 남아 보인다.</summary>
        public bool Abandoned;

        public BuildingMaterial FoundationMaterial;
        public BuildingMaterial FrameMaterial;
        public BuildingMaterial WallMaterial;
        public BuildingMaterial RoofMaterial;

        public Building(int id, BuildingType type, int tribeId, Vector2Int position)
        {
            Id = id;
            Type = type;
            TribeId = tribeId;
            Position = position;
            IsComplete = false;

            // 지금은 재료가 Wood 하나뿐이라 전부 고정 배정. 재료가 늘어나면 생성자에
            // 파라미터를 추가하거나, 배치 UI에서 부품별로 값을 받아 넘기도록 바꾸면 된다.
            FoundationMaterial = BuildingMaterial.Wood;
            FrameMaterial = BuildingMaterial.Wood;
            WallMaterial = BuildingMaterial.Wood;
            RoofMaterial = BuildingMaterial.Wood;
        }

        public Vector2Int Size => GetFootprint(Type);
        private int TileCount => Size.x * Size.y;

        public int WoodCost => SumParts(stats => stats.WoodCost) * TileCount;
        public int StoneCost => SumParts(stats => stats.StoneCost) * TileCount;
        public int WorkRequired => Mathf.Max(1, SumParts(stats => stats.BuildWork) * TileCount);
        public int Durability => AverageParts(stats => stats.Durability);
        public int FireResistance => AverageParts(stats => stats.FireResistance);

        /// <summary>
        /// 용도별 차지 타일 크기(가로 x 세로). 임시 밸런스 값 — 바꿀 곳은 여기 하나뿐이다.
        /// 지금은 작업장만 2x2이고 나머지는 1x1이다.
        /// </summary>
        public static Vector2Int GetFootprint(BuildingType type)
        {
            switch (type)
            {
                case BuildingType.Workshop:
                    return new Vector2Int(2, 2);
                default:
                    return new Vector2Int(1, 1);
            }
        }

        /// <summary>Position(좌하단)을 기준으로 이 건물이 차지하는 모든 타일 좌표.</summary>
        public IEnumerable<Vector2Int> GetOccupiedTiles()
        {
            Vector2Int size = Size;

            for (int dx = 0; dx < size.x; dx++)
            {
                for (int dy = 0; dy < size.y; dy++)
                {
                    yield return new Vector2Int(Position.x + dx, Position.y + dy);
                }
            }
        }

        private int SumParts(Func<BuildingMaterialStats, int> selector)
        {
            return selector(BuildingMaterialCatalog.GetStats(FoundationMaterial))
                + selector(BuildingMaterialCatalog.GetStats(FrameMaterial))
                + selector(BuildingMaterialCatalog.GetStats(WallMaterial))
                + selector(BuildingMaterialCatalog.GetStats(RoofMaterial));
        }

        private int AverageParts(Func<BuildingMaterialStats, int> selector)
        {
            return SumParts(selector) / 4;
        }
    }
}
