using LunaticMovset.Content.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Buffs
{
	public class LunarRenewal : ModBuff
	{
		// lifeRegen is counted in half points per second, so 16 heals 8 life a second.
		public static int RegenBonus(float progress)
		{
			return (int)MathHelper.Lerp(16f, 60f, progress);
		}

		public static int DefenseBonus(float progress)
		{
			return (int)MathHelper.Lerp(18f, 70f, progress);
		}

		// Fraction of incoming damage the ward turns aside.
		public static float Endurance(float progress)
		{
			return MathHelper.Lerp(0.05f, 0.2f, progress);
		}

		public override void Update(Player player, ref int buffIndex)
		{
			float progress = player.GetModPlayer<LunaticFormPlayer>().PoolProgress;

			player.lifeRegen += RegenBonus(progress);
			player.statDefense += DefenseBonus(progress);
			player.endurance += Endurance(progress);

			// Sparks rise from a ring around the player, like life being drawn upward.
			if (Main.rand.NextBool(4))
			{
				Vector2 spawn = player.Center + Main.rand.NextVector2CircularEdge(30f, 12f) + new Vector2(0f, 18f);
				int type = Main.rand.NextBool(3) ? DustID.PurpleTorch : DustID.IceTorch;

				Dust dust = Dust.NewDustPerfect(spawn, type, new Vector2(0f, Main.rand.NextFloat(-3.5f, -1.5f)), 0, Color.White, Main.rand.NextFloat(1f, 1.5f));
				dust.noGravity = true;
				dust.fadeIn = 1.2f;
			}

			Lighting.AddLight(player.Center, 0.15f, 0.45f, 0.2f);
		}

		public override void ModifyBuffText(ref string buffName, ref string tip, ref int rare)
		{
			float progress = Main.LocalPlayer.GetModPlayer<LunaticFormPlayer>().PoolProgress;
			tip = Language.GetTextValue("Mods.LunaticMovset.Buffs.LunarRenewal.Stats", RegenBonus(progress) / 2, DefenseBonus(progress), (Endurance(progress) * 100f).ToString("0"));
		}
	}
}
