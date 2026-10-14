using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Projectiles
{
	// The vortex world anchors a charged field that keeps shocking whatever stands in it.
	public class VortexStorm : ModProjectile
	{
		public const int LifeTicks = 480;

		private const float ZoneRadius = 640f;
		private const float PlanetDiameter = 110f;
		private const int StrikeInterval = 18;
		private const int FadeTicks = 20;

		private Asset<Texture2D> bolt;
		private Asset<Texture2D> flash;

		private float flashAlpha;
		private Vector2 flashOffset;

		// ai[0]: how long the field lasts, scaled by the caster; LifeTicks if unset.
		private int Duration => Projectile.ai[0] > 0f ? (int)Projectile.ai[0] : LifeTicks;

		public override void OnSpawn(IEntitySource source)
		{
			Projectile.timeLeft = Duration;
		}

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = true;
			Projectile.hostile = false;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = LifeTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = StrikeInterval;
		}

		public override void AI()
		{
			Projectile.velocity = Vector2.Zero;

			if (flashAlpha > 0f)
			{
				flashAlpha -= 0.08f;
			}

			if (Projectile.timeLeft % StrikeInterval == 0)
			{
				Strike();
			}

			ArcDust();
			Lighting.AddLight(Projectile.Center, 0.2f, 0.8f, 0.6f);

			// The whole zone slowly turns like the eye of a storm.
			SpellDistortionSystem.Add(Projectile.Center, ZoneRadius, 0.7f * Opacity(), DistortionKind.Swirl, 0f, StormColor, 0.08f * Opacity());
		}

		private static readonly Color StormColor = new Color(80, 255, 200);

		private void Strike()
		{
			flashAlpha = 1f;
			flashOffset = Main.rand.NextVector2Circular(ZoneRadius * 0.55f, ZoneRadius * 0.4f);
			SoundEngine.PlaySound(SoundID.Item93, Projectile.Center);

			// Each lightning strike cracks the air where it lands.
			SpellDistortionSystem.AddPulse(Projectile.Center + flashOffset, 200f, 13f, 16, StormColor, 0.15f);
		}

		private void ArcDust()
		{
			for (int i = 0; i < 7; i++)
			{
				Vector2 spawn = Projectile.Center + Main.rand.NextVector2Circular(ZoneRadius, ZoneRadius);
				Dust dust = Dust.NewDustPerfect(spawn, DustID.Vortex, Vector2.Zero, 0, Color.White, Main.rand.NextFloat(1f, 1.7f));
				dust.noGravity = true;
				dust.velocity = Main.rand.NextVector2Circular(2.5f, 2.5f);
			}
		}

		private float Opacity()
		{
			int age = Duration - Projectile.timeLeft;
			float growth = MathHelper.Clamp(age / (float)FadeTicks, 0f, 1f);
			float decay = MathHelper.Clamp(Projectile.timeLeft / (float)FadeTicks, 0f, 1f);

			return MathHelper.Min(growth, decay);
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			return targetHitbox.Intersects(Utils.CenteredRectangle(Projectile.Center, new Vector2(ZoneRadius * 2f)));
		}

		public override bool PreDraw(ref Color lightColor)
		{
			bolt ??= ModContent.Request<Texture2D>("LunaticMovset/Content/Assets/Utils/VortexSky/Misc_LightningBolt", AssetRequestMode.ImmediateLoad);
			flash ??= ModContent.Request<Texture2D>("LunaticMovset/Content/Assets/Utils/VortexSky/Misc_LightningFlash", AssetRequestMode.ImmediateLoad);

			float opacity = Opacity();

			if (opacity <= 0f)
			{
				return false;
			}

			Vector2 screenCenter = Projectile.Center - Main.screenPosition;

			if (flashAlpha > 0f)
			{
				Vector2 boltCenter = screenCenter + flashOffset;
				float boltScale = ZoneRadius * 1.5f / bolt.Height();

				Main.EntitySpriteDraw(flash.Value, boltCenter, null, Color.White * (flashAlpha * 0.6f * opacity), 0f, flash.Size() / 2f, boltScale, SpriteEffects.None, 0);
				Main.EntitySpriteDraw(bolt.Value, boltCenter, null, Color.White * (flashAlpha * opacity), 0f, bolt.Size() / 2f, boltScale, SpriteEffects.None, 0);
			}

			Texture2D planet = TextureAssets.Projectile[Type].Value;
			float spin = (Duration - Projectile.timeLeft) * 0.015f;

			Main.EntitySpriteDraw(planet, screenCenter, null, Color.White * opacity, spin, planet.Size() / 2f, PlanetDiameter / planet.Width, SpriteEffects.None, 0);

			return false;
		}
	}
}
