using System.IO;
using UnityEngine;
using SweetSpot.ViewEditor;

namespace SweetSpot.View.Tests.Support
{
    /// <summary>Testler için: Resources/Art altındaki kesilmiş PNG'leri diskten okur (içe aktarma ayarlarından bağımsız, piksel piksel).</summary>
    public static class ArtFiles
    {
        public const string Root = "Assets/SweetSpot/View/Resources/Art";

        public static string PathOf(string relative)
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", Root, relative));
        }

        public static bool Exists(string relative)
        {
            return File.Exists(PathOf(relative));
        }

        public static Raster Load(string relative)
        {
            return ArtSlicer.Load(PathOf(relative));
        }

        public static string ReadText(string relative)
        {
            return File.ReadAllText(PathOf(relative));
        }

        public static Color32 Pixel(Raster r, int x, int y)
        {
            int i = r.Index(x, y);
            return new Color32(r.Data[i], r.Data[i + 1], r.Data[i + 2], r.Data[i + 3]);
        }

        /// <summary>Alfa >= 128 piksellerinin oranı (sprite'ın kapladığı alan): beş renk taşının siluetleri farklı mı diye bakılır.</summary>
        public static float Coverage(Raster r)
        {
            int count = 0;
            int total = r.Width * r.Height;
            for (int i = 0; i < total; i++)
            {
                if (r.Data[i * 4 + 3] >= 128) count++;
            }

            return count / (float)total;
        }

        /// <summary>Alfa >= 128 piksellerinin sınır kutusu.</summary>
        public static RectInt OpaqueBox(Raster r)
        {
            int minX = int.MaxValue;
            int minY = int.MaxValue;
            int maxX = -1;
            int maxY = -1;
            for (int y = 0; y < r.Height; y++)
            {
                for (int x = 0; x < r.Width; x++)
                {
                    if (r.Data[r.Index(x, y) + 3] < 128) continue;
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }

            return maxX < 0 ? new RectInt(0, 0, 0, 0) : new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }
    }
}
