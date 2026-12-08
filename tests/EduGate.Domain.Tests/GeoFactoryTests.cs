using EduGate.Domain;
using EduGate.Domain.Geo;
using NetTopologySuite.Algorithm;
using NetTopologySuite.Geometries;

namespace EduGate.Domain.Tests;

public class GeoFactoryTests
{
    private static readonly GeometryFactory Gf = new(new PrecisionModel(), GeoFactory.Srid);

    // lng/lat pairs for a square around Johannesburg
    private static MultiPolygon Square(bool counterClockwise)
    {
        Coordinate[] ccw =
        [
            new(28.00, -26.00), new(28.00, -26.20), new(28.10, -26.20), new(28.10, -26.00), new(28.00, -26.00)
        ];
        var coords = counterClockwise ? ccw : ccw.Reverse().ToArray();
        return new MultiPolygon([Gf.CreatePolygon(coords)], Gf);
    }

    [Fact]
    public void Point_uses_longitude_as_X_and_latitude_as_Y()
    {
        var p = GeoFactory.Point(-26.1076, 28.0567);
        Assert.Equal(28.0567, p.X);
        Assert.Equal(-26.1076, p.Y);
        Assert.Equal(GeoFactory.Srid, p.SRID);
    }

    [Fact]
    public void Point_rejects_swapped_latitude_and_longitude()
    {
        Assert.Throws<DomainException>(() => GeoFactory.Point(28.0567, -26.1076));
    }

    [Fact]
    public void Point_rejects_coordinates_outside_South_Africa()
    {
        Assert.Throws<DomainException>(() => GeoFactory.Point(51.5, -0.12)); // London
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Boundary_always_returns_counter_clockwise_shell(bool inputIsCounterClockwise)
    {
        var result = GeoFactory.Boundary(Square(inputIsCounterClockwise));

        var shell = ((Polygon)result.GetGeometryN(0)).Shell;
        Assert.True(Orientation.IsCCW(shell.Coordinates));
        Assert.Equal(GeoFactory.Srid, result.SRID);
    }

    [Fact]
    public void Boundary_rejects_self_intersecting_polygon()
    {
        // bow-tie
        var bowTie = Gf.CreatePolygon(
        [
            new Coordinate(28.0, -26.0), new Coordinate(28.1, -26.2),
            new Coordinate(28.1, -26.0), new Coordinate(28.0, -26.2),
            new Coordinate(28.0, -26.0)
        ]);
        var multi = new MultiPolygon([bowTie], Gf);

        Assert.Throws<DomainException>(() => GeoFactory.Boundary(multi));
    }

    [Fact]
    public void Boundary_rejects_polygon_outside_South_Africa()
    {
        var far = Gf.CreatePolygon(
        [
            new Coordinate(0.0, 51.0), new Coordinate(0.0, 51.2),
            new Coordinate(0.2, 51.2), new Coordinate(0.2, 51.0), new Coordinate(0.0, 51.0)
        ]);

        Assert.Throws<DomainException>(() => GeoFactory.Boundary(new MultiPolygon([far], Gf)));
    }
}
