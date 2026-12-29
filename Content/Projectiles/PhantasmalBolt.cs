using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Projectiles
{
	// The small skull bolt the cultist and his illusions throw, filled with his night sky.
	public class PhantasmalBolt : ModProjectile
	{
		// Uses the game's own Phantasmal Bolt sprite, loaded at runtime (frame 0 of 5); nothing is shipped with the mod.
		public override string Texture => "Terraria/Images/Projectile_462";

		public override void SetDefaults()
		{
			Projectile.width = 22;
			Projectile.height = 24;
			Projectile.friendly = true;
			Projectile.hostile = false;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = 1;
			Projectile.timeLeft = 210;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.scale = 0.7f;
		}

		public override void AI()
		{
			Projectile.rotation += 0.24f;
			Lighting.AddLight(Projectile.Center, 0.4f, 0.15f, 0.5f);

			if (Main.rand.NextBool(3))
			{
				Dust dust = Dust.NewDustPerfect(Projectile.Center, CosmicPalette.Dust(Projectile.identity + (int)Projectile.localAI[0]++), Vector2.Zero, 0, Color.White, 0.9f);
				dust.noGravity = true;
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Texture2D texture = TextureAssets.Projectile[Type].Value;

			Vector2 center = Projectile.Center - Main.screenPosition;
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, ProceduralTextures.Additive(CosmicPalette.Nebula(Projectile.identity * 0.7f)) * 0.6f, 44f);

			CosmicFill.Begin();
			Rectangle frame = new Rectangle(0, 0, texture.Width, texture.Height / 5);
			CosmicFill.Draw(texture, center, frame, Color.White, Projectile.rotation, frame.Size() / 2f, Projectile.scale);
			CosmicFill.End();

			return false;
		}
	}
}
