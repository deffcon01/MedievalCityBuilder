using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace MedievalCityBuilder.Zoning
{
    /// <summary>
    /// Result of zone region analysis.
    /// Contains all connected regions of painted zone cells, indexed for fast queries.
    /// </summary>
    public sealed class ZoneRegionMap
    {
        private readonly ZoneGrid _grid;
        private readonly ZoneSizeRules _rules;
        private readonly IReadOnlyList<ZoneRegion> _regions;
        private readonly int[] _regionIndexGrid; // -1 for empty cells
        private readonly int _validCellCount;
        private readonly int _undersizedCellCount;

        /// <summary>
        /// Creates a zone region map from an analysis.
        /// </summary>
        internal ZoneRegionMap(
            ZoneGrid grid,
            ZoneSizeRules rules,
            IReadOnlyList<ZoneRegion> regions,
            int[] regionIndexGrid,
            int validCellCount,
            int undersizedCellCount)
        {
            _grid = grid;
            _rules = rules;
            _regions = new List<ZoneRegion>(regions).AsReadOnly();
            _regionIndexGrid = regionIndexGrid;
            _validCellCount = validCellCount;
            _undersizedCellCount = undersizedCellCount;
        }

        /// <summary>
        /// All detected regions, ordered by their first cell in row-major scan order.
        /// </summary>
        public IReadOnlyList<ZoneRegion> Regions => _regions;

        /// <summary>
        /// Gets the region index at the given grid coordinates.
        /// Returns -1 for empty cells (ZoneTypeId.None).
        /// </summary>
        /// <param name="x">Grid X coordinate.</param>
        /// <param name="z">Grid Z coordinate.</param>
        /// <returns>Region index, or -1 for empty cells.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Coordinates are out of grid bounds.</exception>
        public int RegionIndexAt(int x, int z)
        {
            if (x < 0 || x >= _grid.CellsX || z < 0 || z >= _grid.CellsZ)
                throw new ArgumentOutOfRangeException("coordinates", $"Coordinates ({x}, {z}) are out of range.");

            return _regionIndexGrid[z * _grid.CellsX + x];
        }

        /// <summary>
        /// Returns true if the cell at the given coordinates is part of a valid (not undersized) region.
        /// Returns false for empty cells and cells in undersized regions.
        /// </summary>
        /// <param name="x">Grid X coordinate.</param>
        /// <param name="z">Grid Z coordinate.</param>
        /// <returns>True if cell is in a valid region.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Coordinates are out of grid bounds.</exception>
        public bool IsCellInValidRegion(int x, int z)
        {
            if (x < 0 || x >= _grid.CellsX || z < 0 || z >= _grid.CellsZ)
                throw new ArgumentOutOfRangeException("coordinates", $"Coordinates ({x}, {z}) are out of range.");

            int regionIndex = _regionIndexGrid[z * _grid.CellsX + x];
            if (regionIndex < 0)
                return false;

            return !_regions[regionIndex].IsUndersized;
        }

        /// <summary>
        /// Gets all cell coordinates belonging to a region, in row-major order.
        /// </summary>
        /// <param name="regionIndex">Region index.</param>
        /// <returns>Read-only list of zone cells in row-major order.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Region index is out of range.</exception>
        public IReadOnlyList<ZoneCell> GetRegionCells(int regionIndex)
        {
            if (regionIndex < 0 || regionIndex >= _regions.Count)
                throw new ArgumentOutOfRangeException(nameof(regionIndex), $"Region index {regionIndex} is out of range.");

            var region = _regions[regionIndex];
            var cells = new List<ZoneCell>(region.CellCount);

            // Collect cells in row-major order
            for (int z = region.MinZ; z <= region.MaxZ; z++)
            {
                for (int x = region.MinX; x <= region.MaxX; x++)
                {
                    if (_regionIndexGrid[z * _grid.CellsX + x] == regionIndex)
                    {
                        cells.Add(new ZoneCell(x, z));
                    }
                }
            }

            return cells;
        }

        /// <summary>
        /// Total number of painted cells that belong to valid (not undersized) regions.
        /// </summary>
        public int ValidCellCount => _validCellCount;

        /// <summary>
        /// Total number of painted cells that belong to undersized regions.
        /// </summary>
        public int UndersizedCellCount => _undersizedCellCount;

        /// <summary>
        /// Total number of painted cells (valid + undersized).
        /// </summary>
        public int PaintedCellCount => _validCellCount + _undersizedCellCount;
    }
}