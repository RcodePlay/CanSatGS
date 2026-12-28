using System.Numerics;

namespace CanSatGroundStation;

/// <summary>WGS84 geodetic position (degrees, metres above ellipsoid).</summary>
public readonly record struct GeodeticPosition(double LatitudeDeg, double LongitudeDeg, double AltitudeM);

/// <summary>Earth-Centered Earth-Fixed Cartesian position in metres.</summary>
public readonly record struct EcefPosition(double X, double Y, double Z)
{
    public static EcefPosition operator -(in EcefPosition a, in EcefPosition b)
        => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
}

/// <summary>Local East-North-Up coordinates in metres relative to a geodetic origin.</summary>
public readonly record struct EnuPosition(double East, double North, double Up);

/// <summary>WGS84 geodetic ↔ ECEF conversion.</summary>
public static class Geodetic
{
    private const double A = 6378137.0;                 // semi-major axis (m)
    private const double F = 1.0 / 298.257223563;       // flattening
    private const double E2 = F * (2.0 - F);            // first eccentricity squared
    private const double B = A * (1.0 - F);             // semi-minor axis (m)
    private const double Ep2 = (A * A - B * B) / (B * B); // second eccentricity squared

    /// <summary>Converts geodetic latitude/longitude (degrees) and altitude (m) to ECEF metres.</summary>
    public static EcefPosition ToEcef(double latitudeDeg, double longitudeDeg, double altitudeM)
    {
        var lat = latitudeDeg * Math.PI / 180.0;
        var lon = longitudeDeg * Math.PI / 180.0;
        var sinLat = Math.Sin(lat);
        var cosLat = Math.Cos(lat);
        var n = A / Math.Sqrt(1.0 - E2 * sinLat * sinLat);
        var x = (n + altitudeM) * cosLat * Math.Cos(lon);
        var y = (n + altitudeM) * cosLat * Math.Sin(lon);
        var z = (n * (1.0 - E2) + altitudeM) * sinLat;
        return new EcefPosition(x, y, z);
    }

    public static EcefPosition ToEcef(in GeodeticPosition g)
        => ToEcef(g.LatitudeDeg, g.LongitudeDeg, g.AltitudeM);

    /// <summary>Converts ECEF metres to geodetic latitude/longitude (degrees) and altitude (m).</summary>
    public static GeodeticPosition FromEcef(double x, double y, double z)
    {
        var p = Math.Sqrt(x * x + y * y);
        var theta = Math.Atan2(z * A, p * B);
        var sinTheta = Math.Sin(theta);
        var cosTheta = Math.Cos(theta);
        var lat = Math.Atan2(z + Ep2 * B * sinTheta * sinTheta * sinTheta,
            p - E2 * A * cosTheta * cosTheta * cosTheta);
        var lon = Math.Atan2(y, x);
        var sinLat = Math.Sin(lat);
        var n = A / Math.Sqrt(1.0 - E2 * sinLat * sinLat);
        var alt = p / Math.Cos(lat) - n;
        return new GeodeticPosition(lat * 180.0 / Math.PI, lon * 180.0 / Math.PI, alt);
    }

    public static GeodeticPosition FromEcef(in EcefPosition e)
        => FromEcef(e.X, e.Y, e.Z);

    /// <summary>
    /// Converts an ECEF difference vector (target − origin) into local ENU metres
    /// at the given geodetic origin.
    /// </summary>
    public static EnuPosition EcefDeltaToEnu(in EcefPosition deltaEcef, in GeodeticPosition origin)
    {
        var lat = origin.LatitudeDeg * Math.PI / 180.0;
        var lon = origin.LongitudeDeg * Math.PI / 180.0;
        var sinLat = Math.Sin(lat);
        var cosLat = Math.Cos(lat);
        var sinLon = Math.Sin(lon);
        var cosLon = Math.Cos(lon);

        var east = -sinLon * deltaEcef.X + cosLon * deltaEcef.Y;
        var north = -sinLat * cosLon * deltaEcef.X - sinLat * sinLon * deltaEcef.Y + cosLat * deltaEcef.Z;
        var up = cosLat * cosLon * deltaEcef.X + cosLat * sinLon * deltaEcef.Y + sinLat * deltaEcef.Z;
        return new EnuPosition(east, north, up);
    }

    /// <summary>ECEF of <paramref name="target"/> minus ECEF of <paramref name="origin"/>, expressed in ENU at the origin.</summary>
    public static EnuPosition ToEnu(in GeodeticPosition target, in GeodeticPosition origin)
        => EcefDeltaToEnu(ToEcef(target) - ToEcef(origin), origin);
}

public static class AntennaFollower
{
    private const double RadToDeg = 180.0 / Math.PI;

    /// <summary>
    /// Computes the antenna azimuth (bearing) in degrees, where 0° = North, 90° = East.
    /// This is the standard compass bearing convention for antenna tracking.
    /// </summary>
    public static double ComputeAzimuthDeg(in EnuPosition target)
    {
        // Atan2(East, North) gives angle from North clockwise: 0°=North, 90°=East, 180°=South, 270°=West
        var azimuthRad = Math.Atan2(target.East, target.North);
        var azimuthDeg = azimuthRad * RadToDeg;
        if (azimuthDeg < 0) azimuthDeg += 360.0;
        return azimuthDeg;
    }

    /// <summary>
    /// Computes the antenna elevation angle in degrees (0° = horizon, +90° = zenith, -90° = nadir).
    /// </summary>
    public static double ComputeElevationDeg(in EnuPosition target)
    {
        var horizontalDist = Math.Sqrt(target.East * target.East + target.North * target.North);
        var elevationRad = Math.Atan2(target.Up, horizontalDist);
        return elevationRad * RadToDeg;
    }

    /// <summary>Computes both azimuth and elevation in degrees.</summary>
    public static (double AzimuthDeg, double ElevationDeg) ComputeAnglesDeg(in EnuPosition target)
        => (ComputeAzimuthDeg(target), ComputeElevationDeg(target));

}