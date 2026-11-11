using System;
using System.IO;
using UnityEngine;

namespace CivilizationSim.World
{
    /// <summary>
    /// 지역 코어의 디버그 지도 (GameIntent.md 7장 1단계 기준 4·5). 코어와 달리 PNG를 만드느라 Unity를 쓴다. 게임 화면에는 연결하지 않는다.
    /// 음영으로 높낮이를 보이고 강은 흐르는 물이 많을수록 굵게 그린다. 물이 거의 안 흐르면 마른 물길(모래색)이다.
    /// 땅 지도: 평균 토양 수분(메마름 황토 → 젖음 초록)에 높은 땅은 밝은 회색이 섞인다. 노랑 = 범람원, 청록 = 습지, 짙은 파랑 = 호수.
    /// 계절 지도: 그 계절의 토양 수분, 밝은 파랑 = 그 계절에 잠긴 땅, 청록 = 고인 물, 짙은 파랑 = 호수.
    /// 식생 지도: 성긴 풀(모래색) → 풀(연두) → 덤불(초록) → 숲(짙은 초록), 청록 = 습지. 돌아가는 중인 칸은 주황(가뭄)·자홍(사람)으로 물든다.
    /// </summary>
    public static class RegionDebugView
    {
        private static readonly Color RiverColor = new Color32(36, 88, 200, 255);
        private static readonly Color LakeColor = new Color32(26, 66, 160, 255);
        private static readonly Color WetlandColor = new Color32(24, 140, 130, 255);
        private static readonly Color FloodplainColor = new Color32(240, 214, 110, 255);
        private static readonly Color FloodNowColor = new Color32(70, 165, 245, 255);
        private static readonly Color HighColor = new Color32(232, 226, 214, 255);
        private static readonly Color DryChannelColor = new Color32(214, 196, 150, 255);
        private static readonly Color DryColor = new Color32(205, 182, 122, 255);
        private static readonly Color MoistColor = new Color32(52, 128, 66, 255);

        /// <summary>땅 지도. scale배로 키운 픽셀을 돌려준다(가로·세로 = 지도 크기 × scale).</summary>
        public static Color32[] RenderLandClasses(RegionTerrain terrain, RegionHydrology hydrology, RegionCoreSettings settings, int scale)
        {
            Color[] tiles = new Color[terrain.TileCount];
            double lowest = double.MaxValue;
            double highest = double.MinValue;

            for (int i = 0; i < tiles.Length; i++)
            {
                lowest = Math.Min(lowest, terrain.Elevation[i]);
                highest = Math.Max(highest, terrain.Elevation[i]);
            }

            double[] flow = new double[tiles.Length];

            for (int i = 0; i < tiles.Length; i++)
            {
                flow[i] = hydrology.MeanDischarge(i);
                float height = (float)((terrain.Elevation[i] - lowest) / Math.Max(1.0, highest - lowest));
                Color color = Color.Lerp(DryColor, MoistColor, Mathf.Clamp01((float)hydrology.MeanSoilFullness(i) * 1.6f));
                color = Color.Lerp(color, HighColor, Mathf.Clamp01((height - 0.55f) / 0.45f));
                RegionLandClass landClass = RegionLand.Classify(i, terrain, hydrology, settings);

                if (landClass == RegionLandClass.Floodplain)
                {
                    color = FloodplainColor;
                }
                else if (landClass == RegionLandClass.Wetland)
                {
                    color = WetlandColor;
                }
                else if (landClass == RegionLandClass.Lake)
                {
                    color = LakeColor;
                    flow[i] = -1.0; // 호수 안에는 강을 그리지 않는다
                }

                tiles[i] = color;
            }

            return Finish(terrain, settings, tiles, flow, scale);
        }

        /// <summary>계절 지도. 방금 돌린 계절의 물 상태를 그린다.</summary>
        public static Color32[] RenderSeason(RegionTerrain terrain, RegionHydrology hydrology, RegionCoreSettings settings, int scale)
        {
            Color[] tiles = new Color[terrain.TileCount];
            double[] flow = (double[])hydrology.Discharge.Clone();

            for (int i = 0; i < tiles.Length; i++)
            {
                float fullness = Mathf.Clamp01((float)(hydrology.Soil[i] / hydrology.SoilCapacity[i]));
                Color color = hydrology.FloodDepth[i] > 0.0 ? FloodNowColor : Color.Lerp(DryColor, MoistColor, fullness);

                if (hydrology.PondCapacity(i) >= settings.LakeMinDepthMm && hydrology.Pond[i] >= settings.LakeMinMeanPondMm)
                {
                    color = LakeColor;
                    flow[i] = -1.0;
                }
                else if (!terrain.IsRiver[i] && hydrology.Pond[i] >= settings.WetlandPondMm)
                {
                    color = WetlandColor;
                }

                tiles[i] = color;
            }

            return Finish(terrain, settings, tiles, flow, scale);
        }

        private static readonly Color[] VegetationColors =
        {
            new Color32(26, 66, 160, 255),   // 물
            new Color32(150, 128, 104, 255), // 맨땅
            new Color32(218, 202, 148, 255), // 성긴 풀
            new Color32(172, 198, 98, 255),  // 풀
            new Color32(108, 150, 68, 255),  // 덤불
            new Color32(34, 92, 46, 255),    // 숲
            new Color32(24, 140, 130, 255),  // 습지
        };
        private static readonly Color DroughtScarColor = new Color32(214, 120, 40, 255);
        private static readonly Color HumanScarColor = new Color32(210, 50, 110, 255);

