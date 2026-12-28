namespace FtdModApi
{
    /// <summary>
    /// What the API last told mods about one clampy foot, and the rules for what to tell them next. Free of game types, so
    /// the offline tests can drive it. <see cref="Events.Walkers"/> keeps one per foot.
    /// </summary>
    internal sealed class FootTracker
    {
        internal enum Report
        {
            Unknown,
            Down,
            Up
        }

        /// <summary>A new step this soon after the last reported one is left out (seconds).</summary>
        internal const double MinStepInterval = 0.2;

        private readonly object _lock = new object();
        private Report _reported = Report.Unknown;
        private bool _liftPending;
        private double _lastPlant = double.MinValue;

        internal Report Reported
        {
            get { lock (_lock) return _reported; }
        }

        internal bool LiftPending
        {
            get { lock (_lock) return _liftPending; }
        }

        /// <summary>The foot took hold at <paramref name="now"/> (seconds). True when mods should be told it was planted.</summary>
        internal bool Clamped(double now)
        {
            lock (_lock)
            {
                if (_liftPending)
                {
                    _liftPending = false; // let go and took hold again before anyone was told: it stayed down
                    return false;
                }
                if (_reported == Report.Down) return false; // clamped again while already down (an ACB does that)
                if (now - _lastPlant < MinStepInterval) return false; // stays reported as up, so Lifted stays quiet too
                _reported = Report.Down;
                _lastPlant = now;
                return true;
            }
        }

        /// <summary>A clamped foot is letting go. True when the lift has to be decided later, with <see cref="DecideLift"/>.</summary>
        internal bool Unclamping()
        {
            lock (_lock)
            {
                if (_reported == Report.Up || _liftPending) return false;
                _liftPending = true;
                return true;
            }
        }

        /// <summary>After the game's step. True when the foot really let go and mods should be told it lifted.</summary>
        internal bool DecideLift()
        {
            lock (_lock)
            {
                if (!_liftPending) return false;
                _liftPending = false;
                _reported = Report.Up;
                return true;
            }
        }
    }

    /// <summary>
    /// Whether mods were told a walker is falling, and when to tell them it changed. Free of game types, so the offline
    /// tests can drive it. Not thread-safe: one craft's physics steps never run at the same time.
    /// </summary>
    internal sealed class BalanceTracker
    {
        internal enum Change
        {
            None,
            Lost,
            Regained
        }

        /// <summary>A change counts once it has lasted this long (game seconds).</summary>
        internal const float HoldSeconds = 0.3f;

        private bool _reportedLost;
        private float _elapsed;

        internal bool ReportedLost => _reportedLost;

        /// <summary>One physics step of <paramref name="deltaTime"/> game seconds, with the game's verdict on whether the craft can stand.</summary>
        internal Change Step(bool cannotStand, float deltaTime)
        {
            if (cannotStand == _reportedLost)
            {
                _elapsed = 0f;
                return Change.None;
            }
            if (!(deltaTime > 0f)) return Change.None; // paused, or a step without time
            _elapsed += deltaTime;
            if (_elapsed < HoldSeconds) return Change.None;
            _reportedLost = cannotStand;
            _elapsed = 0f;
            return cannotStand ? Change.Lost : Change.Regained;
        }
    }
}
