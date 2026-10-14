using System;
using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;

namespace LunaticMovset.Content.Elements.Projectiles
{
	public enum ZoneLook
	{
		Field,
		Swirl,
		Cloud,
		Fog,
		Hole,
		Spring,
		Pressure,
	}

	// A lingering area: see SpellZone.
	public sealed class ZoneSpec : SpellSpec
	{
		public ZoneLook Look = ZoneLook.Field;
		public float Radius = 200f;

		// Contact damage inside HitRadius * Radius, every HitCooldown ticks (0 for none).
		public int HitCooldown = 15;
		public float HitRadius = 0.9f;

		// What it does to enemies inside.
		public float Pull;
		public float Swirl;
		public float Slow = 1f;
		public int Debuff;
		public int DebuffTime = 180;
		public int Debuff2;
		public int Debuff2Time = 180;

		// Heals the owner while they stand in it: a share of max life per second.
		public float HealPerSecond;

		// Movement: glued to the cursor while the cast button is held, or to the owner.
		public bool FollowCursor;
		public bool FollowOwner;

		// Bolts that fall inside it: from RainHeight above the centre.
		public BoltSpec Rain;
		public int RainInterval = 4;
		public float RainHeight;
		public float RainSpeed = 12f;
		public float RainRatio = 1f;

		// Strikes on enemies inside: arcs from the centre, or bolts from the sky.
		public int ZapInterval;
		public int ZapCount = 1;
		public float ZapRatio = 1f;
		public bool SkyStrike;

		// Hostile projectiles inside are destroyed, or slowed by this factor each tick.
		public bool ClearProjectiles;
		public float ProjectileSlow = 1f;

		// A burst when it ends, as a share of its damage.
		public float EndBlastRadius;
		public float EndBlastRatio = 1f;

		// Screen grading while it is up (see SpellDistortionSystem.SetBrightness).
		public float Brightness;

		// For the Hole look: the event horizon as a share of the radius.
		public float HoleSize = 0.12f;

		public SoundStyle? StartSound;

		// Gravity: dropped items inside are drawn to the centre, and enemies are forced down.
		public bool PullItems;
		public float DownForce;

		// Share of the damage it deals that heals the owner.
		public float LifeSteal;

		// A sprite drawn across the whole zone instead of the look (clouds, say), when set.
		public SpriteArt Art;

		// When above zero the art is an overlay of this diameter drawn over the look (a
		// portal at the heart of a swirl, say) instead of replacing it.
		public float ArtSize;
	}

	// One class for every lingering spell area, shaped by its ZoneSpec. ai[0] is the spec
	// id, ai[1] the duration and ai[2] the cast slot + 1 for zones that follow the cursor
	// while their button is held.
	public class SpellZone : ElementProjectile
	{
		private const int FadeTicks = 20;
		private const int HealInterval = 30;

		private ZoneSpec Spec => SpecRegistry<ZoneSpec>.Get(Projectile.ai[0]);

		protected override Element Element => Spec.Element;

		private int Duration => Projectile.ai[1] > 0f ? (int)Projectile.ai[1] : 300;

		private int Slot => (int)Projectile.ai[2] - 1;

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
			Projectile.localNPCHitCooldown = 15;
		}

		public override void AI()
		{
			ZoneSpec spec = Spec;

			if (Age == 0)
			{
				Projectile.timeLeft = Duration;
				Projectile.localNPCHitCooldown = Math.Max(1, spec.HitCooldown);
				SoundEngine.PlaySound(spec.StartSound ?? SoundID.Item8, Projectile.Center);
			}

			Projectile.localAI[0]++;

			if (!OwnerInForm)
			{
				Projectile.Kill();
				return;
			}

			Move(spec);
			AffectEnemies(spec);
			AffectProjectiles(spec);

			if (spec.PullItems)
			{
				PullItems(spec);
			}

			if (spec.HealPerSecond > 0f && Projectile.owner == Main.myPlayer && Age % HealInterval == 0 && Vector2.Distance(Owner.Center, Projectile.Center) < spec.Radius)
			{
				int amount = Math.Max(1, (int)(Owner.statLifeMax2 * spec.HealPerSecond * HealInterval / 60f));
				Owner.Heal(amount);
			}

			if (Projectile.owner == Main.myPlayer)
			{
				Rain(spec);
				Zap(spec);
			}

			if (spec.Brightness != 0f)
			{
				SpellDistortionSystem.SetBrightness(spec.Brightness * Opacity);
			}

			float opacity = Opacity;

			if (spec.Look == ZoneLook.Swirl)
			{
				SpellDistortionSystem.Add(Projectile.Center, spec.Radius, 1.2f * opacity, DistortionKind.Swirl, 0f, Palette.Hot, 0.1f * opacity);
			}
			else if (spec.Look == ZoneLook.Hole)
			{
				SpellDistortionSystem.Add(Projectile.Center, spec.Radius * spec.HoleSize * 4f, 1.5f * opacity, DistortionKind.Pinch, 0f, Palette.Cool, 0f);
			}

			Lighting.AddLight(Projectile.Center, Palette.Hot.ToVector3() * opacity * 0.8f);
			Ambience(spec, opacity);
		}

