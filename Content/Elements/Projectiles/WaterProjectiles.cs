using System;
using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements.Projectiles
{
	// A pressurised bubble of water that soaks and slows what it hits.
	public class WaterBolt : ElementProjectile
	{
		private const float Radius = 8f;
		private const float SlowFactor = 0.6f;

		protected override Element Element => Element.Water;

		public override void SetStaticDefaults()
		{
			ProjectileID.Sets.TrailCacheLength[Type] = 6;
			ProjectileID.Sets.TrailingMode[Type] = 0;
		}

		public override void SetDefaults()
		{
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = 1;
			Projectile.timeLeft = 120;
			Projectile.ignoreWater = true;
		}

		public override void AI()
		{
			Projectile.localAI[0]++;
			Lighting.AddLight(Projectile.Center, Palette.Hot.ToVector3() * 0.5f);

			if (Main.rand.NextBool(3))
			{
				Dust dust = Dust.NewDustPerfect(Projectile.Center, DustID.Water, -Projectile.velocity * 0.1f, 0, Color.White, 1f);
				dust.noGravity = true;
			}
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.AddBuff(ModContent.BuffType<Buffs.Soaked>(), 300);

			if (!target.boss)
			{
				target.velocity *= SlowFactor;
			}
		}

		public override void OnKill(int timeLeft)
		{
			SoundEngine.PlaySound(SoundID.Item86 with { Volume = 0.5f }, Projectile.Center);
			DustBurst(10, 3f, 1.3f);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			ElementPalette palette = Palette;

			for (int i = Projectile.oldPos.Length - 1; i > 0; i--)
			{
				if (Projectile.oldPos[i] == Vector2.Zero)
				{
					continue;
				}

				float fade = 1f - i / (float)Projectile.oldPos.Length;
				Vector2 position = Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition;
				ProceduralTextures.Draw(ProceduralTextures.Glow, position, Glow(palette.Hot) * (0.4f * fade), Radius * 3f * fade);
			}

			Vector2 center = Projectile.Center - Main.screenPosition;
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(palette.Hot) * 0.5f, Radius * 3.5f);
			Spellbook.BubbleArt.Draw(center, 0, Projectile.localAI[0] * 0.05f, Color.White, 1f);
			return false;
		}
	}

	// A whirlpool that drags enemies into its eye and grinds them. ai[0] is how long it
	// lasts.
	public class Whirlpool : ElementProjectile
	{
		private const float Radius = 260f;
		private const float Pull = 0.9f;
		private const int FadeTicks = 20;

		protected override Element Element => Element.Water;

		private int Duration => Projectile.ai[0] > 0f ? (int)Projectile.ai[0] : 300;

		private int Age => (int)Projectile.localAI[0];

		private float Opacity => MathHelper.Min(MathHelper.Clamp(Age / (float)FadeTicks, 0f, 1f), MathHelper.Clamp(Projectile.timeLeft / (float)FadeTicks, 0f, 1f));

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 300;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 10;
		}

		public override void AI()
		{
			if (Age == 0)
			{
				Projectile.timeLeft = Duration;
				SoundEngine.PlaySound(SoundID.Item84, Projectile.Center);
			}

			Projectile.localAI[0]++;
			Projectile.velocity = Vector2.Zero;

			foreach (NPC npc in Main.ActiveNPCs)
			{
				if (npc.friendly || npc.boss || npc.knockBackResist <= 0f || npc.dontTakeDamage)
				{
					continue;
				}

				Vector2 toCenter = Projectile.Center - npc.Center;
				float distance = toCenter.Length();

				if (distance > Radius || distance < 10f)
				{
					continue;
				}

				// Pulled in and swung around, like debris in a drain.
				Vector2 inward = toCenter / distance;
				Vector2 around = inward.RotatedBy(MathHelper.PiOver2);
				npc.velocity += (inward * Pull + around * Pull * 0.8f) * (1f - distance / Radius) * npc.knockBackResist;
			}

			for (int i = 0; i < 3; i++)
			{
				Vector2 spawn = Projectile.Center + Main.rand.NextVector2CircularEdge(Radius, Radius) * Main.rand.NextFloat(0.3f, 1f);
				Vector2 velocity = (Projectile.Center - spawn).SafeNormalize(Vector2.Zero).RotatedBy(1.1f) * 6f;
				Dust dust = Dust.NewDustPerfect(spawn, DustID.Water, velocity, 0, Color.White, 1.3f);
				dust.noGravity = true;
			}

			SpellDistortionSystem.Add(Projectile.Center, Radius, 1.2f * Opacity, DistortionKind.Swirl, 0f, Palette.Hot, 0.1f * Opacity);
			Lighting.AddLight(Projectile.Center, Palette.Hot.ToVector3() * Opacity);
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			Vector2 closest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());
			return Vector2.Distance(closest, Projectile.Center) <= Radius * 0.55f;
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.AddBuff(ModContent.BuffType<Buffs.Soaked>(), 300);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			ElementPalette palette = Palette;
			Vector2 center = Projectile.Center - Main.screenPosition;
			float opacity = Opacity;
			float spin = Age * 0.12f;

			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Glow(palette.Cool) * (0.5f * opacity), Radius * 2.2f);

			// Rings of water spinning faster toward the eye, with streaks swept around them.
			for (int i = 0; i < 5; i++)
			{
				float size = 1f - i * 0.17f;
				Color ring = Color.Lerp(palette.Cool, palette.Hot, i / 4f);
				ProceduralTextures.DrawTilted(ProceduralTextures.PhotonRing, center, Glow(ring) * (0.7f * opacity), Radius * 2f * size, 0.75f, spin * (1f + i * 0.5f));
			}

			for (int i = 0; i < 8; i++)
			{
				float angle = spin * 1.3f + MathHelper.TwoPi * i / 8f;
				Vector2 at = center + angle.ToRotationVector2() * Radius * 0.55f;
				ProceduralTextures.DrawStretched(ProceduralTextures.Glow, at, Glow(palette.Core) * (0.5f * opacity), Radius * 0.6f, 10f, angle + MathHelper.PiOver2);
			}

			ProceduralTextures.Draw(ProceduralTextures.Disc, center, new Color(10, 25, 60) * (0.8f * opacity), Radius * 0.35f);
			ProceduralTextures.Draw(ProceduralTextures.PhotonRing, center, Glow(palette.Core) * opacity, Radius * 0.4f);

			return false;
		}
	}

	// Tsunami: a wall of water rolling across the screen along its velocity, sweeping
	// enemies before it.
	public class TsunamiWave : ElementProjectile
	{
		public const float Height = 900f;
		private const float Width = 220f;
		private const float Carry = 18f;
		private const int LifeTicks = 150;
		private const int FadeTicks = 20;

		protected override Element Element => Element.Water;

		private int Age => LifeTicks - Projectile.timeLeft;

		private float Opacity => MathHelper.Min(MathHelper.Clamp(Age / (float)FadeTicks, 0f, 1f), MathHelper.Clamp(Projectile.timeLeft / (float)FadeTicks, 0f, 1f));

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = LifeTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 20;
		}

		public override void AI()
		{
			if (Age == 0)
			{
				SoundEngine.PlaySound(SoundID.Item66 with { Pitch = -0.6f, Volume = 1.2f }, Projectile.Center);
			}

			Rectangle wall = Hitbox();

			foreach (NPC npc in Main.ActiveNPCs)
			{
				if (!npc.friendly && !npc.boss && npc.knockBackResist > 0f && npc.Hitbox.Intersects(wall))
				{
					npc.velocity.X = Projectile.velocity.X * npc.knockBackResist + Math.Sign(Projectile.velocity.X) * Carry * 0.2f;
				}
			}

			for (int i = 0; i < 12; i++)
			{
				Vector2 spawn = Projectile.Center + new Vector2(Main.rand.NextFloat(-Width, Width) * 0.5f, Main.rand.NextFloat(-Height, Height) * 0.5f);
				Dust dust = Dust.NewDustPerfect(spawn, DustID.Water, new Vector2(Projectile.velocity.X * 0.6f, Main.rand.NextFloat(-4f, 1f)), 0, Color.White, 1.6f);
				dust.noGravity = true;
			}

			SpellDistortionSystem.Add(Projectile.Center, Width * 0.8f, 8f, DistortionKind.Beam, 0f, Palette.Hot, 0.2f * Opacity, -MathHelper.PiOver2, Height * 0.5f);
			SpellDistortionSystem.Add(Projectile.Center, Width * 0.8f, 8f, DistortionKind.Beam, 0f, Palette.Hot, 0.2f * Opacity, MathHelper.PiOver2, Height * 0.5f);

			for (float y = -Height / 2f; y < Height / 2f; y += 120f)
			{
				Lighting.AddLight(Projectile.Center + new Vector2(0f, y), Palette.Hot.ToVector3() * Opacity);
			}
		}

		private Rectangle Hitbox()
		{
			return Utils.CenteredRectangle(Projectile.Center, new Vector2(Width, Height));
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			return targetHitbox.Intersects(Hitbox());
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.AddBuff(ModContent.BuffType<Buffs.Soaked>(), 600);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			ElementPalette palette = Palette;
			Vector2 center = Projectile.Center - Main.screenPosition;
			float opacity = Opacity;
			float direction = Math.Sign(Projectile.velocity.X);
			float time = Age * 0.15f;

			// The body of the wave: a tall wall of water with a deep glow behind it.
			ProceduralTextures.DrawStretched(ProceduralTextures.Glow, center - new Vector2(direction * Width * 0.3f, 0f), Glow(palette.Cool) * (0.5f * opacity), Width * 2.2f, Height * 1.1f, 0f);
			ProceduralFx.DrawBeam(center + new Vector2(0f, Height / 2f), -Vector2.UnitY, Height, Width, palette.Hot, palette.Core, Age, opacity);

			// A curling crest of foam running along the leading edge.
			for (int i = 0; i < 14; i++)
			{
				float y = -Height / 2f + Height * i / 13f;
				float wobble = (float)Math.Sin(time + i * 0.9f) * 18f;
				Vector2 at = center + new Vector2(direction * (Width * 0.45f + wobble), y);
				ProceduralTextures.Draw(ProceduralTextures.Glow, at, Glow(palette.Core) * (0.6f * opacity), 70f);
			}

			return false;
		}
	}
}
