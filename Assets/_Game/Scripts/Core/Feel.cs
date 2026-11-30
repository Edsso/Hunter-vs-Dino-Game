using System;
using UnityEngine;

namespace HunterVsDino.Core
{
    /// <summary>
    /// One entry point for impact feedback. Gameplay code asks for a shake or a hit-stop here;
    /// the camera and the GameManager (sole owner of Time.timeScale) carry them out, so effects never fight.
    /// </summary>
    public static class Feel
    {
        /// <summary>Trauma 0..1 added to the camera shake.</summary>
        public static event Action<float> ShakeRequested;
        /// <summary>Real-time seconds of near-freeze.</summary>
        public static event Action<float> HitStopRequested;

        public static void Shake(float trauma) => ShakeRequested?.Invoke(trauma);
        public static void HitStop(float seconds) => HitStopRequested?.Invoke(seconds);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ShakeRequested = null;
            HitStopRequested = null;
        }
    }
}