		private void Move(ZoneSpec spec)
		{
			if (spec.FollowOwner)
			{
				Projectile.Center = Owner.Center;
				return;
			}

			if (!spec.FollowCursor || Slot < 0)
			{
				Projectile.velocity = Vector2.Zero;
				return;
			}

			// Lasts while the button stays down, up to its duration, then fades.
			if (!Form.SlotHeld(Slot) && Projectile.owner == Main.myPlayer && Projectile.timeLeft > FadeTicks)
			{
				Projectile.timeLeft = FadeTicks;
				Projectile.netUpdate = true;
			}

			if (Projectile.owner == Main.myPlayer)
			{
				Vector2 wanted = (Main.MouseWorld - Projectile.Center) * 0.2f;

				if (Vector2.Distance(wanted, Projectile.velocity) > 1f)
				{
					Projectile.netUpdate = true;
				}

				Projectile.velocity = wanted;
			}

			Form.PoseBeam(4);
		}

		private void AffectEnemies(ZoneSpec spec)
		{
			foreach (NPC npc in Main.ActiveNPCs)
			{
				if (npc.friendly || npc.dontTakeDamage || npc.lifeMax <= 5)
				{
					continue;
				}

				Vector2 toCenter = Projectile.Center - npc.Center;
				float distance = toCenter.Length();

				if (distance > spec.Radius)
				{
					continue;
				}

				if (spec.Debuff > 0 && Age % 20 == 0)
				{
					npc.AddBuff(spec.Debuff, spec.DebuffTime);
				}

				if (spec.Debuff2 > 0 && Age % 20 == 0)
				{
					npc.AddBuff(spec.Debuff2, spec.Debuff2Time);
				}

				if (npc.boss || npc.knockBackResist <= 0f)
				{
					continue;
				}

				float falloff = 1f - distance / spec.Radius;

				if (spec.Slow < 1f)
				{
					npc.velocity *= spec.Slow;
				}

				if (spec.DownForce > 0f)
				{
					npc.velocity.Y = Math.Min(npc.velocity.Y + spec.DownForce, 18f);
				}

				if (distance > 10f && (spec.Pull != 0f || spec.Swirl != 0f))
				{
					Vector2 inward = toCenter / distance;
					Vector2 around = inward.RotatedBy(MathHelper.PiOver2);
					npc.velocity += (inward * spec.Pull + around * spec.Swirl) * falloff * npc.knockBackResist;
				}
			}
		}

		// Loose items drift into the zone's heart, where the owner can scoop them up.
		private void PullItems(ZoneSpec spec)
		{
			foreach (Item item in Main.ActiveItems)
			{
				Vector2 toCenter = Projectile.Center - item.Center;
				float distance = toCenter.Length();

				if (distance > spec.Radius * 1.3f || distance < 12f)
				{
					continue;
				}

				item.velocity = Vector2.Lerp(item.velocity, toCenter / distance * 9f, 0.12f);
			}
		}

		private void AffectProjectiles(ZoneSpec spec)
		{
			if (!spec.ClearProjectiles && spec.ProjectileSlow >= 1f)
			{
				return;
			}

			foreach (Projectile other in Main.ActiveProjectiles)
			{
				if (!other.hostile || other.damage <= 0 || Vector2.Distance(other.Center, Projectile.Center) > spec.Radius)
				{
					continue;
				}

				if (spec.ClearProjectiles && other.width <= 80 && other.height <= 80)
				{
					other.Kill();
				}
				else if (spec.ProjectileSlow < 1f && other.velocity.Length() > 2f)
				{
					other.velocity *= spec.ProjectileSlow;
				}
			}
		}

