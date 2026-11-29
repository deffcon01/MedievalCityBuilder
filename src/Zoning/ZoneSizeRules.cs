using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace MedievalCityBuilder.Zoning
{
    /// <summary>
    /// Immutable minimum-size rules for zones.
    /// A default minimum size applies to all zones unless overridden per zone id.
    /// Stored in sorted order so enumeration is deterministic.
    /// </summary>
    public sealed class ZoneSizeRules
    {
        private readonly int _defaultMinSize;
        private readonly SortedDictionary<int, int> _overrides;

        /// <summary>
        /// Creates zone size rules with a default minimum and optional per-zone overrides.
        /// </summary>
        /// <param name="defaultMinSize">Default minimum size in cells (>= 1).</param>
        /// <param name="overrides">Per-zone overrides (zone id value to minimum size). Each >= 1. No override for ZoneTypeId.None allowed.</param>
        public ZoneSizeRules(int defaultMinSize, IReadOnlyDictionary<int, int>? overrides = null)
        {
            if (defaultMinSize < 1)
                throw new ArgumentOutOfRangeException(nameof(defaultMinSize), "defaultMinSize must be >= 1.");

            _overrides = new SortedDictionary<int, int>();
            if (overrides != null)
            {
                foreach (var kvp in overrides)
                {
                    if (kvp.Key == 0)
                        throw new ArgumentException("Override for ZoneTypeId.None is not allowed.", nameof(overrides));
                    if (kvp.Value < 1)
                        throw new ArgumentOutOfRangeException(nameof(overrides), $"Override for zone id {kvp.Key} must be >= 1.");
                    _overrides[kvp.Key] = kvp.Value;
                }
            }

            _defaultMinSize = defaultMinSize;
        }

        /// <summary>
        /// Gets the minimum size for a zone type.
        /// </summary>
        /// <param name="zoneId">Zone type id.</param>
        /// <returns>Minimum size in cells (>= 1).</returns>
        public int GetMinSize(ZoneTypeId zoneId)
        {
            if (zoneId.IsNone)
                return 0; // None has no minimum size

            if (_overrides.TryGetValue(zoneId.Value, out var overrideSize))
                return overrideSize;

            return _defaultMinSize;
        }

        /// <summary>
        /// Default rules with placeholder minimum size of 4 cells.
        /// </summary>
        /// <remarks>PLACEHOLDER: adjust after playtesting.</remarks>
        public static ZoneSizeRules Default => new ZoneSizeRules(4);

        /// <summary>
        /// Gets all overrides in sorted order (by zone id).
        /// </summary>
        public IReadOnlyDictionary<int, int> Overrides => new ReadOnlyDictionary<int, int>(_overrides);

        /// <summary>
        /// Gets the default minimum size.
        /// </summary>
        public int DefaultMinSize => _defaultMinSize;
    }
}