using CombatExtended;
using Verse;

namespace DeadAir.CE;

/// <summary>Combat Extended fragments for a vanilla projectile, thrown where it ends.</summary>
public class CompStormFragments : CompFragments
{
    public override void PostDestroy(DestroyMode mode, Map previousMap)
    {
        base.PostDestroy(mode, previousMap);
        Throw(parent.Position.ToVector3Shifted(), previousMap, (parent as Projectile)?.Launcher);
    }
}
