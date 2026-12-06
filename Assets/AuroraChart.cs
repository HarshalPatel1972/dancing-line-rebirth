using UnityEngine;

internal static class AuroraChart
{
    public const float Speed = 9.7f;
    public const double LeadIn = 2.972;
    public const double Duration = 58.000;
    public const double CheckpointLeadIn = .743;
    public static readonly double[] Checkpoints = { 21.352, 41.42 };
    public static readonly double[] Marks =
    {
        0.743, 1.486, 2.043, 2.601, 2.972, 3.715, 4.087, 4.458, 5.016, 5.573,
        5.944, 6.316, 6.502, 7.059, 8.899, 9.665, 10.414, 10.966, 11.523, 12.266,
        12.452, 13.009, 13.380, 13.938, 14.495, 14.867, 15.058, 15.238, 15.981, 16.353,
        16.910, 17.467, 18.210, 18.588, 19.325, 19.888, 20.439, 20.811, 21.182, 21.925,
        22.297, 22.854, 23.412, 24.155, 24.340, 24.898, 25.269, 25.826, 26.389, 26.755,
        27.312, 27.498, 28.241, 28.804, 29.362, 30.105, 30.285, 30.842, 32.682, 33.460,
        34.191, 34.749, 35.306, 36.049, 36.241, 36.792, 37.164, 37.721, 38.278, 39.021,
        39.764, 40.136, 40.693, 41.250, 41.993, 42.371, 43.108, 43.671, 44.228, 44.600,
        45.343, 46.080, 46.637, 47.195, 47.938, 48.123, 48.681, 49.058, 49.615, 50.173,
        50.544, 50.916, 51.101, 51.287, 52.030, 52.587, 53.145, 53.888, 54.073, 54.259,
        54.631, 55.002, 55.560, 56.117, 56.488, 56.860, 57.231,
    };
    public static readonly int[] Headings =
    {
        0, 1, 0, 1, 0, 1, 0, 1, 0, 3, 0, 3, 0, 3, 0, 1, 0, 1, 0, 1,
        0, 3, 0, 3, 0, 3, 0, 3, 0, 3, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1,
        0, 3, 0, 3, 0, 3, 0, 3, 0, 1, 0, 1, 0, 3, 0, 3, 0, 3, 0, 1,
        0, 1, 0, 1, 0, 1, 0, 3, 0, 3, 0, 3, 0, 3, 0, 1, 0, 1, 0, 1,
        0, 1, 0, 3, 0, 1, 0, 1, 0, 1, 0, 3, 0, 3, 0, 3, 0, 3, 0, 1,
        0, 1, 0, 1, 0, 3, 0, 3,
    };

    public static float HeightAt(double time)
    {
        float t = (float)time;
        return 2.6f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f, 16f, t))
            - 1.9f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(22f, 33f, t))
            + 4.4f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(34f, 55f, t));
    }

    public static float WidthForSegment(int segment)
    {
        double start = segment == 0 ? 0d : Marks[segment - 1];
        double end = segment == Marks.Length ? Duration : Marks[segment];
        return end - start < .25d ? 1.12f : start < 11d ? 1.52f : start < 34d ? 1.34f : 1.24f;
    }
}
