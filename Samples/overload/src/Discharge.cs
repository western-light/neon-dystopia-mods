using System.Collections;
using System.Collections.Generic;
using NeonDystopia.Enemies;
using NeonDystopia.Gameplay;
using NeonDystopia.Players;
using UnityEngine;

namespace Overload
{
    // A super: created and tuned in Data/vector.json, then set as the super of a node.
    public sealed class Discharge : CustomSuper
    {
        public float chargeSeconds = 0.4f;
        public float radius = 4.5f;
        public float weaponFactor = 3f;
        public float knockback = 8f;

        private const int StrikeCue = 0;
        private static readonly Vector2 Body = new Vector2(0f, 0.45f);

        // Refused with nobody to hit, so the gauge is not wasted.
        public override bool CanStart(SuperCast cast) => cast.EnemiesWithin(cast.Position, radius).Count > 0;

        // On the host only.
        public override IEnumerator Run(SuperCast cast)
        {
            yield return new WaitForSeconds(chargeSeconds);

            Vector2 centre = cast.Position;
            List<EnemyHealth> enemies = cast.EnemiesWithin(centre, radius);
            foreach (EnemyHealth enemy in enemies)
            {
                Vector2 at = enemy.transform.position;
                cast.Show(StrikeCue, centre, at);
                // Push before the hit: a killed enemy is gone afterwards.
                if (enemy.TryGetComponent(out StatusEffectController status))
                    status.ApplyKnockback((at - centre).normalized, knockback);
                cast.Hit(enemy, weaponFactor);
            }
        }

        // On every player's game.
        public override void Show(PlayerSuper player, int cue, Vector2 from, Vector2 to)
        {
            if (cue == StrikeCue) TempestFx.Arc(from + Body, to + Body);
        }
    }
}
