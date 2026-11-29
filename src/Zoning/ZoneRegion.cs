using System;

namespace MedievalCityBuilder.Zoning
{
    /// <summary>
    /// Represents a connected region of painted zone cells of the same zone type.
    /// </summary>
    public sealed class ZoneRegion
    {
        /// <summary>
        /// The zone type id of this region.
        /// </summary>
        public ZoneTypeId ZoneId { get; }

        /// <summary>
        /// Number of cells in this region.
        /// </summary>
        public int CellCount { get; }

        /// <summary>
        /// Minimum X coordinate (inclusive) of cells in this region.
        /// </summary>
        public int MinX { get; }

        /// <summary>
        /// Maximum X coordinate (inclusive) of cells in this region.
        /// </summary>
        public int MaxX { get; }

        /// <summary>
        /// Minimum Z coordinate (inclusive) of cells in this region.
        /// </summary>
        public int MinZ { get; }

        /// <summary>
        /// Maximum Z coordinate (inclusive) of cells in this region.
        /// </summary>
        public int MaxZ { get; }

        /// <summary>
        /// True if this region's cell count is less than the zone's minimum size.
        /// </summary>
        public bool IsUndersized { get; }

        /// <summary>
        /// Index of this region in the analysis results (0-based).
        /// </summary>
        public int Index { get; }

        /// <summary>
        /// Creates a zone region.
        /// </summary>
        /// <param name="zoneId">Zone type id.</param>
        /// <param name="cellCount">Number of cells in the region.</param>
        /// <param name="minX">Minimum X coordinate.</param>
        /// <param name="maxX">Maximum X coordinate.</param>
        /// <param name="minZ">Minimum Z coordinate.</param>
        /// <param name="maxZ">Maximum Z coordinate.</param>
        /// <param name="isUndersized">True if region is undersized.</param>
        /// <param name="index">Region index.</param>
        public ZoneRegion(ZoneTypeId zoneId, int cellCount, int minX, int maxX, int minZ, int maxZ, bool isUndersized, int index)
        {
            if (cellCount < 1)
                throw new ArgumentOutOfRangeException(nameof(cellCount), "cellCount must be >= 1.");
            if (minX > maxX)
                throw new ArgumentOutOfRangeException(nameof(minX), "minX must be <= maxX.");
            if (minZ > maxZ)
                throw new ArgumentOutOfRangeException(nameof(minZ), "minZ must be <= maxZ.");
            if (index < 0)
                throw new ArgumentOutOfRangeException(nameof(index), "index must be >= 0.");

            ZoneId = zoneId;
            CellCount = cellCount;
            MinX = minX;
            MaxX = maxX;
            MinZ = minZ;
            MaxZ = maxZ;
            IsUndersized = isUndersized;
            Index = index;
        }
    }
}