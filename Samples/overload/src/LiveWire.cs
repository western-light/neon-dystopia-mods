using NeonDystopia.Enemies;
using NeonDystopia.Gameplay;
using NeonDystopia.Players;
using UnityEngine;

namespace Overload
{
    // What a node does: "mechanic" on the node, which also holds the numbers (amount, seconds).
    public sealed class LiveWire : SkillNodeMechanic
    {
        // On the host only.
        public override void ServerHitTaken(SkillNodeUse use, EnemyHealth enemy, DamageInfo info)
        {
            // This object is shared by everyone who bought the node: the cooldown of one player lives in use.State.
            if (use.State is float readyAt && Time.time < readyAt) return;
            use.State = Time.time + use.Node.seconds;

            if (enemy.EntityHealth <= 0) return;
            int damage = Mathf.RoundToInt(use.Node.amount * use.Rank);
            // Indirect: the kill counts for the player, but the damage does not charge their super.
            enemy.TakeDamage(new DamageInfo(damage, use.Player.gameObject, enemy.transform.position, DamageKind.Indirect, false));
        }
    }
}