        /// <summary>
        /// 식생 지도 (GameIntent.md 7장 2단계). potential이면 땅이 정한 원래 식생, 아니면 지금 식생.
        /// 지금 식생에서 원래대로 돌아가는 중인 칸은 까닭에 따라 물든다: 주황 = 가뭄, 자홍 = 사람.
        /// </summary>
        public static Color32[] RenderVegetation(RegionSimulation simulation, bool potential, int scale)
        {
            RegionTerrain terrain = simulation.Terrain;
            RegionVegetation vegetation = simulation.Vegetation;
            Color[] tiles = new Color[terrain.TileCount];
            double[] flow = new double[tiles.Length];

            for (int i = 0; i < tiles.Length; i++)
            {
                RegionVegetationType type = potential ? vegetation.Potential[i] : vegetation.Current(i);
                Color color = VegetationColors[(int)type];

                if (!potential && vegetation.IsRecovering(i))
                {
                    color = Color.Lerp(color, vegetation.Cause[i] == RegionVegetationCause.Human ? HumanScarColor : DroughtScarColor, 0.45f);
                }

                flow[i] = type == RegionVegetationType.Water && !terrain.IsRiver[i] ? -1.0 : simulation.Hydrology.MeanDischarge(i);
                tiles[i] = color;
            }

            return Finish(terrain, simulation.Settings, tiles, flow, scale);
        }

        /// <summary>같은 크기(픽셀)의 지도들을 가로로 이어 PNG로 저장한다. 지도 사이에 흰 줄이 들어간다.</summary>
        public static void SaveSideBySide(string path, int mapPixels, params Color32[][] maps)
        {
            const int gap = 8;
            int totalWidth = mapPixels * maps.Length + gap * (maps.Length - 1);
            Texture2D texture = new Texture2D(totalWidth, mapPixels, TextureFormat.RGBA32, false);
            Color32[] output = new Color32[totalWidth * mapPixels];

            for (int p = 0; p < output.Length; p++)
            {
                output[p] = new Color32(255, 255, 255, 255);
            }

            for (int m = 0; m < maps.Length; m++)
            {
                int offset = m * (mapPixels + gap);

                for (int y = 0; y < mapPixels; y++)
                {
                    Array.Copy(maps[m], y * mapPixels, output, y * totalWidth + offset, mapPixels);
                }
            }

            texture.SetPixels32(output);
            texture.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
        }

        /// <summary>색에 음영을 입히고, 크기를 키운 뒤, 흐르는 물이 많을수록 굵은 강을 그린다.</summary>
        private static Color32[] Finish(RegionTerrain terrain, RegionCoreSettings settings, Color[] tiles, double[] flow, int scale)
        {
            int width = terrain.Width;
            int height = terrain.Height;
            int pixelWidth = width * scale;
            Color32[] pixels = new Color32[pixelWidth * height * scale];

            for (int y = 0; y < height * scale; y++)
            {
                for (int x = 0; x < pixelWidth; x++)
                {
                    int tile = (y / scale) * width + x / scale;
                    float shade = Hillshade(terrain, settings, x / scale, y / scale);
                    Color color = tiles[tile] * shade;
                    color.a = 1f;
                    pixels[y * pixelWidth + x] = color;
                }
            }

            for (int i = 0; i < terrain.TileCount; i++)
            {
                if (terrain.IsRiver[i] && flow[i] >= 0.0)
                {
                    // 물이 거의 없으면 마른 물길, 많을수록 굵은 강
                    double runoff = flow[i] / terrain.Accumulation[i];
                    double size = Math.Log(Math.Max(1.0, flow[i] / (terrain.RiverThreshold * 30.0)), 2.0);
                    int radius = Mathf.Clamp(Mathf.RoundToInt((float)size * 0.5f), 0, 3);
                    Color32 color = runoff < 5.0 ? DryChannelColor : RiverColor;
                    DrawDot(pixels, pixelWidth, height * scale, i % width * scale + scale / 2, i / width * scale + scale / 2, radius + scale / 3, color);
                }
            }

            return pixels;
        }

        private static void DrawDot(Color32[] pixels, int width, int height, int cx, int cy, int radius, Color32 color)
        {
            for (int y = Math.Max(0, cy - radius); y <= Math.Min(height - 1, cy + radius); y++)
            {
                for (int x = Math.Max(0, cx - radius); x <= Math.Min(width - 1, cx + radius); x++)
                {
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= radius * radius)
                    {
                        pixels[y * width + x] = color;
                    }
                }
            }
        }

        /// <summary>북서쪽에서 빛을 비춘 밝기. 경사 방향을 과장해 얕은 기복도 보이게 한다.</summary>
        private static float Hillshade(RegionTerrain terrain, RegionCoreSettings settings, int x, int y)
        {
            int left = Math.Max(0, x - 1);
            int right = Math.Min(terrain.Width - 1, x + 1);
            int down = Math.Max(0, y - 1);
            int up = Math.Min(terrain.Height - 1, y + 1);
            float dx = (float)(terrain.Elevation[y * terrain.Width + right] - terrain.Elevation[y * terrain.Width + left]);
            float dy = (float)(terrain.Elevation[up * terrain.Width + x] - terrain.Elevation[down * terrain.Width + x]);
            const float exaggeration = 6f;
            float step = (float)settings.TileSizeMeters * 2f;
            Vector3 normal = new Vector3(-dx * exaggeration / step, -dy * exaggeration / step, 1f).normalized;
            Vector3 light = new Vector3(-0.6f, 0.6f, 0.53f).normalized;
            return Mathf.Lerp(0.55f, 1.2f, Mathf.Clamp01(Vector3.Dot(normal, light)));
        }
    }
}
