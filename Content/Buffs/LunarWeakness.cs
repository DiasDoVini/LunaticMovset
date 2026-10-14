using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Buffs
{
	// Weakness for enemies. Vanilla's Weak only affects players, so this one carries the
	// same idea to NPCs: they hit softer and their defense gives way. The effects live in
	// LunarWeaknessNPC.
	public class LunarWeakness : ModBuff
	{
		public const float DamageDealtMultiplier = 0.75f;
		public const float DefenseMultiplier = 0.7f;

		public override string Texture => $"Terraria/Images/Buff_{BuffID.Weak}";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
		}

		public override void Update(NPC npc, ref int buffIndex)
		{
			if (Main.rand.NextBool(5))
			{
				Dust dust = Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.PurpleTorch);
				dust.noGravity = true;
				dust.velocity = dust.velocity * 0.3f + new Vector2(0f, 1.2f);
			}
		}
	}

	public class LunarWeaknessNPC : GlobalNPC
	{
		public override void ModifyHitPlayer(NPC npc, Player target, ref Player.HurtModifiers modifiers)
		{
			if (npc.HasBuff<LunarWeakness>())
			{
				modifiers.SourceDamage *= LunarWeakness.DamageDealtMultiplier;
			}
		}

		public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
		{
			if (npc.HasBuff<LunarWeakness>())
			{
				modifiers.Defense *= LunarWeakness.DefenseMultiplier;
			}
		}
	}
}