		private void Rain(ZoneSpec spec)
		{
			if (spec.Rain == null || Age % spec.RainInterval != 0 || Opacity < 0.5f)
			{
				return;
			}

			Vector2 spawn = Projectile.Center + new Vector2(Main.rand.NextFloat(-spec.Radius, spec.Radius), -spec.RainHeight);
			Vector2 velocity = new Vector2(Main.rand.NextFloat(-1f, 1f), spec.RainSpeed);
			Projectile.NewProjectile(Projectile.GetSource_FromThis(), spawn, velocity, ModContent.ProjectileType<SpellBolt>(), (int)(Projectile.damage * spec.RainRatio), 2f, Projectile.owner, spec.Rain.Id);
		}

		private void Zap(ZoneSpec spec)
		{
			if (spec.ZapInterval <= 0 || Age % spec.ZapInterval != 0)
			{
				return;
			}

			for (int i = 0; i < spec.ZapCount; i++)
			{
				NPC target = RandomTarget(spec.Radius);

				if (target == null)
				{
					return;
				}

				int damage = (int)(Projectile.damage * spec.ZapRatio);

				if (spec.SkyStrike)
				{
					Projectile.NewProjectile(Projectile.GetSource_FromThis(), target.Center, Vector2.Zero, ModContent.ProjectileType<ElementBlast>(), damage, 4f, Projectile.owner, (float)Element, 90f, 1f);
				}
				else
				{
					Chain.Arc(Owner, Projectile.Center, target.Center, damage, Element);
				}
			}
		}

		private NPC RandomTarget(float range)
		{
			NPC chosen = null;
			int seen = 0;

			foreach (NPC npc in Main.ActiveNPCs)
			{
				if (!npc.CanBeChasedBy(Projectile) || Vector2.Distance(npc.Center, Projectile.Center) > range)
				{
					continue;
				}

				// Reservoir sampling: every candidate ends up equally likely.
				seen++;

				if (Main.rand.NextBool(seen))
				{
					chosen = npc;
				}
			}

			return chosen;
		}

		private void Ambience(ZoneSpec spec, float opacity)
		{
			if (!Main.rand.NextBool(spec.Look == ZoneLook.Cloud ? 3 : 2))
			{
				return;
			}

			Vector2 spawn = Projectile.Center + Main.rand.NextVector2Circular(spec.Radius, spec.Radius) * (spec.Look == ZoneLook.Cloud ? new Vector2(1f, 0.3f) : Vector2.One);
			Vector2 velocity = spec.Look switch
			{
				ZoneLook.Swirl or ZoneLook.Hole => (Projectile.Center - spawn).SafeNormalize(Vector2.Zero).RotatedBy(1.1f) * 5f,
				ZoneLook.Spring => new Vector2(0f, -2f),
				_ => Main.rand.NextVector2Circular(1.5f, 1.5f),
			};

			Dust dust = Dust.NewDustPerfect(spawn, ElementDust, velocity, 0, Color.White, 1.2f * opacity + 0.2f);
			dust.noGravity = true;
		}

