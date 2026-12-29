using LunaticMovset.Content.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Buffs
{
	// The cultist's flight and spell damage are driven by the mod rather than the vanilla
	// stats, so LunaticFormPlayer reads these multipliers directly while this buff is up.
	public class LunarFrenzy : ModBuff
	{
		public static float SpeedMultiplier(float progress)
		{
			return MathHelper.Lerp(1.4f, 2f, progress);
		}

		public static float PowerMultiplier(float progress)
		{
			return MathHelper.Lerp(1.25f, 1.8f, progress);
		}

		// Extra critical strike chance for the cultist's spells, in percent.
		public static float CritBonus(float progress)
		{
			return MathHelper.Lerp(5f, 25f, progress);
		}

		public override void Update(Player player, ref int buffIndex)
		{
			float progress = player.GetModPlayer<LunaticFormPlayer>().PoolProgress;
			player.moveSpeed += SpeedMultiplier(progress) - 1f;
			player.GetCritChance(DamageClass.Magic) += CritBonus(progress);

			// An occasional flame licks off the body; the aura seal carries most of the look.
			if (Main.rand.NextBool(4))
			{
				Dust dust = Dust.NewDustDirect(player.position, player.width, player.height, DustID.RedTorch, 0f, 0f, 0, default, Main.rand.NextFloat(1f, 1.4f));
				dust.noGravity = true;
				dust.velocity = dust.velocity * 0.4f + new Vector2(0f, -1.5f);
			}

			Lighting.AddLight(player.Center, 0.5f, 0.28f, 0.08f);
		}

		public override void ModifyBuffText(ref string buffName, ref string tip, ref int rare)
		{
			float progress = Main.LocalPlayer.GetModPlayer<LunaticFormPlayer>().PoolProgress;
			tip = Language.GetTextValue("Mods.LunaticMovset.Buffs.LunarFrenzy.Stats", ((SpeedMultiplier(progress) - 1f) * 100f).ToString("0"), ((PowerMultiplier(progress) - 1f) * 100f).ToString("0"), CritBonus(progress).ToString("0"));
		}
	}
}
