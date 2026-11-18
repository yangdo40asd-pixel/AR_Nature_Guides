using System;

using System.Collections.Generic;


public static class NaturePlacementPolicy
{
    public const int MaxAutomaticAttempts = 4;
    public static bool CanRetry(int owner, ObservationSession session, int attempts, float now, float next,
        float moved, float rotated) => owner == session.Id && session.CanPlace && attempts < MaxAutomaticAttempts &&
        now >= next && moved <= 0.025f && rotated <= 2f;
    public static bool CanDisplay(NatureScreen screen, bool gallery, bool valid) =>
        screen == NatureScreen.MainExplore && !gallery && valid;
    public static bool ValidPoint(float x, float y, float z) =>
        !float.IsNaN(x) && !float.IsNaN(y) && !float.IsNaN(z) &&
        !float.IsInfinity(x) && !float.IsInfinity(y) && !float.IsInfinity(z);
}
