using System;

namespace SurfTour.Core
{
    /// <summary>Enum state plus an explicit transition table (design 3.1).</summary>
    public sealed class GameStateMachine
    {
        struct Pair { public GameState from, to; public Pair(GameState f, GameState t) { from = f; to = t; } }

        static readonly Pair[] Legal =
        {
            new Pair(GameState.Boot, GameState.Menu),
            new Pair(GameState.Menu, GameState.Playing),
            new Pair(GameState.Playing, GameState.Paused),
            new Pair(GameState.Paused, GameState.Playing),
            new Pair(GameState.Paused, GameState.Menu),
            new Pair(GameState.Playing, GameState.Crashed),
            new Pair(GameState.Crashed, GameState.ReviveOffer),
            new Pair(GameState.Crashed, GameState.GameOver),
            new Pair(GameState.ReviveOffer, GameState.Playing),
            new Pair(GameState.ReviveOffer, GameState.GameOver),
            new Pair(GameState.GameOver, GameState.Playing),
            new Pair(GameState.GameOver, GameState.Menu),
        };

        public GameState State { get; private set; } = GameState.Boot;
        public event Action<GameState, GameState> Changed;
        readonly bool logIllegal;

        public GameStateMachine(bool logIllegal = true) { this.logIllegal = logIllegal; }

        public static bool IsLegal(GameState from, GameState to)
        {
            for (int i = 0; i < Legal.Length; i++)
                if (Legal[i].from == from && Legal[i].to == to) return true;
            return false;
        }

        public static int LegalPairCount => Legal.Length;

        public bool TryTransition(GameState to)
        {
            var from = State;
            if (!IsLegal(from, to))
            {
                if (logIllegal) GameLog.Warn("Illegal transition " + from + "->" + to);
                return false;
            }
            State = to;
            Changed?.Invoke(from, to);
            return true;
        }
    }
}
