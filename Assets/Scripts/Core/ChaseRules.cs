namespace ZBattleYard.Core
{
    /// <summary>When a chasing enemy asks the navigation system for a new path.</summary>
    public static class ChaseRules
    {
        /// <summary>
        /// A path is asked for when there is none yet, or when <paramref name="interval"/> seconds have passed since the
        /// last one and the target has moved more than <paramref name="minDistance"/> from where that path led.
        /// Asking every frame (as before) made every zombie search the NavMesh every frame, even with the player still.
        /// </summary>
        /// <param name="hasPath">Whether a path was asked for since the enemy spawned.</param>
        /// <param name="now">Current time, in seconds.</param>
        /// <param name="lastRequestTime">When the last path was asked for.</param>
        /// <param name="targetMovedSqr">Squared distance between the target and the end of the last path.</param>
        public static bool ShouldRepath(bool hasPath, float now, float lastRequestTime, float interval,
                                        float targetMovedSqr, float minDistance)
        {
            if (!hasPath)
                return true;
            if (now - lastRequestTime < interval)
                return false;
            return targetMovedSqr > minDistance * minDistance;
        }
    }
}
