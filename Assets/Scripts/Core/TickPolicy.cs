namespace SurfTour.Core
{
    public enum RiderTick { None, Idle, Physics, Tumble }
    public enum SpawnTick { None, SpinOnly, DespawnAndSpin }
    public enum CameraTick { None, MenuOrbit, Chase, ChaseShake }

    /// <summary>Which systems tick in each game state (design 19).</summary>
    public readonly struct TickPolicy
    {
        public readonly bool feedGestures;
        public readonly RiderTick rider;
        public readonly bool trackGenerate;
        public readonly SpawnTick spawn;
        public readonly CameraTick camera;

        public TickPolicy(bool feedGestures, RiderTick rider, bool trackGenerate, SpawnTick spawn, CameraTick camera)
        {
            this.feedGestures = feedGestures; this.rider = rider; this.trackGenerate = trackGenerate;
            this.spawn = spawn; this.camera = camera;
        }

        // Indexed by (int)GameState. Immutable.
        static readonly TickPolicy[] Table =
        {
            /* Boot        */ new TickPolicy(false, RiderTick.None,    false, SpawnTick.None,           CameraTick.None),
            /* Menu        */ new TickPolicy(false, RiderTick.Idle,    false, SpawnTick.SpinOnly,       CameraTick.MenuOrbit),
            /* Playing     */ new TickPolicy(true,  RiderTick.Physics, true,  SpawnTick.DespawnAndSpin, CameraTick.Chase),
            /* Paused      */ new TickPolicy(false, RiderTick.None,    false, SpawnTick.None,           CameraTick.None),
            /* Crashed     */ new TickPolicy(false, RiderTick.Tumble,  false, SpawnTick.DespawnAndSpin, CameraTick.ChaseShake),
            /* ReviveOffer */ new TickPolicy(false, RiderTick.None,    false, SpawnTick.None,           CameraTick.None),
            /* GameOver    */ new TickPolicy(false, RiderTick.None,    false, SpawnTick.None,           CameraTick.None),
        };

        public static TickPolicy For(GameState s) => Table[(int)s];
    }
}
