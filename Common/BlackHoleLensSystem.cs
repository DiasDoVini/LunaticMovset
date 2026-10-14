using System.Collections.Generic;
using LunaticMovset.Content.Players;
using LunaticMovset.Content.Projectiles;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Graphics.Effects;
using Terraria.Graphics.Shaders;
using Terraria.ModLoader;
using Terraria.UI;

namespace LunaticMovset.Common
{
	// Registers the gravitational lens screen filter, and switches it off once no black
	// hole remains. A hole can vanish without dying (leaving the world, for one), which
	// would otherwise leave the screen warped.
	public class BlackHoleLensSystem : ModSystem
	{
		public override void Load()
		{
			if (Main.dedServ)
			{
				return;
			}

			Asset<Effect> lens = ModContent.Request<Effect>("LunaticMovset/Assets/Effects/GravitationalLens", AssetRequestMode.ImmediateLoad);
			Filters.Scene[BlackHole.DistortionFilter] = new Filter(new ScreenShaderData(lens, "LensPass"), EffectPriority.VeryHigh);
		}

		// The lens traces the hole's shadow over everything drawn behind it, the cultist
		// included, so he is drawn again on top: the filter has already run by the time the
		// interface layers are drawn.
		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			layers.Insert(0, new LegacyGameInterfaceLayer("LunaticMovset: Black Hole Caster", () =>
			{
				if (BlackHole.DistortionOwned)
				{
					DrawCastersOverLens();
				}

				return true;
			}, InterfaceScaleType.Game));
		}

		private static void DrawCastersOverLens()
		{
			int type = ModContent.ProjectileType<BlackHole>();

			foreach (Projectile projectile in Main.ActiveProjectiles)
			{
				if (projectile.type != type)
				{
					continue;
				}

				Player owner = Main.player[projectile.owner];
				LunaticFormPlayer modPlayer = owner.GetModPlayer<LunaticFormPlayer>();

				if (owner.active && !owner.dead && modPlayer.Transformed && !modPlayer.CastingSupernova)
				{
					CultistBodyLayer.DrawOverlay(Main.spriteBatch, owner);
				}
			}
		}

		public override void PostUpdateProjectiles()
		{
			if (Main.dedServ || !BlackHole.DistortionOwned)
			{
				return;
			}

			// Both the black hole and the supernova's collapse drive the lens.
			int holeType = ModContent.ProjectileType<BlackHole>();
			int novaType = ModContent.ProjectileType<Supernova>();

			foreach (Projectile projectile in Main.ActiveProjectiles)
			{
				if (projectile.type == holeType || projectile.type == novaType)
				{
					return;
				}
			}

			Release();
		}

		public override void OnWorldUnload()
		{
			if (BlackHole.DistortionOwned)
			{
				Release();
			}
		}

		private static void Release()
		{
			if (!Main.dedServ)
			{
				Filters.Scene.Deactivate(BlackHole.DistortionFilter);
			}

			BlackHole.DistortionOwned = false;
		}
	}
}
