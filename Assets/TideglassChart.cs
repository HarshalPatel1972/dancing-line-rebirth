internal static class TideglassChart
{
    public const float Speed = 8.6f;
    // Corner cues are measured from the end of the score intro.
    // The player can move anywhere on the resulting road at any time.
    public static readonly double[] LayoutMarks =
    {
        // Kick pattern with a late reply each bar.
        1.974, 2.606, 3.250, 3.891, 4.210, 4.532, 5.173, 5.814, 6.455, 6.777,
        7.099, 7.737, 8.378, 9.022, 9.341, 9.663, 10.304, 10.945, 11.586, 11.908,
        12.229, 12.871, 13.512, 14.153, 14.474, 14.794, 15.435, 16.076, 16.719, 17.039,
        17.360, 18.001, 18.642, 19.286, 19.605, 19.924,
        // Breakdown accents and the percussion build.
        22.491, 24.094, 25.701, 27.000, 27.612, 28.284, 28.894, 29.570, 30.181, 30.850,
        31.461, 32.126, 33.396, 34.053, 34.695, 35.325, 35.966, 36.597, 37.263, 37.930,
        38.530, 39.163, 39.810, 40.440, 41.096, 41.727,
        // Full kick and clap pattern at the drop.
        43.017, 43.658, 43.982, 44.299, 44.943, 45.262, 45.581, 46.222, 46.546, 46.863,
        47.507, 47.826, 48.148, 48.789, 49.111, 49.430, 50.073, 50.393, 50.715, 51.353,
        51.677, 51.994, 52.635, 52.957, 53.279, 53.920, 54.241, 54.561, 55.204, 55.524,
        55.843, 56.484, 56.808, 57.125, 57.768, 58.088, 58.410, 59.051, 59.375, 59.692
    };

    // Each segment heading, starting with north. 0 = north, 1 = east,
    // 2 = south, 3 = west. Adjacent segments always differ by 90 degrees.
    public static readonly int[] Headings =
    {
        0, 1, 0, 1, 2, 1, 2, 1, 0, 1, 0, 1, 2, 1, 2, 1,
        0, 1, 0, 1, 2, 1, 2, 1, 0, 1, 0, 1, 2, 1, 2, 1,
        0, 1, 0, 1, 0, 1, 0, 1, 2, 1, 2, 1, 2, 1, 0, 1,
        0, 1, 0, 1, 2, 1, 2, 1, 0, 1, 0, 1, 0, 1, 0, 1,
        0, 1, 0, 1, 0, 1, 2, 1, 0, 1, 0, 1, 2, 1, 0, 1,
        0, 1, 0, 1, 2, 1, 0, 1, 0, 1, 0, 1, 2, 1, 0, 1,
        2, 1, 0, 1, 0, 1, 0
    };

    public static readonly double[] CheckpointLayoutMarks = { 20.95, 41.40 };

    public static int SegmentAt(double time)
    {
        int corner = System.Array.BinarySearch(LayoutMarks, time);
        return corner >= 0 ? corner + 1 : ~corner;
    }

    private static readonly float[] ElevationTimes = { 0, 3.28f, 10.97f, 15.44f, 22.45f, 31.47f, 35.33f, 43.04f, 51.38f, 55.87f, 60 };
    private static readonly float[] Elevations = { 0, 0.60f, 3.20f, 3.20f, 1.05f, 6.50f, 6.50f, 2.35f, 5.10f, 8.15f, 8.15f };

    public static float HeightAt(double position)
    {
        float time = (float)position;
        for (int i = 1; i < ElevationTimes.Length; i++)
        {
            if (time <= ElevationTimes[i])
            {
                float fraction = (time - ElevationTimes[i - 1]) / (ElevationTimes[i] - ElevationTimes[i - 1]);
                return Elevations[i - 1] + (Elevations[i] - Elevations[i - 1]) * fraction;
            }
        }
        return Elevations[Elevations.Length - 1];
    }

    public static float WidthForSegment(int segment)
    {
        if (segment == 0)
            return 1.74f;
        if (segment == 1 || segment % 13 == 0)
            return 1.64f;
        double start = LayoutMarks[segment - 1];
        if (start < CheckpointLayoutMarks[0])
            return segment % 7 == 0 ? 1.15f : 1.39f;
        if (start < CheckpointLayoutMarks[1])
            return segment % 5 < 2 ? 1.08f : 1.33f;
        return segment % 6 < 2 ? 0.98f : 1.22f;
    }
}
