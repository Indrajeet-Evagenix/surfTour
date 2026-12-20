namespace SurfTour.Gameplay
{
    /// <summary>One frame of rider input (design 5.1). dragDeltaX is a fraction of Screen.width.</summary>
    public struct RiderInput
    {
        public float dragDeltaX;
        public bool touching, touchBegan, touchEnded, swipeUp, swipeVertical, hold;
    }
}
