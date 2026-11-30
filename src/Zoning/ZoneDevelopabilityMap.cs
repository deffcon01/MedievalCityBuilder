using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace MedievalCityBuilder.Zoning
{
    /// <summary>
    /// Result of zone developability analysis.
    /// For every cell it reports IsPainted, HasValidSize (from ZoneRegionAnalyzer),
    /// HasRoadAccess, and IsDevelopable (painted AND valid size AND road access).
    /// Also exposes DevelopableCellCount, GetDevelopableCells() (row-major ZoneCell list),
    /// and Get(x, z) with parameter name "coordinates" for out-of-range input.
    /// 
    /// This map is a SNAPSHOT: callers must analyze again after the grid or the roads change.
    /// Task 005 will add terrain suitability as one more condition, so keep each
    /// condition as a separate flag.
    /// </summary>
    public sealed class ZoneDevelopabilityMap
    {
        private readonly ZoneGrid _grid;
        private readonly bool[] _isPainted;
        private readonly bool[] _hasValidSize;
        private readonly bool[] _hasRoadAccess;
        private readonly bool[] _isDevelopable;
        private readonly List<ZoneCell> _developableCells;

        /// <summary>
        /// Creates a zone developability map from analysis data.
        /// </summary>
        internal ZoneDevelopabilityMap(
            ZoneGrid grid,
            bool[] isPainted,
            bool[] hasValidSize,
            bool[] hasRoadAccess,
            bool[] isDevelopable,
            List<ZoneCell> developableCells)
        {
            _grid = grid;
            _isPainted = isPainted;
            _hasValidSize = hasValidSize;
            _hasRoadAccess = hasRoadAccess;
            _isDevelopable = isDevelopable;
            _developableCells = developableCells;
        }

        /// <summary>
        /// Total number of cells that are developable (painted, valid size, and road access).
        /// </summary>
        public int DevelopableCellCount => _developableCells.Count;

        /// <summary>
        /// Returns true if the cell at the given coordinates is painted (non-None zone).
        /// </summary>
        /// <param name="x">Grid X coordinate.</param>
        /// <param name="z">Grid Z coordinate.</param>
        /// <returns>True if cell is painted.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Coordinates are out of grid bounds (parameter name: "coordinates").</exception>
        public bool IsPainted(int x, int z)
        {
            ValidateCoordinates(x, z);
            return _isPainted[z * _grid.CellsX + x];
        }

        /// <summary>
        /// Returns true if the cell at the given coordinates is part of a valid (not undersized) region.
        /// Returns false for empty cells and cells in undersized regions.
        /// </summary>
        /// <param name="x">Grid X coordinate.</param>
        /// <param name="z">Grid Z coordinate.</param>
        /// <returns>True if cell has valid size.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Coordinates are out of grid bounds (parameter name: "coordinates").</exception>
        public bool HasValidSize(int x, int z)
        {
            ValidateCoordinates(x, z);
            return _hasValidSize[z * _grid.CellsX + x];
        }

        /// <summary>
        /// Returns true if the cell at the given coordinates has road access
        /// (within maximum distance of a road segment for its zone type).
        /// Returns false for empty cells.
        /// </summary>
        /// <param name="x">Grid X coordinate.</param>
        /// <param name="z">Grid Z coordinate.</param>
        /// <returns>True if cell has road access.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Coordinates are out of grid bounds (parameter name: "coordinates").</exception>
        public bool HasRoadAccess(int x, int z)
        {
            ValidateCoordinates(x, z);
            return _hasRoadAccess[z * _grid.CellsX + x];
        }

        /// <summary>
        /// Returns true if the cell at the given coordinates is developable
        /// (painted AND valid size AND road access).
        /// </summary>
        /// <param name="x">Grid X coordinate.</param>
        /// <param name="z">Grid Z coordinate.</param>
        /// <returns>True if cell is developable.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Coordinates are out of grid bounds (parameter name: "coordinates").</exception>
        public bool IsDevelopable(int x, int z)
        {
            ValidateCoordinates(x, z);
            return _isDevelopable[z * _grid.CellsX + x];
        }

        /// <summary>
        /// Gets all developable cells in row-major order (Z outer, X inner).
        /// </summary>
        /// <returns>Read-only list of developable zone cells.</returns>
        public IReadOnlyList<ZoneCell> GetDevelopableCells()
        {
            return _developableCells.AsReadOnly();
        }

        /// <summary>
        /// Gets the zone grid this map was created from.
        /// </summary>
        public ZoneGrid Grid => _grid;

        private void ValidateCoordinates(int x, int z)
        {
            if (x < 0 || x >= _grid.CellsX || z < 0 || z >= _grid.CellsZ)
                throw new ArgumentOutOfRangeException("coordinates", $"Coordinates ({x}, {z}) are out of range.");
        }
    }
}