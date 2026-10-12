using OfferHub.Domain.Sites;

namespace OfferHub.Domain.Tests.Sites;

public class GeoPointTests
{
    // Expected values from PROJ (pyproj, EPSG:25832 -> EPSG:4326).
    [Theory]
    [InlineData(618893.82, 6254535.57, 56.42038801, 10.92744692)] // Plutovej 3, 8500 Grenaa (Adressevælger)
    [InlineData(500000.0, 6200000.0, 55.94537500, 9.0)] // central meridian of zone 32
    [InlineData(724000.0, 6176000.0, 55.67801995, 12.56287468)] // Copenhagen
    public void FromUtm_Zone32_MatchesProj(double easting, double northing, double latitude, double longitude)
    {
        var point = GeoPoint.FromUtm(easting, northing);

        Assert.Equal(latitude, point.Latitude, precision: 6);
        Assert.Equal(longitude, point.Longitude, precision: 6);
    }

    [Fact]
    public void StraightLineKmTo_OneDegreeOfLatitude_IsAbout111Km()
    {
        var km = new GeoPoint(55, 10).StraightLineKmTo(new GeoPoint(56, 10));

        Assert.InRange(km, 111.0, 111.4);
    }
}
