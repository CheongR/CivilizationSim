using System;

namespace CivilizationSim.World
{
    /// <summary>
    /// 지역 코어 수치 (Docs/Design/GameIntent.md 6장). ⚠ 전부 임시값.
    /// 코어가 Unity 없이 돌아야 해서 일반 클래스로 두고, 에셋은 RegionCoreConfig가 이 값을 담는다.
    /// 물의 단위는 mm(타일 위에 고른 깊이)이다.
    /// </summary>
    [Serializable]
    public class RegionCoreSettings
    {
        // 지형
        public double TileSizeMeters = 100.0;
        public double ReliefMeters = 350.0;
        /// <summary>1보다 크면 낮은 땅이 평평해져 범람원이 넓어진다.</summary>
        public double ReliefExponent = 2.2;
        public double TiltMeters = 120.0;
        public double NoiseScale = 4.0;
        public int NoiseOctaves = 5;
        public double NoisePersistence = 0.5;
        /// <summary>웅덩이를 메운 뒤 흐름 방향이 끊기지 않게 칸마다 더하는 높이(m).</summary>
        public double FillEpsilon = 0.001;
        /// <summary>물이 땅을 깎는 과정을 반복하는 횟수.</summary>
        public int ErosionIterations = 30;
        /// <summary>깎는 세기. 모이는 물이 많을수록 곱으로 커진다.</summary>
        public double ErosionStrength = 0.02;
        public double ErosionAreaExponent = 0.5;
        /// <summary>강 기준 면적의 강에서 범람원 띠의 높이(m). 큰 강일수록 넓어진다.</summary>
        public double FloodplainBandMeters = 8.0;
        public double FloodplainBandExponent = 0.4;
        /// <summary>범람원 띠 안의 높이를 이 비율로 줄인다.</summary>
        public double FloodplainCompress = 0.05;

        // 호수와 습지 — 지형이 만드는 분지. 물은 물 수지가 채운다
        public int LakeCount = 3;
        public int LakeRadiusMin = 8;
        public int LakeRadiusMax = 16;
        public double LakeDepthMeters = 3.0;
        /// <summary>호수 자리 바닥보다 이만큼(m) 넘게 높은 땅은 깎지 않는다.</summary>
        public double LakeRimMeters = 6.0;
        public int WetlandPatchCount = 14;
        public int WetlandRadiusMin = 4;
        public int WetlandRadiusMax = 10;
        public double WetlandDepthMeters = 0.6;
        public double WetlandRimMeters = 1.5;
        /// <summary>강에서 이 높이(m) 안의 낮은 땅에만 습지 분지를 만든다.</summary>
        public double WetlandMaxHandMeters = 2.0;

        // 강
        /// <summary>이 수(타일)만큼의 땅에서 물이 모이면 강이다.</summary>
        public int RiverMinAreaTiles = 600;

        // 토양
        public double SoilCapacityFlatMm = 300.0;
        public double SoilCapacitySteepMm = 80.0;
        /// <summary>이 경사(m/m) 이상이면 토양 용량이 SoilCapacitySteepMm이다.</summary>
        public double SteepSlope = 0.15;

        // 물 수지(계절 단위)
        public double LapseCelsiusPerKm = 6.5;
        /// <summary>기온 1도당 계절 증발 가능량(mm).</summary>
        public double PetMmPerDegree = 16.0;
        /// <summary>기온 1도당 계절 눈 녹는 양(mm).</summary>
        public double MeltMmPerDegree = 45.0;
        /// <summary>계절마다 토양에서 지하수로 빠지는 비율(토양이 찰수록 커진다).</summary>
        public double DrainRate = 0.25;
        /// <summary>계절마다 지하수에서 강으로 나가는 비율.</summary>
        public double BaseflowRate = 0.25;
        /// <summary>위에서 흘러온 물 가운데 메마른 땅이 머금는 비율.</summary>
        public double RunOnFraction = 0.6;
        /// <summary>내린 물 가운데 땅에 스미지 못하고 바로 흐르는 비율(평지). 건조한 땅의 소나기 물길을 만든다.</summary>
        public double QuickRunoffFlat = 0.05;
        /// <summary>같은 비율(가파른 땅).</summary>
        public double QuickRunoffSteep = 0.3;

        // 범람
        public double SecondsPerSeason = 7776000.0;
        /// <summary>계절 평균 유량에 곱해 큰물 때의 유량을 낸다.</summary>
        public double PeakFactor = 12.0;
        /// <summary>수위(m) = 계수 × 유량(m³/s)^지수.</summary>
        public double StageCoefficient = 0.3;
        public double StageExponent = 0.4;
        /// <summary>유역 면적 1타일당 계절 유출이 이 양(mm)일 때 강이 둑까지 찬다. 이 위로 올라간 수위만 넘친다.</summary>
        public double BankfullRunoffMm = 180.0;
        /// <summary>수위가 HAND를 넘은 깊이 가운데 실제로 땅에 올라오는 비율.</summary>
        public double FloodFillFraction = 0.3;
        /// <summary>한 강 칸의 유량에서 범람으로 빠질 수 있는 최대 비율.</summary>
        public double FloodMaxDrawFraction = 0.4;
        /// <summary>강에서 이 높이(m)를 넘는 땅은 범람 대상에서 뺀다(계산 절약).</summary>
        public double MaxFloodHandMeters = 12.0;
        public double MaxPondDepthMm = 4000.0;
        public double SedimentPerFloodMm = 1.0;
        public double MaxSedimentMm = 1000.0;

        // 땅 분류(디버그 지도·검증용)
        /// <summary>물이 이만큼(mm) 고여 있으면 습지 조건이다.</summary>
        public double WetlandPondMm = 50.0;
        /// <summary>분지 깊이(mm)가 이 이상이고 평균 고인 물이 LakeMinMeanPondMm 이상이면 호수다.</summary>
        public double LakeMinDepthMm = 1000.0;
        public double LakeMinMeanPondMm = 500.0;
        /// <summary>전체 계절 가운데 이 비율 이상 물이 고여 있으면 습지다.</summary>
        public double WetlandFrequency = 0.5;
        /// <summary>전체 계절 가운데 이 비율 이상 잠기면 범람원이다.</summary>
        public double FloodplainFrequency = 0.05;
        public double HillHandMeters = 20.0;
    }
}
