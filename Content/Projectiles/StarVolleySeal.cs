using System.Collections.Generic;
using LunaticMovset.Common;
using LunaticMovset.Content.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Projectiles
{
	// Supernova - Stars Volley: a great seal opens behind the star and pours out a storm
	// of hunting stars. It follows the star while it flies and closes if the star
	// collapses. Projectile.damage is what each star deals.
	public class StarVolleySeal : ModProjectile
	{
		public const int LifeTicks = 100;

		private const int OpenTicks = 12;
		private const int CloseTicks = 12;
		private const int VolleyInterval = 2;
		private const int MinStarsPerVolley = 3;
		private const int MaxStarsPerVolley = 5;
		private const float OuterRadius = 280f;
		private const float InnerRadius = 190f;
		private const float StarLaunchSpeed = 11f;

		private static readonly Color OuterColor = CosmicPalette.Teal;
		private static readonly Color InnerColor = CosmicPalette.Magenta;

		// Drawn procedurally; the sprite only satisfies the texture every projectile needs.
		public override string Texture => "LunaticMovset/Content/Assets/Utils/Ritual/Misc_RitualOuter";

		private int Age => LifeTicks - Projectile.timeLeft;

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = LifeTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;

			// Hidden from the normal pass so it can be drawn behind the star (see DrawBehind).
			Projectile.hide = true;
		}

		public override void AI()
		{
			Player owner = Main.player[Projectile.owner];
			LunaticFormPlayer modPlayer = owner.GetModPlayer<LunaticFormPlayer>();

			if (!owner.active || owner.dead || !modPlayer.SupernovaRoaming)
			{
				Projectile.Kill();
				return;
			}

			Projectile.Center = owner.Center;
			Projectile.velocity = Vector2.Zero;

			if (Age == 0)
			{
				SoundEngine.PlaySound(SoundID.Item105 with { Pitch = -0.3f }, Projectile.Center);
				SpellDistortionSystem.AddPulse(Projectile.Center, OuterRadius * 2f, 26f, 22, OuterColor, 0.3f);
			}

			bool volleying = Age >= OpenTicks && Projectile.timeLeft > CloseTicks;

			if (volleying && Age % VolleyInterval == 0 && Projectile.owner == Main.myPlayer)
			{
				int count = (int)MathHelper.Lerp(MinStarsPerVolley, MaxStarsPerVolley, modPlayer.PoolProgress);
				Volley(count);
			}

			Lighting.AddLight(Projectile.Center, new Vector3(0.4f, 0.8f, 1f) * Opacity);
		}

		// Stars leave from random points on the outer ring, flung outward.
		private void Volley(int count)
		{
			for (int i = 0; i < count; i++)
			{
				Vector2 direction = Main.rand.NextVector2Unit();
				Vector2 spawn = Projectile.Center + direction * OuterRadius * Main.rand.NextFloat(0.75f, 0.9f);
				Vector2 velocity = direction.RotatedByRandom(0.4f) * StarLaunchSpeed * Main.rand.NextFloat(0.8f, 1.2f);

				Projectile.NewProjectile(Projectile.GetSource_FromThis(), spawn, velocity, ModContent.ProjectileType<SealStar>(), Projectile.damage, 1f, Projectile.owner, 1f);
			}

			if (Main.rand.NextBool(3))
			{
				SoundEngine.PlaySound(SoundID.Item9 with { Volume = 0.6f }, Projectile.Center);
			}
		}

		private float Opacity
		{
			get
			{
				float open = MathHelper.Clamp(Age / (float)OpenTicks, 0f, 1f);
				float close = MathHelper.Clamp(Projectile.timeLeft / (float)CloseTicks, 0f, 1f);
				return MathHelper.Min(open, close);
			}
		}

		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
		{
			behindProjectiles.Add(index);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			Vector2 center = Projectile.Center - Main.screenPosition;
			float opacity = Opacity;
			float open = 1f - (1f - opacity) * (1f - opacity);
			float spin = Age * 0.03f;

			ProceduralTextures.Draw(ProceduralTextures.Glow, center, ProceduralTextures.Additive(OuterColor) * (0.35f * opacity), OuterRadius * 2.6f * open);
			CosmicFill.Begin();
			CosmicFill.Shape(ProceduralTextures.Glow, center, Color.White * (0.5f * opacity), OuterRadius * 2f * open);
			CosmicFill.End();

			MagicCircle.Draw(center, OuterRadius * open, OuterColor, InnerColor, CosmicPalette.Gold, spin, opacity, points: 8);
			MagicCircle.Draw(center, InnerRadius * open, InnerColor, CosmicPalette.Violet, CosmicPalette.Star, -spin * 1.4f, 0.8f * opacity, points: 5);

			return false;
		}
	}
}
