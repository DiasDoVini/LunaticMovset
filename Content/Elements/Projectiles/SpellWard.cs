using System;
using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements.Projectiles
{
	// A ring of the element circling the mage: it destroys the hostile projectiles that
	// cross it and hurts enemies it touches, until it has soaked up enough shots or runs
	// out of time. ai[0] is the element and ai[1] the duration.
	public class SpellWard : ElementProjectile
	{
		private const float Radius = 88f;
		private const float Band = 30f;
		private const int Orbs = 6;
		private const int FadeTicks = 20;
		private const float MinCapacity = 15f;
		private const float MaxCapacity = 45f;

		protected override Element Element => ElementPalette.FromAi(Projectile.ai[0]);

		private int Age => (int)Projectile.localAI[0];

		private int absorbed;

		private float Opacity => MathHelper.Min(MathHelper.Clamp(Age / (float)FadeTicks, 0f, 1f), MathHelper.Clamp(Projectile.timeLeft / (float)FadeTicks, 0f, 1f));

		// Stone holds twice as much.
		private float Capacity => MathHelper.Lerp(MinCapacity, MaxCapacity, Form.Power.PoolProgress) * (Element == Element.Earth ? 2f : 1f);

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 600;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 20;
		}

		public override void AI()
		{
			if (Age == 0)
			{
				Projectile.timeLeft = Projectile.ai[1] > 0f ? (int)Projectile.ai[1] : 600;
				SoundEngine.PlaySound(SoundID.Item29 with { Pitch = -0.2f }, Projectile.Center);
				KillOtherWards();
			}

			Projectile.localAI[0]++;

			if (!OwnerInForm)
			{
				Projectile.Kill();
				return;
			}

			Projectile.Center = Owner.Center;
			Block();

			Lighting.AddLight(Projectile.Center, Palette.Hot.ToVector3() * 0.6f * Opacity);
		}

		// Only one ward at a time; a new cast replaces the old.
		private void KillOtherWards()
		{
			foreach (Projectile other in Main.ActiveProjectiles)
			{
				if (other.whoAmI != Projectile.whoAmI && other.owner == Projectile.owner && other.type == Projectile.type)
				{
					other.Kill();
				}
			}
		}

		private void Block()
		{
			foreach (Projectile other in Main.ActiveProjectiles)
			{
				if (!other.hostile || other.damage <= 0 || other.width > 90 || other.height > 90)
				{
					continue;
				}

				float distance = Vector2.Distance(other.Center, Projectile.Center);

				if (distance > Radius + Band || distance < Radius - Band * 2f)
				{
					continue;
				}

				for (int i = 0; i < 8; i++)
				{
					Dust dust = Dust.NewDustPerfect(other.Center, ElementDust, Main.rand.NextVector2Circular(4f, 4f), 0, Color.White, 1.4f);
					dust.noGravity = true;
				}

				SoundEngine.PlaySound(SoundID.Item10 with { Volume = 0.5f, Pitch = 0.3f }, other.Center);

				if (!Absorb(other))
				{
					continue;
				}

				if (++absorbed >= Capacity)
				{
					SpellDistortionSystem.AddPulse(Projectile.Center, Radius * 3f, 18f, 18, Palette.Hot, 0.2f);
					SoundEngine.PlaySound(SoundID.Shatter, Projectile.Center);
					Projectile.Kill();
					return;
				}
			}
		}

		// What each element's ward does with a shot it catches. Returns false when the shot
		// was turned back rather than spent, so it does not count against the ward.
		private bool Absorb(Projectile shot)
		{
			Vector2 at = shot.Center;
			bool mine = Projectile.owner == Main.myPlayer;

			switch (Element)
			{
				case Element.Air:
				case Element.Vortex:
					// Turned back on whoever fired it.
					shot.hostile = false;
					shot.friendly = true;
					shot.velocity = -shot.velocity;
					shot.netUpdate = true;
					return false;

				case Element.Fire:
				case Element.Solar:
					if (mine)
					{
						Projectile.NewProjectile(Projectile.GetSource_FromThis(), at, Vector2.Zero, ModContent.ProjectileType<ElementBlast>(), Projectile.damage, 4f, Projectile.owner, (float)Element, 70f);
					}

					break;

				case Element.Water:
				case Element.Light:
				case Element.Blood:
					if (mine)
					{
						Owner.Heal(Element == Element.Water ? 2 : 4);
					}

					break;

				case Element.Lightning:
					if (mine && Chain.Nearest(at, 450f) is NPC struck)
					{
						Chain.Arc(Owner, at, struck.Center, Projectile.damage, Element.Lightning);
					}

					break;

				case Element.Void:
					FireBack(at, Spellbook.SmallVoid);
					break;

				case Element.Dark:
					FireBack(at, Spellbook.ShadowBolt);
					break;

				case Element.Ice:
					FireBack(at, Spellbook.IceShardBolt);
					break;

				case Element.Nebula:
					FireBack(at, Spellbook.MindOrb);
					break;

				case Element.Stardust:
					FireBack(at, Spellbook.StarBolt);
					break;
			}

			shot.Kill();
			return true;
		}

		// Answers a caught shot with one of the element's own, at the nearest enemy.
		private void FireBack(Vector2 from, BoltSpec spec)
		{
			if (Projectile.owner != Main.myPlayer || Chain.Nearest(from, 700f) is not NPC target)
			{
				return;
			}

			Vector2 velocity = (target.Center - from).SafeNormalize(Vector2.UnitX) * 14f;
			Projectile.NewProjectile(Projectile.GetSource_FromThis(), from, velocity, ModContent.ProjectileType<SpellBolt>(), Projectile.damage, 3f, Projectile.owner, spec.Id);
		}

		private Vector2 OrbPosition(int i)
		{
			float angle = Age * 0.05f + MathHelper.TwoPi * i / Orbs;
			return Projectile.Center + angle.ToRotationVector2() * Radius;
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			for (int i = 0; i < Orbs; i++)
			{
				if (targetHitbox.Intersects(Utils.CenteredRectangle(OrbPosition(i), new Vector2(36f))))
				{
					return true;
				}
			}

			return false;
		}

		public override bool PreDraw(ref Color lightColor)
		{
			ElementPalette palette = Palette;
			Vector2 center = Projectile.Center - Main.screenPosition;
			float opacity = Opacity;
			float health = 1f - absorbed / Capacity;

			ProceduralTextures.Draw(ProceduralTextures.PhotonRing, center, Glow(palette.Cool) * (0.5f * opacity), Radius * 2f, Age * 0.02f);
			ProceduralTextures.Draw(ProceduralTextures.Shell, center, Glow(palette.Hot) * (0.15f * opacity * health), Radius * 2f);

			for (int i = 0; i < Orbs; i++)
			{
				Vector2 at = OrbPosition(i) - Main.screenPosition;

				if (Element == Element.Earth)
				{
					Stone.DrawRock(at, 13f, Age * 0.05f + i, lightColor * opacity);
				}
				else
				{
					ProceduralFx.DrawOrb(at, 10f, palette.Hot, palette.Cool, palette.Core, Age + i * 10, opacity: opacity);
				}
			}

			return false;
		}
	}
}
