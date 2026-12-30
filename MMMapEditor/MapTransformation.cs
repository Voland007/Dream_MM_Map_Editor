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

namespace MMMapEditor
{
    internal enum MapTransformation
    {
        RotateClockwise90,
        Rotate180,
        RotateClockwise270,
        FlipVertically,
        FlipHorizontally
    }

    internal static class MapTransformationUtilities
    {
        public static Point TransformPoint(Point point, int gridSize, MapTransformation transformation)
        {
            ValidateGridPoint(point, gridSize);

            return transformation switch
            {
                MapTransformation.RotateClockwise90 => new Point(point.Y, gridSize - 1 - point.X),
                MapTransformation.Rotate180 => new Point(gridSize - 1 - point.X, gridSize - 1 - point.Y),
                MapTransformation.RotateClockwise270 => new Point(gridSize - 1 - point.Y, point.X),
                MapTransformation.FlipVertically => new Point(point.X, gridSize - 1 - point.Y),
                MapTransformation.FlipHorizontally => new Point(gridSize - 1 - point.X, point.Y),
                _ => throw new ArgumentOutOfRangeException(nameof(transformation))
            };
        }

        public static Directions<T> TransformDirections<T>(
            Directions<T> directions,
            MapTransformation transformation)
        {
            if (directions == null)
                throw new ArgumentNullException(nameof(directions));

            return transformation switch
            {
                MapTransformation.RotateClockwise90 => new Directions<T>(
                    directions.Left,
                    directions.Right,
                    directions.Bottom,
                    directions.Top),
                MapTransformation.Rotate180 => new Directions<T>(
                    directions.Bottom,
                    directions.Top,
                    directions.Right,
                    directions.Left),
                MapTransformation.RotateClockwise270 => new Directions<T>(
                    directions.Right,
                    directions.Left,
                    directions.Top,
                    directions.Bottom),
                MapTransformation.FlipVertically => new Directions<T>(
                    directions.Bottom,
                    directions.Top,
                    directions.Left,
                    directions.Right),
                MapTransformation.FlipHorizontally => new Directions<T>(
                    directions.Top,
                    directions.Bottom,
                    directions.Right,
                    directions.Left),
                _ => throw new ArgumentOutOfRangeException(nameof(transformation))
            };
        }

        public static Dictionary<Point, T> TransformCells<T>(
            IReadOnlyDictionary<Point, T> source,
            int gridSize,
            MapTransformation transformation,
            Func<T, T>? transformValue = null)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            var result = new Dictionary<Point, T>(source.Count);
            foreach (var entry in source)
            {
                Point transformedPoint = TransformPoint(entry.Key, gridSize, transformation);
                T transformedValue = transformValue == null
                    ? entry.Value
                    : transformValue(entry.Value);

                result.Add(transformedPoint, transformedValue);
            }

            return result;
        }

        private static void ValidateGridPoint(Point point, int gridSize)
        {
            if (gridSize <= 0)
                throw new ArgumentOutOfRangeException(nameof(gridSize));

            if (point.X < 0 || point.X >= gridSize || point.Y < 0 || point.Y >= gridSize)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(point),
                    point,
                    $"Cell coordinates must be in the range from 0 to {gridSize - 1}.");
            }
        }
    }
}
