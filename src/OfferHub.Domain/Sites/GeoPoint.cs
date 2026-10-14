namespace OfferHub.Domain.Sites;

/// <summary>A position in WGS 84 degrees (latitude, longitude), as used by route services.</summary>
public readonly record struct GeoPoint(double Latitude, double Longitude)
{
    private const double EarthRadiusKm = 6371.0;

    /// <summary>Great-circle ("as the crow flies") distance in km.</summary>
    public double StraightLineKmTo(GeoPoint other)
    {
        var dLat = ToRadians(other.Latitude - Latitude);
        var dLon = ToRadians(other.Longitude - Longitude);
        var a = (Math.Sin(dLat / 2) * Math.Sin(dLat / 2))
            + (Math.Cos(ToRadians(Latitude)) * Math.Cos(ToRadians(other.Latitude)) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2));
        return EarthRadiusKm * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    /// <summary>
    /// Converts UTM coordinates (ETRS89, e.g. EPSG:25832 = zone 32 as used by Danish address data) to degrees.
    /// </summary>
    /// <remarks>
    /// Inverse transverse Mercator series from Snyder, "Map Projections – A Working Manual" (1987), on the GRS80
    /// ellipsoid; accurate to well under a metre in Denmark. ETRS89 and WGS 84 differ by less than a metre, which
    /// does not matter for driving distances.
    /// </remarks>
    public static GeoPoint FromUtm(double easting, double northing, int zone = 32)
    {
        const double a = 6378137.0;
        const double f = 1 / 298.257222101;
        const double k0 = 0.9996;
        const double falseEasting = 500_000.0;

        var e2 = f * (2 - f);
        var ep2 = e2 / (1 - e2);
        var e1 = (1 - Math.Sqrt(1 - e2)) / (1 + Math.Sqrt(1 - e2));

        var x = easting - falseEasting;
        var m = northing / k0;
        var mu = m / (a * (1 - (e2 / 4) - (3 * e2 * e2 / 64) - (5 * e2 * e2 * e2 / 256)));

        var phi1 = mu
            + (((3 * e1 / 2) - (27 * Math.Pow(e1, 3) / 32)) * Math.Sin(2 * mu))
            + (((21 * e1 * e1 / 16) - (55 * Math.Pow(e1, 4) / 32)) * Math.Sin(4 * mu))
            + (151 * Math.Pow(e1, 3) / 96 * Math.Sin(6 * mu))
            + (1097 * Math.Pow(e1, 4) / 512 * Math.Sin(8 * mu));

        var sinPhi1 = Math.Sin(phi1);
        var cosPhi1 = Math.Cos(phi1);
        var tanPhi1 = Math.Tan(phi1);
        var c1 = ep2 * cosPhi1 * cosPhi1;
        var t1 = tanPhi1 * tanPhi1;
        var n1 = a / Math.Sqrt(1 - (e2 * sinPhi1 * sinPhi1));
        var r1 = a * (1 - e2) / Math.Pow(1 - (e2 * sinPhi1 * sinPhi1), 1.5);
        var d = x / (n1 * k0);

        var latitude = phi1 - (n1 * tanPhi1 / r1 * (
            (d * d / 2)
            - ((5 + (3 * t1) + (10 * c1) - (4 * c1 * c1) - (9 * ep2)) * Math.Pow(d, 4) / 24)
            + ((61 + (90 * t1) + (298 * c1) + (45 * t1 * t1) - (252 * ep2) - (3 * c1 * c1)) * Math.Pow(d, 6) / 720)));

        var centralMeridian = ToRadians((zone * 6) - 183);
        var longitude = centralMeridian + ((
            d
            - ((1 + (2 * t1) + c1) * Math.Pow(d, 3) / 6)
            + ((5 - (2 * c1) + (28 * t1) - (3 * c1 * c1) + (8 * ep2) + (24 * t1 * t1)) * Math.Pow(d, 5) / 120)) / cosPhi1);

        return new GeoPoint(ToDegrees(latitude), ToDegrees(longitude));
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180.0;

    private static double ToDegrees(double radians) => radians * 180.0 / Math.PI;
}
