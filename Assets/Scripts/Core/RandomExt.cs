namespace SurfTour.Core
{
    public static class RandomExt
    {
        public static float Range(this System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);
    }
}
