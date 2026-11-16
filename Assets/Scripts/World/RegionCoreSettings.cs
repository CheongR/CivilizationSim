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

        // 해마다의 강수 — 장기 추세 없음, 가뭄 있음(사용자 결정). 평균 배율은 1로 맞춘다(RegionWeather)
        /// <summary>보통 해의 강수 배율이 흔들리는 폭(±).</summary>
        public double YearPrecipitationVariation = 0.15;
        /// <summary>가뭄이 아닌 해에 가뭄이 시작될 확률.</summary>
        public double DroughtChancePerYear = 0.07;
        public int DroughtYearsMin = 1;
        public int DroughtYearsMax = 3;
        /// <summary>가뭄 해의 강수 배율 범위. 한 번의 가뭄 동안은 같은 값이다.</summary>
        public double DroughtFactorMin = 0.35;
        public double DroughtFactorMax = 0.6;

        // 식생 — 원래 식생은 땅이 정하고 스스로 바뀌지 않는다. 사람과 심한 가뭄만 바꾸고, 바뀐 곳은 천천히 돌아간다
        /// <summary>사전 실행: 처음 물 상태의 영향이 빠지기까지 식생에 적지 않는 해.</summary>
        public int VegetationWarmupYears = 30;
        /// <summary>사전 실행: 원래 식생을 정할 평균을 내는 해.</summary>
        public int VegetationBaselineYears = 100;
        /// <summary>사전 실행: 원래 식생을 채운 뒤 가뭄 흔적이 쌓이는 해. 이 기간이 끝난 상태에서 게임이 시작한다.</summary>
        public int VegetationHistoryYears = 150;
        /// <summary>원래 식생은 주변 이 칸 수 안의 평균 수분으로 정한다(물길마다 생기는 칸 단위 줄무늬를 없앤다).</summary>
        public int VegetationSmoothRadius = 3;
        /// <summary>그 평균 연 토양 수분(mm)이 이 이상이면 원래 식생이 숲.</summary>
        public double ForestMinWaterMm = 108.0;
        /// <summary>이 이상이면 덤불.</summary>
        public double ShrubMinWaterMm = 96.0;
        /// <summary>이 이상이면 풀, 아래는 성긴 풀.</summary>
        public double GrassMinWaterMm = 50.0;
        /// <summary>가뭄 해(RegionWeather)에 연평균 토양 수분이 그 칸의 평소 × 이 비율보다 적으면 그 칸은 마른 해다. 마른 해에는 바뀐 식생이 돌아가지 않는다.</summary>
        public double DroughtDryRatio = 0.7;
        /// <summary>주변 평균 수분이 그 식생의 기준 × (1 + 이 비율)보다 적은 가장자리 땅만 가뭄에 마른다.</summary>
        public double DroughtMarginRatio = 0.02;
        /// <summary>가장자리 땅에 마른 해가 이만큼 이어지면 숲 → 덤불, 덤불 → 풀로 한 단계 내려간다.</summary>
        public int DroughtStressYears = 2;
        /// <summary>맨땅 → 풀까지 걸리는 해.</summary>
        public double RecoverBareYears = 2.0;
        /// <summary>풀 → 덤불.</summary>
        public double RecoverGrassYears = 8.0;
        /// <summary>덤불 → 숲.</summary>
        public double RecoverShrubYears = 25.0;
        /// <summary>맨땅 → 습지 풀.</summary>
        public double RecoverMarshYears = 3.0;

        // 식생이 내는 것 — 표 순서는 RegionVegetationType(물·맨땅·성긴 풀·풀·덤불·숲·습지). 단위는 임시(타일·계절당 양)
        public double[] PlantFoodByType = { 0.0, 0.0, 0.3, 1.0, 4.0, 2.0, 2.0 };
        public double[] ForageByType = { 0.0, 0.5, 1.0, 4.0, 2.0, 1.0, 3.0 };
        public double[] WoodByType = { 0.0, 0.0, 0.0, 0.0, 3.0, 10.0, 0.0 };
        /// <summary>계절 순서(봄·여름·가을·겨울). 식물성 식량은 게임의 열매 재생량(WildFoodConfig)과 같은 모양.</summary>
        public double[] PlantFoodBySeason = { 1.0, 2.0, 2.0, 0.0 };
        public double[] ForageBySeason = { 2.0, 2.0, 1.0, 0.5 };
        /// <summary>그 계절 토양 수분이 평소의 몇 배까지 수확을 늘리는가. 평소보다 마르면 그 비율만큼 준다.</summary>
        public double YieldMoistureCap = 1.2;

        // 구역별 풍부도 (RegionZones) — 식량·나무를 세는 단위
        /// <summary>구역 한 변의 칸 수.</summary>
        public int ZoneSize = 8;
        /// <summary>식물성 식량(PlantFood, 타일·계절당 양) 1이 게임의 식량 몇 단위인가. 사람 한 명이 하루에 식량 1을 먹는다.</summary>
        public double ZoneFoodScale = 0.2;
        /// <summary>사람이 열매 달린 칸에서 한 번에 거두는 양(게임의 식량 단위). 구역의 양 ÷ 이 값만큼 열매 달린 칸이 보인다.</summary>
        public int ZoneFoodPortion = 6;
        /// <summary>구역 안의 칸 가운데 열매가 달릴 수 있는 자리의 비율.</summary>
        public double ZonePatchDensity = 0.25;
        /// <summary>거두지 않은 식량이 한 계절 뒤에 남는 비율. 낮을수록 빨리 상해서 겨울에 먹을 것이 일찍 떨어진다.</summary>
        public double ZoneFoodKeepPerSeason = 0.35;

        // 동물 개체 수 (RegionFauna) — 구역마다 초식동물(사슴)과 포식자(늑대)의 수. 영양 단계: 풀 → 초식 → 육식
        /// <summary>겨울에 초식동물이 먹을 것(식생 종류별). 풀밭의 풀은 마르고 숲·덤불의 가지와 나무껍질이 남는다 — 이 차이가 계절 이동을 만든다. ForageBySeason의 겨울 값이 곱해진다.</summary>
        public double[] ForageWinterByType = { 0.0, 0.2, 0.3, 1.0, 3.0, 3.0, 2.0 };
        /// <summary>겨울인 계절 번호(봄 0).</summary>
        public int WinterSeasonIndex = 3;
        /// <summary>영양 단계 효율: 풀이 낸 양 가운데 초식동물의 몸이 되는 비율, 초식동물 가운데 포식자의 몸이 되는 비율.</summary>
        public double TrophicEfficiency = 0.1;
        /// <summary>초식동물 한 마리가 한 계절을 나는 데 드는 양(풀 × 영양 단계 효율의 단위). 클수록 같은 풀에서 사는 수가 준다.</summary>
        public double HerbivoreNeedPerSeason = 110.0;
        /// <summary>봄 한 철 동안 초식동물이 늘어나는 비율(먹을 것이 넉넉할 때).</summary>
        public double HerbivoreBirthRate = 0.6;
        /// <summary>먹을 것보다 많은 초식동물 가운데 한 계절에 굶어 죽는 비율.</summary>
        public double HerbivoreStarveRate = 0.5;
        /// <summary>초식동물이 한 계절에 먹을 것이 많은 이웃 구역으로 옮겨 가는 정도. 0이면 옮기지 않는다.</summary>
        public double HerbivoreMobility = 1.5;
        /// <summary>포식자 한 마리가 살려면 그 구역에 있어야 하는 초식동물 수. 영양 단계 효율 0.1이면 10마리쯤이고, 지역의 초식동물이 수십 마리라서 효율 그대로 잡았다.</summary>
        public double PredatorNeedHerbivores = 10.0;
        /// <summary>포식자 한 마리가 한 계절에 잡는 초식동물 수(먹이가 넉넉할 때).</summary>
        public double PredatorKillsPerSeason = 1.0;
        /// <summary>구역의 초식동물이 이 수일 때 포식자가 잡는 수가 절반으로 준다(먹이가 드물면 덜 잡는다).</summary>
        public double PredatorPreyHalf = 0.02;
        /// <summary>봄 한 철 동안 포식자가 늘어나는 비율.</summary>
        public double PredatorBirthRate = 0.4;
        /// <summary>먹이보다 많은 포식자 가운데 한 계절에 굶어 죽는 비율.</summary>
        public double PredatorStarveRate = 0.3;
        /// <summary>포식자가 한 계절에 먹이가 많은 이웃 구역으로 옮겨 가는 정도.</summary>
        public double PredatorMobility = 2.5;
        /// <summary>지역 밖에서 들어오는 동물: 지도 가장자리 구역에 한 계절마다 그 구역 상한의 이 비율만큼 들어온다(상한까지). 사냥으로 사라진 땅에 다시 돌아오는 길.</summary>
        public double FaunaEdgeInflow = 0.05;
        /// <summary>지역 한 곳에서 한 종의 수가 넘지 않는 상한. 평소의 수는 풀이 정하고(HerbivoreNeedPerSeason) 이 값은 봄에 불어나는 수를 막는다. 넘으면 모든 구역에서 같은 비율로 줄인다.</summary>
        public double FaunaMaxPerSpecies = 120.0;
        /// <summary>무리의 터: 초식동물이 모여 사는 곳의 수. 지역의 사슴이 이 수만큼의 무리로 나뉜다. 0이면 풀의 양대로 지도 전체에 고르게 퍼진다.</summary>
        public int FaunaGroundCount = 12;
        /// <summary>무리의 터끼리 떨어지는 거리(구역 수). 6이면 48칸.</summary>
        public double FaunaGroundSpacingZones = 6.0;
        /// <summary>무리의 터 하나의 크기(구역 수, 가운데에서 이만큼 떨어지면 상한이 약 60%로 준다).</summary>
        public double FaunaGroundRadiusZones = 1.5;
        /// <summary>무리의 터 밖 구역의 상한(터 가운데를 1로 본 비율). 0이면 터 밖에는 살지 않는다 — 사냥으로 비운 터에 둘레에서 돌아오는 속도를 정한다.</summary>
        public double FaunaGroundOutside = 0.03;
        /// <summary>무리의 터를 고를 때 "둘레의 풀"을 재는 범위(구역 수). 2면 구역 5×5개(40×40칸).</summary>
        public int FaunaGroundSurveyZones = 2;
        /// <summary>사전 실행: 동물 수가 자리 잡게 미리 돌리는 해.</summary>
        public int FaunaSettleYears = 40;

        /// <summary>값을 복사한다(검증에서 한 값만 바꿔 돌릴 때). 배열은 공유한다.</summary>
        public RegionCoreSettings Clone()
        {
            return (RegionCoreSettings)MemberwiseClone();
        }
    }
}
