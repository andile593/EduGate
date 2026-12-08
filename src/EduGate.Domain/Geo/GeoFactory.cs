using NetTopologySuite.Algorithm;
using NetTopologySuite.Geometries;

namespace EduGate.Domain.Geo;

public static class GeoFactory
{
    public const int Srid = 4326;

    private const double MinLat = -35.0, MaxLat = -21.5;
    private const double MinLng = 16.0, MaxLng = 33.5;

    // NTS convention: X = longitude, Y = latitude.
    public static Point Point(double latitude, double longitude)
    {
        EnsureInSouthAfrica(latitude, longitude);
        return new Point(longitude, latitude) { SRID = Srid };
    }

    public static MultiPolygon Boundary(MultiPolygon raw)
    {
        ArgumentNullException.ThrowIfNull(raw);

        if (!raw.IsValid)
            throw new DomainException("Boundary is not a valid geometry (self-intersection or unclosed ring).");

        var env = raw.EnvelopeInternal;
        EnsureInSouthAfrica(env.MinY, env.MinX);
        EnsureInSouthAfrica(env.MaxY, env.MaxX);

        var polygons = raw.Geometries.Cast<Polygon>().Select(Orient).ToArray();
        return new MultiPolygon(polygons, raw.Factory) { SRID = Srid };
    }

    // SQL Server geography: exterior ring counter-clockwise, holes clockwise.
    private static Polygon Orient(Polygon p)
    {
        var shell = Orientation.IsCCW(p.Shell.Coordinates)
            ? p.Shell
            : (LinearRing)p.Shell.Reverse();

        var holes = p.Holes
            .Select(h => Orientation.IsCCW(h.Coordinates) ? (LinearRing)h.Reverse() : h)
            .ToArray();

        return new Polygon(shell, holes, p.Factory);
    }

    private static void EnsureInSouthAfrica(double lat, double lng)
    {
        if (lat is < MinLat or > MaxLat || lng is < MinLng or > MaxLng)
            throw new DomainException("Coordinates are outside South Africa. Check latitude/longitude order.");
    }
}
