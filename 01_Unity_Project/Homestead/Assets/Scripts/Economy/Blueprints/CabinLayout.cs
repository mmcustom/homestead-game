using UnityEngine;

// The modular Small Cabin's shape for the game's rules (docs/superpowers/specs/2026-12-11-modular-buildings-design.md): where its eaves are
// for Rain Barrels, how much roof each slope has, and how much ground it takes. Cabin space is centred on the cabin, Y up, the ridge along
// local X and the front (door) wall at local -Z. The old cabin keeps its own maths in Shelter and RainCatchment, untouched.
public readonly struct CabinLayout
{
    public readonly bool RidgeAlongX;
    public readonly float EaveOffset;        // the roof's edge, across the ridge from the centre
    public readonly float RoofHalfLength;    // the roof's half length along the ridge
    public readonly float SlopePlanArea;     // one slope seen from above, m2
    public readonly Vector2 FootprintHalf;   // half size on the ground for placement (x along the ridge, y across)
    public readonly bool HasHearth;

    CabinLayout(bool ridgeAlongX, float eave, float halfLength, float area, Vector2 footprintHalf, bool hearth)
    {
        RidgeAlongX = ridgeAlongX; EaveOffset = eave; RoofHalfLength = halfLength; SlopePlanArea = area; FootprintHalf = footprintHalf; HasHearth = hearth;
    }

    // Wall centre lines 6.3 x 4.8 m; the roof overhangs the eave walls by 0.5 m and the gables by 0.45 m (7.2 m long).
    public static readonly CabinLayout Modular = new CabinLayout(true, 2.4f + 0.5f, 3.6f, 2.9f * 7.2f, new Vector2(3.6f, 2.9f), false);

    // Ring coordinates (the art's Blender frame: X along the front wall, Y front to back, Z up, origin at the front-left corner) to cabin space.
    public static Vector3 RingToLocal(Vector3 ring) => new Vector3(ring.x - 3.15f, ring.z, ring.y - 2.4f);

    // A ring rotation about Z (Blender, counter-clockwise from above) to a Unity yaw (clockwise from above).
    public static float RingRotToYaw(float ringRotZ) => -ringRotZ;

    // The footing runs 0.9 m down from the floor line (the site's origin). The site stands on the highest ground under its footing with
    // this much stone showing there; ground falling more than MaxGroundFall across the footing is too uneven (its low side would hang in the air).
    public const float FootingShowing = 0.4f, MaxGroundFall = 0.5f;

    // The site's height from the ground under its footing, and how far that ground falls from its highest point to its lowest.
    public static float SiteHeight(System.Collections.Generic.IList<float> groundHeights, out float fall)
    {
        float high = float.MinValue, low = float.MaxValue;
        foreach (float h in groundHeights)
        {
            high = Mathf.Max(high, h);
            low = Mathf.Min(low, h);
        }
        if (groundHeights.Count == 0)
        {
            fall = 0f;
            return 0f;
        }
        fall = high - low;
        return high + FootingShowing;
    }

    public float LitresPerHour(float rainMmPerHour, float efficiency) => SlopePlanArea * Mathf.Max(0f, rainMmPerHour) * Mathf.Clamp01(efficiency);

    // Whether a spot is just outside one of the roof's long edges (between minOutside and maxOutside metres past it) and within the roof's
    // length. Side -1 is the front slope (the door side), +1 the back.
    public bool IsAtEave(Vector3 cabinPosition, float cabinYaw, Vector3 spot, float minOutside, float maxOutside, out int side)
    {
        side = 0;
        Vector3 local = Quaternion.Inverse(Quaternion.Euler(0f, cabinYaw, 0f)) * (spot - cabinPosition);
        float across = RidgeAlongX ? local.z : local.x;
        float along = RidgeAlongX ? local.x : local.z;
        float outside = Mathf.Abs(across) - EaveOffset;
        if (outside < minOutside || outside > maxOutside)
            return false;
        if (Mathf.Abs(along) > RoofHalfLength)
            return false;
        if (Mathf.Abs(local.y) > 2f)
            return false;
        side = across < 0f ? -1 : 1;
        return true;
    }
}
