using System;
using LunaticMovset.Common;
using LunaticMovset.Content.Buffs;
using LunaticMovset.Content.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Projectiles
{
	// A star called out of a seal. It flies outward for a moment, then hunts the nearest
	// enemy, leaving it confused and weakened. ai[0] picks the palette: 0 the ritual's
	// magenta, 1 the supernova's cyan.
	public class SealStar : ModProjectile
	{
		public const int LifeTicks = 300;

		private const int LaunchTicks = 14;
		private const float LaunchDrag = 0.9f;
		private const float HuntSpeed = 16f;
		private const float TurnRate = 0.14f;
		private const float TargetRange = 1400f;
		private const float StarSize = 30f;
		private const int FadeTicks = 12;
		private const int ConfusedTicks = 180;
		private const int WeaknessTicks = 300;

		// The ritual's stars each take a colour of the night sky.
		private static readonly Color[] RitualColors = { CosmicPalette.Magenta, CosmicPalette.Teal, CosmicPalette.Gold, CosmicPalette.Violet };
		private static readonly Color RitualCore = CosmicPalette.Star;
		private static readonly Color NovaColor = CosmicPalette.Teal;
		private static readonly Color NovaCore = CosmicPalette.Star;

		// Drawn procedurally; the sprite only satisfies the texture every projectile needs.
		public override string Texture => "LunaticMovset/Content/Assets/Utils/Particle_White_Shine_4_Point_Star";

		private bool Nova => Projectile.ai[0] == 1f;

		private Color Tint => Nova ? NovaColor : RitualColors[Projectile.identity % RitualColors.Length];

		private Color Core => Nova ? NovaCore : RitualCore;

		private int Age => (int)Projectile.localAI[0];

		public override void SetStaticDefaults()
		{
			ProjectileID.Sets.TrailCacheLength[Type] = 8;
			ProjectileID.Sets.TrailingMode[Type] = 0;
		}

		public override void SetDefaults()
		{
			Projectile.width = 20;
			Projectile.height = 20;
			Projectile.friendly = true;
			Projectile.hostile = false;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = 1;
			Projectile.timeLeft = LifeTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
		}

		public override void AI()
		{
			Projectile.localAI[0]++;
			Projectile.rotation += 0.2f;

			if (Age <= LaunchTicks)
			{
				// Burst outward from the seal and slow down before turning on a target.
				Projectile.velocity *= LaunchDrag;
			}
			else
			{
				Hunt();
			}

			if (Main.rand.NextBool(4))
			{
				Dust dust = Dust.NewDustPerfect(Projectile.Center, Nova ? DustID.IceTorch : CosmicPalette.Dust(Projectile.identity), -Projectile.velocity * 0.1f, 0, Color.White, 0.9f);
				dust.noGravity = true;
			}

			Color tint = Tint;
			Lighting.AddLight(Projectile.Center, tint.R / 400f, tint.G / 400f, tint.B / 400f);
		}

		private void Hunt()
		{
			NPC target = FindTarget();

			if (target == null)
			{
				// Nothing to chase: keep drifting and slowly build up speed.
				Vector2 drift = Projectile.velocity.SafeNormalize(Main.rand.NextVector2Unit());
				Projectile.velocity = Vector2.Lerp(Projectile.velocity, drift * HuntSpeed * 0.5f, 0.05f);
				return;
			}

			Vector2 desired = (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitX) * HuntSpeed;
			Projectile.velocity = Vector2.Lerp(Projectile.velocity, desired, TurnRate);
		}

		private NPC FindTarget()
		{
			NPC target = null;
			float bestDist = TargetRange;

			foreach (NPC npc in Main.ActiveNPCs)
			{
				if (!npc.CanBeChasedBy(Projectile))
				{
					continue;
				}

				float dist = Vector2.Distance(npc.Center, Projectile.Center);

				if (dist < bestDist)
				{
					bestDist = dist;
					target = npc;
				}
			}

			return target;
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			float duration = Main.player[Projectile.owner].GetModPlayer<LunaticFormPlayer>().DurationScale;

			target.AddBuff(BuffID.Confused, (int)(ConfusedTicks * duration));
			target.AddBuff(ModContent.BuffType<LunarWeakness>(), (int)(WeaknessTicks * duration));
		}

		public override void OnKill(int timeLeft)
		{
			// The volley throws a great many stars, so only some make a sound.
			if (Main.rand.NextBool(3))
			{
				SoundEngine.PlaySound(SoundID.Item9, Projectile.Center);
			}

			for (int i = 0; i < 6; i++)
			{
				Dust dust = Dust.NewDustPerfect(Projectile.Center, Nova ? DustID.IceTorch : CosmicPalette.Dust(Projectile.identity), Main.rand.NextVector2Circular(4f, 4f), 0, Color.White, 1.2f);
				dust.noGravity = true;
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			float fadeIn = MathHelper.Clamp(Age / (float)FadeTicks, 0f, 1f);
			float fadeOut = MathHelper.Clamp(Projectile.timeLeft / (float)FadeTicks, 0f, 1f);
			float opacity = Math.Min(fadeIn, fadeOut);
			Color glow = ProceduralTextures.Additive(Tint);

			// A fading streak along the recent path.
			for (int i = Projectile.oldPos.Length - 1; i > 0; i--)
			{
				if (Projectile.oldPos[i] == Vector2.Zero)
				{
					continue;
				}

				float fade = 1f - i / (float)Projectile.oldPos.Length;
				Vector2 position = Projectile.oldPos[i] + Projectile.Size / 2f - Main.screenPosition;
				ProceduralTextures.Draw(ProceduralTextures.Glow, position, glow * (0.45f * fade * opacity), StarSize * fade);
			}

			Vector2 center = Projectile.Center - Main.screenPosition;
			float pulse = 0.85f + 0.15f * (float)Math.Sin(Age * 0.4f);

			ProceduralTextures.Draw(ProceduralTextures.Glow, center, glow * (0.7f * opacity), StarSize * 1.8f * pulse);

			// A four-point star with a fainter cross turned half a point.
			for (int i = 0; i < 2; i++)
			{
				float angle = Projectile.rotation + MathHelper.PiOver2 * i;
				ProceduralTextures.DrawStretched(ProceduralTextures.Glow, center, ProceduralTextures.Additive(Core) * opacity, StarSize * 1.6f * pulse, StarSize * 0.22f, angle);
				ProceduralTextures.DrawStretched(ProceduralTextures.Glow, center, glow * (0.6f * opacity), StarSize * 0.9f, StarSize * 0.15f, angle + MathHelper.PiOver4);
			}

			ProceduralTextures.Draw(ProceduralTextures.Glow, center, ProceduralTextures.Additive(Core) * opacity, StarSize * 0.5f);

			return false;
		}
	}
}
