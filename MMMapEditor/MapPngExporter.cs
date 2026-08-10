// Copyright (c) Voland007 2026. All rights reserved.
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program. If not, see <https://www.gnu.org/licenses/>.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

namespace MMMapEditor
{
    internal sealed class MapPngPlacement
    {
        public MapPngPlacement(string filePath, int column, int row)
        {
            FilePath = filePath;
            Column = column;
            Row = row;
        }

        public string FilePath { get; }
        public int Column { get; }
        public int Row { get; }
    }

    internal static class MapPngExporter
    {
        private const int MaximumBitmapDimension = 32767;
        private const long MaximumCanvasPixels = 200_000_000;

        public static Size CalculateCanvasSize(
            IReadOnlyCollection<MapPngPlacement> placements,
            Size mapPixelSize)
        {
            if (placements == null || placements.Count == 0)
                throw new InvalidOperationException("Добавьте хотя бы одну карту для экспорта.");

            if (mapPixelSize.Width <= 0 || mapPixelSize.Height <= 0)
                throw new ArgumentOutOfRangeException(nameof(mapPixelSize));

            if (placements.Any(placement => placement == null))
                throw new InvalidOperationException("В раскладке обнаружена пустая запись.");

            if (placements.Any(placement => placement.Column < 1 || placement.Row < 1))
            {
                throw new InvalidOperationException(
                    "Номера столбцов и строк должны начинаться с 1.");
            }

            int maximumColumn = placements.Max(placement => placement.Column);
            int maximumRow = placements.Max(placement => placement.Row);

            int width;
            int height;
            try
            {
                width = checked(maximumColumn * mapPixelSize.Width);
                height = checked(maximumRow * mapPixelSize.Height);
            }
            catch (OverflowException ex)
            {
                throw new InvalidOperationException("Заданная сетка слишком велика для PNG.", ex);
            }

            if (width > MaximumBitmapDimension || height > MaximumBitmapDimension ||
                (long)width * height > MaximumCanvasPixels)
            {
                throw new InvalidOperationException(
                    $"Итоговое изображение {width}×{height} px слишком велико. " +
                    "Уменьшите номера строк или столбцов.");
            }

            return new Size(width, height);
        }

        public static Size ExportToPng(
            IReadOnlyList<MapPngPlacement> placements,
            string outputPath,
            Size mapPixelSize,
            Func<string, Bitmap> renderMap,
            Action<int, int, string>? reportProgress = null)
        {
            if (placements == null)
                throw new ArgumentNullException(nameof(placements));
            if (renderMap == null)
                throw new ArgumentNullException(nameof(renderMap));

            ValidatePlacements(placements);

            if (string.IsNullOrWhiteSpace(outputPath))
                throw new InvalidOperationException("Укажите имя экспортируемого PNG-файла.");

            string fullOutputPath = Path.GetFullPath(outputPath.Trim());
            if (!string.Equals(Path.GetExtension(fullOutputPath), ".png", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Имя экспортируемого файла должно иметь расширение .PNG.");

            string? outputDirectory = Path.GetDirectoryName(fullOutputPath);
            if (string.IsNullOrWhiteSpace(outputDirectory))
                throw new InvalidOperationException("Не удалось определить папку для экспортируемого файла.");

            Size canvasSize = CalculateCanvasSize(placements, mapPixelSize);
            Directory.CreateDirectory(outputDirectory);

            using (var canvas = new Bitmap(
                canvasSize.Width,
                canvasSize.Height,
                PixelFormat.Format32bppArgb))
            using (Graphics graphics = Graphics.FromImage(canvas))
            {
                graphics.Clear(Color.Black);

                for (int index = 0; index < placements.Count; index++)
                {
                    MapPngPlacement placement = placements[index];
                    reportProgress?.Invoke(index + 1, placements.Count, placement.FilePath);

                    using Bitmap renderedMap = renderMap(placement.FilePath)
                        ?? throw new InvalidOperationException(
                            $"Не удалось отрисовать карту '{placement.FilePath}'.");

                    if (renderedMap.Size != mapPixelSize)
                    {
                        throw new InvalidOperationException(
                            $"Карта '{placement.FilePath}' отрисована в размере " +
                            $"{renderedMap.Width}×{renderedMap.Height} px вместо " +
                            $"{mapPixelSize.Width}×{mapPixelSize.Height} px.");
                    }

                    int x = (placement.Column - 1) * mapPixelSize.Width;
                    int y = (placement.Row - 1) * mapPixelSize.Height;
                    graphics.DrawImageUnscaled(renderedMap, x, y);
                }

                reportProgress?.Invoke(placements.Count, placements.Count, "Сохранение PNG");
                SaveCanvasAtomically(canvas, fullOutputPath, outputDirectory);
            }

            return canvasSize;
        }

        private static void SaveCanvasAtomically(
            Bitmap canvas,
            string outputPath,
            string outputDirectory)
        {
            string temporaryPath = Path.Combine(
                outputDirectory,
                $".{Path.GetFileName(outputPath)}.{Guid.NewGuid():N}.tmp");

            try
            {
                canvas.Save(temporaryPath, ImageFormat.Png);
                File.Move(temporaryPath, outputPath, overwrite: true);
            }
            finally
            {
                if (File.Exists(temporaryPath))
                    File.Delete(temporaryPath);
            }
        }

        private static void ValidatePlacements(IReadOnlyList<MapPngPlacement> placements)
        {
            if (placements.Count == 0)
                throw new InvalidOperationException("Добавьте хотя бы одну карту для экспорта.");

            var occupiedCells = new HashSet<(int Column, int Row)>();
            foreach (MapPngPlacement placement in placements)
            {
                if (placement == null)
                    throw new InvalidOperationException("В раскладке обнаружена пустая запись.");
                if (string.IsNullOrWhiteSpace(placement.FilePath))
                    throw new InvalidOperationException("Для каждой позиции выберите файл карты.");
                if (placement.Column < 1 || placement.Row < 1)
                    throw new InvalidOperationException("Номера столбцов и строк должны начинаться с 1.");
                if (!occupiedCells.Add((placement.Column, placement.Row)))
                {
                    throw new InvalidOperationException(
                        $"Позиция (столбец {placement.Column}, строка {placement.Row}) занята более чем одной картой.");
                }
                if (!File.Exists(placement.FilePath))
                    throw new FileNotFoundException("Файл карты не найден.", placement.FilePath);
            }
        }
    }
}
