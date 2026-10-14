using System;
using LunaticMovset.Common;
using LunaticMovset.Content.Buffs;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Players
{
	// Magic circles turning behind the player for as long as a ward buff lasts, and the
	// circle left behind by a teleport. They are queued into the player's draw cache so
	// they sit behind the body.
	public class BuffAuraLayer : PlayerDrawLayer
	{
		// The cultist sprite is taller than the hitbox and sits on its feet, so its
		// visual centre is a little above the hitbox centre.
		private const float BodyCentreOffset = 8f;

		private static readonly Color RenewalColor = CosmicPalette.Teal;
		private static readonly Color FrenzyColor = CosmicPalette.EclipseHot;
		private static readonly Color FrenzyCoreColor = CosmicPalette.EclipseEdge;
		private static readonly Color TeleportColor = CosmicPalette.Violet;
		private static readonly Color TeleportEchoColor = CosmicPalette.Magenta;

		public override Position GetDefaultPosition()
		{
			return PlayerDrawLayers.BeforeFirstVanillaLayer;
		}

		public override bool GetDefaultVisibility(PlayerDrawSet drawInfo)
		{
			Player player = drawInfo.drawPlayer;

			if (player.GetModPlayer<LunaticFormPlayer>().CastingSupernova)
			{
				return false;
			}

			return player.HasBuff<LunarRenewal>() || player.HasBuff<LunarFrenzy>() || player.GetModPlayer<LunaticFormPlayer>().TeleportGlow > 0;
		}

		protected override void Draw(ref PlayerDrawSet drawInfo)
		{
			if (drawInfo.shadow != 0f)
			{
				return;
			}

			Player player = drawInfo.drawPlayer;
			Vector2 center = player.Center - Main.screenPosition - new Vector2(0f, BodyCentreOffset);
			center = new Vector2((int)center.X, (int)center.Y);
			float time = Main.GameUpdateCount;
			Action<DrawData> emit = drawInfo.DrawDataCache.Add;

			if (player.HasBuff<LunarRenewal>())
			{
				// A slow, breathing circle: calm, like the healing it represents.
				float pulse = 0.75f + 0.25f * (float)Math.Sin(time * 0.08f);
				MagicCircle.Draw(emit, center, 60f * (0.95f + 0.05f * pulse), RenewalColor, time * 0.012f, 0.6f * pulse, 5);
			}

			int glow = player.GetModPlayer<LunaticFormPlayer>().TeleportGlow;

			if (glow > 0)
			{
				// The circle snaps open behind the cultist on arrival, then fades while a
				// fainter echo keeps expanding outward.
				float remaining = glow / (float)LunaticFormPlayer.TeleportGlowMax;
				float opened = 1f - remaining;
				float radius = MathHelper.Lerp(35f, 60f, 1f - (1f - opened) * (1f - opened));

				MagicCircle.Draw(emit, center, radius, TeleportColor, opened * 2f, remaining, 6);
				MagicCircle.Draw(emit, center, radius * (1f + opened * 0.9f), TeleportEchoColor, -opened, remaining * 0.45f, 6);
			}

			if (player.HasBuff<LunarFrenzy>())
			{
				// Two circles spinning hard against each other, flickering like a flame.
				float flicker = 0.7f + 0.3f * (float)Math.Sin(time * 0.35f);
				MagicCircle.Draw(emit, center, 48f, FrenzyColor, time * 0.06f, 0.65f * flicker, 8);
				MagicCircle.Draw(emit, center, 34f, FrenzyCoreColor, -time * 0.09f, 0.45f * flicker, 3);
			}
		}
	}
}