		public override bool? CanDamage()
		{
			return Spec.HitCooldown > 0 && Opacity > 0.3f ? null : false;
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			ZoneSpec spec = Spec;
			Vector2 closest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());
			return Vector2.Distance(closest, Projectile.Center) <= spec.Radius * spec.HitRadius;
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (Spec.LifeSteal > 0f)
			{
				Form.StealLife(damageDone * Spec.LifeSteal);
			}
		}

		public override void OnKill(int timeLeft)
		{
			ZoneSpec spec = Spec;

			if (spec.EndBlastRadius > 0f && Projectile.owner == Main.myPlayer && OwnerInForm)
			{
				int damage = (int)(Projectile.damage * spec.EndBlastRatio);
				Projectile.NewProjectile(Projectile.GetSource_FromThis(), Projectile.Center, Vector2.Zero, ModContent.ProjectileType<ElementBlast>(), damage, 8f, Projectile.owner, (float)Element, spec.EndBlastRadius);
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			ZoneSpec spec = Spec;
			ElementPalette palette = Palette;
			Vector2 center = Projectile.Center - Main.screenPosition;
			float opacity = Opacity;
			float radius = spec.Radius;
			float time = Age;

			if (spec.Art != null && spec.ArtSize <= 0f)
			{
				SpriteArt art = spec.Art;
				float scale = radius * 2f / (art.Texture.Width * art.Scale) * (0.6f + 0.4f * opacity);
				ProceduralTextures.Draw(ProceduralTextures.Glow, center, Add(palette.Cool) * (0.35f * opacity), radius * 2.4f);
				float spin = art.Facing == ArtFacing.Spin ? time * art.Spin : 0f;
				art.Draw(center, art.FrameFor(Projectile.identity, time), spin, art.ColorFor(lightColor, opacity), scale);
				return false;
			}

			switch (spec.Look)
			{
				case ZoneLook.Swirl:
					DrawSwirl(center, radius, opacity, time, palette);
					break;

				case ZoneLook.Cloud:
					DrawCloud(center, radius, opacity, time, palette);
					break;

				case ZoneLook.Fog:
					DrawFog(center, radius, opacity, time, palette);
					break;

				case ZoneLook.Hole:
					DrawHole(center, radius * spec.HoleSize, radius, opacity, time, palette);
					break;

				case ZoneLook.Spring:
					DrawSpring(center, radius, opacity, time, palette);
					break;

				case ZoneLook.Pressure:
					DrawPressure(center, radius, opacity, time, palette);
					break;

				default:
					DrawField(center, radius, opacity, time, palette);
					break;
			}

			if (spec.Art != null)
			{
				SpriteArt art = spec.Art;
				float scale = spec.ArtSize / (art.Texture.Width * art.Scale) * (0.5f + 0.5f * opacity);
				float spin = art.Facing == ArtFacing.Spin ? time * art.Spin : 0f;
				art.Draw(center, art.FrameFor(Projectile.identity, time), spin, art.ColorFor(lightColor, opacity), scale);
			}

			return false;
		}

		private static Color Add(Color color) => ProceduralTextures.Additive(color);

		private void DrawField(Vector2 center, float radius, float opacity, float time, ElementPalette palette)
		{
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Add(palette.Cool) * (0.35f * opacity), radius * 2.2f);
			ProceduralTextures.Draw(ProceduralTextures.PhotonRing, center, Add(palette.Hot) * (0.8f * opacity), radius * 2f, time * 0.01f);
			ProceduralTextures.Draw(ProceduralTextures.PhotonRing, center, Add(palette.Core) * (0.35f * opacity), radius * 1.4f, -time * 0.02f);
			MagicCircle.Draw(center, radius * 0.95f, palette.Hot, time * 0.01f, opacity * 0.5f, 6);

			// Arcs crackling across the field.
			if (Element == Element.Lightning || Element == Element.Void)
			{
				UnifiedRandom random = new UnifiedRandom(Projectile.identity * 13 + Age / 4);

				for (int i = 0; i < 3; i++)
				{
					Vector2 from = center + random.NextVector2Circular(radius * 0.8f, radius * 0.8f);
					Vector2 to = from + random.NextVector2Circular(radius * 0.5f, radius * 0.5f);
					Chain.DrawJagged(from, to, 3f, palette.Hot * opacity, palette.Core * opacity, random.Next());
				}
			}
		}

		private void DrawSwirl(Vector2 center, float radius, float opacity, float time, ElementPalette palette)
		{
			float spin = time * 0.12f;
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Add(palette.Cool) * (0.5f * opacity), radius * 2.2f);

			for (int i = 0; i < 5; i++)
			{
				float size = 1f - i * 0.17f;
				Color ring = Color.Lerp(palette.Cool, palette.Hot, i / 4f);
				ProceduralTextures.DrawTilted(ProceduralTextures.PhotonRing, center, Add(ring) * (0.7f * opacity), radius * 2f * size, 0.75f, spin * (1f + i * 0.5f));
			}

			for (int i = 0; i < 8; i++)
			{
				float angle = spin * 1.3f + MathHelper.TwoPi * i / 8f;
				Vector2 at = center + angle.ToRotationVector2() * radius * 0.55f;
				ProceduralTextures.DrawStretched(ProceduralTextures.Glow, at, Add(palette.Core) * (0.5f * opacity), radius * 0.6f, 10f, angle + MathHelper.PiOver2);
			}

			ProceduralTextures.Draw(ProceduralTextures.Disc, center, Color.Lerp(palette.Cool, Color.Black, 0.7f) * (0.8f * opacity), radius * 0.35f);
			ProceduralTextures.Draw(ProceduralTextures.PhotonRing, center, Add(palette.Core) * opacity, radius * 0.4f);
		}

		// A drifting bank of cloud: dark puffs with a lit rim, flickering for storms.
		private void DrawCloud(Vector2 center, float radius, float opacity, float time, ElementPalette palette)
		{
			Color body = Color.Lerp(palette.Cool, new Color(40, 40, 55), 0.6f);
			bool storm = Element == Element.Lightning || Element == Element.Air;
			float flash = storm && (Age / 5) % 7 == 0 ? 1f : 0f;

			for (int i = 0; i < 9; i++)
			{
				float x = MathHelper.Lerp(-radius, radius, i / 8f);
				float bob = (float)Math.Sin(time * 0.04f + i * 1.7f) * 10f;
				float size = radius * (0.55f + 0.25f * (float)Math.Sin(i * 2.3f));
				Vector2 at = center + new Vector2(x, bob);
				ProceduralTextures.DrawTilted(ProceduralTextures.Disc, at, body * (0.75f * opacity), size, 0.55f, 0f);
				ProceduralTextures.DrawTilted(ProceduralTextures.Glow, at + new Vector2(0f, -size * 0.12f), Add(palette.Hot) * ((0.12f + flash * 0.5f) * opacity), size * 1.2f, 0.5f, 0f);
			}
		}

		// Soft blobs wheeling slowly inside a faint ring.
		private void DrawFog(Vector2 center, float radius, float opacity, float time, ElementPalette palette)
		{
			for (int i = 0; i < 10; i++)
			{
				float angle = time * 0.01f * (i % 2 == 0 ? 1f : -1f) + MathHelper.TwoPi * i / 10f;
				float distance = radius * (0.35f + 0.3f * (float)Math.Sin(time * 0.02f + i));
				Vector2 at = center + angle.ToRotationVector2() * distance;
				ProceduralTextures.Draw(ProceduralTextures.Disc, at, Color.Lerp(palette.Cool, Color.Black, 0.35f) * (0.25f * opacity), radius * 0.9f);
				ProceduralTextures.Draw(ProceduralTextures.Glow, at, Add(palette.Hot) * (0.12f * opacity), radius * 0.8f);
			}

			ProceduralTextures.Draw(ProceduralTextures.PhotonRing, center, Add(palette.Hot) * (0.45f * opacity), radius * 2f, time * 0.005f);
		}

		private void DrawHole(Vector2 center, float horizon, float radius, float opacity, float time, ElementPalette palette)
		{
			float grow = MathHelper.Clamp(Age / 30f, 0f, 1f) * opacity;
			float size = Math.Max(4f, horizon * grow);
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Add(palette.Cool) * (0.4f * opacity), radius * 1.6f);
			ProceduralTextures.Draw(ProceduralTextures.PhotonRing, center, Add(palette.Hot) * (0.25f * opacity), radius * 2f, time * 0.01f);
			BlackHoleRenderer.DrawBehind(center, size, time, palette.Hot, palette.Cool, opacity);
			BlackHoleRenderer.DrawCore(center, size, time, palette.Hot, palette.Core, opacity);
			BlackHoleRenderer.DrawFront(center, size, time, palette.Hot, palette.Cool, opacity);
		}

		// Crushing gravity: streaks raining down inside a dark column, pressed flat below.
		private void DrawPressure(Vector2 center, float radius, float opacity, float time, ElementPalette palette)
		{
			ProceduralTextures.DrawStretched(ProceduralTextures.Glow, center, Add(palette.Cool) * (0.4f * opacity), radius * 2.4f, radius * 2f, MathHelper.PiOver2);

			for (int i = 0; i < 14; i++)
			{
				float x = MathHelper.Lerp(-radius, radius, (i + 0.5f) / 14f);
				float fall = (time * 9f + i * 53f) % (radius * 2f) - radius;
				Vector2 at = center + new Vector2(x, fall);
				ProceduralTextures.DrawStretched(ProceduralTextures.Glow, at, Add(i % 2 == 0 ? palette.Hot : palette.Core) * (0.5f * opacity), 90f, 8f, MathHelper.PiOver2);
			}

			ProceduralTextures.DrawTilted(ProceduralTextures.PhotonRing, center + new Vector2(0f, radius * 0.9f), Add(palette.Hot) * (0.8f * opacity), radius * 2f, 0.2f, 0f);
		}

		// Ripples spreading from the middle, as from a spring.
		private void DrawSpring(Vector2 center, float radius, float opacity, float time, ElementPalette palette)
		{
			ProceduralTextures.Draw(ProceduralTextures.Glow, center, Add(palette.Cool) * (0.4f * opacity), radius * 2.2f);

			for (int i = 0; i < 3; i++)
			{
				float phase = (time * 0.012f + i / 3f) % 1f;
				ProceduralTextures.DrawTilted(ProceduralTextures.PhotonRing, center, Add(palette.Core) * ((1f - phase) * 0.7f * opacity), radius * 2f * phase, 0.45f, 0f);
			}

			MagicCircle.Draw(center, radius * 0.6f, palette.Hot, time * 0.015f, opacity * 0.6f, 5);
		}
	}
}
