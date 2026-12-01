using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace MedievalCityBuilder.Zoning
{
    /// <summary>
    /// Immutable maximum distance rules for zone road access.
    /// A default maximum distance applies to all zones unless overridden per zone id.
    /// Stored in sorted order so enumeration is deterministic.
    /// 
    /// Distance metric: straight-line (Euclidean, in the XZ plane) distance from the CENTER
    /// of a cell to the nearest point on any road SEGMENT (point-to-segment distance,
    /// including the endpoint regions and zero-length segments).
    /// Only segments count; a node without segments is not a road.
    /// The limit is inclusive: a cell exactly at the maximum distance has road access.
    /// Compare squared distances so no square root is needed.
    /// </summary>
    public sealed class ZoneRoadRules
    {
        private readonly double _defaultMaxDistance;
        private readonly SortedDictionary<int, double> _overrides;

        /// <summary>
        /// Creates zone road rules with a default maximum distance and optional per-zone overrides.
        /// </summary>
        /// <param name="defaultMaxDistance">Default maximum distance in world units (finite, > 0).</param>
        /// <param name="overrides">Per-zone overrides (zone id value to maximum distance). Each finite and > 0. No override for ZoneTypeId.None allowed.</param>
        /// <exception cref="ArgumentOutOfRangeException">defaultMaxDistance is not finite or <= 0.</exception>
        /// <exception cref="ArgumentException">Override for ZoneTypeId.None is not allowed, or an override value is not finite or <= 0.</exception>
        public ZoneRoadRules(double defaultMaxDistance, IReadOnlyDictionary<int, double>? overrides = null)
        {
            if (double.IsNaN(defaultMaxDistance) || double.IsInfinity(defaultMaxDistance) || defaultMaxDistance <= 0)
                throw new ArgumentOutOfRangeException(nameof(defaultMaxDistance), "defaultMaxDistance must be finite and > 0.");

            _overrides = new SortedDictionary<int, double>();
            if (overrides != null)
            {
                foreach (var kvp in overrides)
                {
                    if (kvp.Key == 0)
                        throw new ArgumentException("Override for ZoneTypeId.None is not allowed.", nameof(overrides));
                    if (double.IsNaN(kvp.Value) || double.IsInfinity(kvp.Value) || kvp.Value <= 0)
                        throw new ArgumentOutOfRangeException(nameof(overrides), $"Override for zone id {kvp.Key} must be finite and > 0.");
                    _overrides[kvp.Key] = kvp.Value;
                }
            }

            _defaultMaxDistance = defaultMaxDistance;
        }

        /// <summary>
        /// Gets the maximum distance for a zone type.
        /// </summary>
        /// <param name="zoneId">Zone type id.</param>
        /// <returns>Maximum distance in world units (finite, > 0). Returns 0 for ZoneTypeId.None.</returns>
        public double GetMaxDistance(ZoneTypeId zoneId)
        {
            if (zoneId.IsNone)
                return 0;

            if (_overrides.TryGetValue(zoneId.Value, out var overrideDistance))
                return overrideDistance;

            return _defaultMaxDistance;
        }

        /// <summary>
        /// Default rules with placeholder maximum distance of 6.0 world units.
        /// </summary>
        /// <remarks>PLACEHOLDER: adjust after playtesting.</remarks>
        public static ZoneRoadRules Default => new ZoneRoadRules(6.0);

        /// <summary>
        /// Gets all overrides in sorted order (by zone id).
        /// </summary>
        public IReadOnlyDictionary<int, double> Overrides => new ReadOnlyDictionary<int, double>(_overrides);

        /// <summary>
        /// Gets the default maximum distance.
        /// </summary>
        public double DefaultMaxDistance => _defaultMaxDistance;
    }
}