using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements.Projectiles
{
	// A column that erupts from the ground or falls from the sky: see SpellPillar.
	public sealed class PillarSpec : SpellSpec
	{
		public float Width = 70f;
		public float Height = 420f;
		public bool FromSky;
		public bool Spike;
		public float Launch = 12f;
		public int Debuff;
		public int DebuffTime = 240;
		public int RiseTicks = 8;
		public int HoldTicks = 26;
		public int FadeTicks = 12;
		public SoundStyle? Sound;

		// A sprite that rises from the ground instead of the column, when set. It is taken
		// to point right (turn it with RotationOffset) and grows to Height.
		public SpriteArt Art;
	}

	// One class for every pillar. Its position is the ground point at the base. ai[0] is
	// the spec id and ai[1] a delay before it rises, for rows that ripple outward.
	public class SpellPillar : ElementProjectile
	{
		private PillarSpec Spec => SpecRegistry<PillarSpec>.Get(Projectile.ai[0]);

		protected override Element Element => Spec.Element;

		private int Age => (int)Projectile.localAI[0] - (int)Projectile.ai[1];

		private float Extension
		{
			get
			{
				PillarSpec spec = Spec;

				if (Age < 0)
				{
					return 0f;
				}

				if (Age < spec.RiseTicks)
				{
					float rise = Age / (float)spec.RiseTicks;
					return 1f - (1f - rise) * (1f - rise);
				}

				if (Age < spec.RiseTicks + spec.HoldTicks)
				{
					return 1f;
				}

				return MathHelper.Clamp(1f - (Age - spec.RiseTicks - spec.HoldTicks) / (float)spec.FadeTicks, 0f, 1f);
			}
		}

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
			Projectile.localNPCHitCooldown = 40;
		}

		public override void AI()
		{
			PillarSpec spec = Spec;
			Projectile.localAI[0]++;
			Projectile.velocity = Vector2.Zero;

			if (Age == 0)
			{
				SoundEngine.PlaySound(spec.Sound ?? (SoundID.Item88 with { Volume = 0.6f }), Projectile.Center);
				SpellDistortionSystem.AddPulse(Projectile.Center, spec.Width * 3f, 10f, 16, Palette.Hot, 0.15f);

				for (int i = 0; i < 16; i++)
				{
					Dust dust = Dust.NewDustPerfect(Projectile.Center, ElementDust, new Vector2(Main.rand.NextFloat(-4f, 4f), Main.rand.NextFloat(-9f, -2f)), 0, Color.White, 1.6f);
					dust.noGravity = true;
				}
			}

			if (Age >= spec.RiseTicks + spec.HoldTicks + spec.FadeTicks)
			{
				Projectile.Kill();
				return;
			}

			float extension = Extension;

			if (extension > 0f)
			{
				Lighting.AddLight(Projectile.Center - new Vector2(0f, spec.Height * 0.5f * extension), Palette.Hot.ToVector3() * extension);

				if (Main.rand.NextBool(2))
				{
					Vector2 at = Projectile.Center - new Vector2(Main.rand.NextFloat(-spec.Width, spec.Width) * 0.4f, Main.rand.NextFloat(spec.Height * extension));
					Dust dust = Dust.NewDustPerfect(at, ElementDust, new Vector2(0f, spec.FromSky ? 4f : -4f), 0, Color.White, 1.3f);
					dust.noGravity = true;
				}
			}
		}

		private Rectangle Column()
		{
			PillarSpec spec = Spec;
			float height = spec.Height * (spec.FromSky ? 1f : Extension);
			float width = spec.Width * (spec.FromSky ? Extension : 1f);
			return new Rectangle((int)(Projectile.Center.X - width / 2f), (int)(Projectile.Center.Y - height), (int)width, (int)height);
		}

		public override bool? CanDamage()
		{
			return Extension > 0.3f ? null : false;
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			return targetHitbox.Intersects(Column());
		}

		// Launches what it hits upward (or slams it down, for pillars from the sky).
		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			PillarSpec spec = Spec;

			if (!target.boss && target.knockBackResist > 0f && spec.Launch != 0f)
			{
				target.velocity.Y = (spec.FromSky ? spec.Launch * 0.5f : -spec.Launch) * target.knockBackResist;
			}

			if (spec.Debuff > 0)
			{
				target.AddBuff(spec.Debuff, spec.DebuffTime);
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			PillarSpec spec = Spec;
			float extension = Extension;

			if (extension <= 0f)
			{
				return false;
			}

			ElementPalette palette = Palette;
			Vector2 basePoint = Projectile.Center - Main.screenPosition;

			if (spec.Art != null)
			{
				DrawArt(basePoint, spec, extension, palette, lightColor);
				return false;
			}

			if (spec.Spike)
			{
				DrawSpikes(basePoint, spec, extension, palette);
				return false;
			}

			float width = spec.Width * (spec.FromSky ? extension : 1f);
			float height = spec.Height * (spec.FromSky ? 1f : extension);
			float fade = spec.FromSky ? extension : 1f;

			if (spec.FromSky)
			{
				// Down from far above, onto the spot.
				Vector2 top = basePoint - new Vector2(0f, height);
				ProceduralFx.DrawBeam(top, Vector2.UnitY, height, width, palette.Hot, palette.Core, Age, fade);
			}
			else
			{
				ProceduralFx.DrawBeam(basePoint, -Vector2.UnitY, height, width, palette.Hot, palette.Core, Age, fade);
			}

			ProceduralTextures.Draw(ProceduralTextures.Glow, basePoint, Glow(palette.Hot) * (0.8f * extension), spec.Width * 3f);
			ProceduralTextures.DrawTilted(ProceduralTextures.PhotonRing, basePoint, Glow(palette.Core) * (0.7f * extension), spec.Width * 2.4f, 0.3f, 0f);
			return false;
		}

		private void DrawArt(Vector2 basePoint, PillarSpec spec, float extension, ElementPalette palette, Color lightColor)
		{
			SpriteArt art = spec.Art;
			Rectangle frame = art.FrameRect(0);
			bool upright = System.Math.Abs(System.Math.Cos(art.RotationOffset)) < 0.5f;
			float length = upright ? frame.Height : frame.Width;
			float scale = spec.Height / (length * art.Scale) * extension;

			// A little lean either way, fixed per pillar, so rows do not look stamped.
			float lean = ((Projectile.identity * 37) % 21 - 10) * 0.012f;
			int variant = art.FrameFor(Projectile.identity, Age);
			float rotation = -MathHelper.PiOver2 + art.RotationOffset + lean;

			ProceduralTextures.Draw(ProceduralTextures.Glow, basePoint, Glow(palette.Hot) * (0.6f * extension), spec.Width * 2.5f);
			art.DrawAnchored(basePoint, variant, rotation, art.ColorFor(lightColor, 1f), new Vector2(scale));
		}

		// Clawing spikes of shadow: dark solid shapes with a glowing edge.
		private void DrawSpikes(Vector2 basePoint, PillarSpec spec, float extension, ElementPalette palette)
		{
			for (int i = -1; i <= 1; i++)
			{
				float size = i == 0 ? 1f : 0.6f;
				float height = spec.Height * extension * size;
				float width = spec.Width * size * 0.7f;
				Vector2 at = basePoint + new Vector2(i * spec.Width * 0.35f, 0f);
				float tilt = i * 0.25f;
				Vector2 scale = new Vector2(ProceduralTextures.ScaleFor(width), ProceduralTextures.ScaleFor(height));

				Main.EntitySpriteDraw(ProceduralTextures.Spike, at, null, Glow(palette.Hot) * 0.7f, tilt, ProceduralTextures.SpikeBase, scale * 1.15f, SpriteEffects.None, 0);
				Main.EntitySpriteDraw(ProceduralTextures.Spike, at, null, Color.Lerp(palette.Cool, Color.Black, 0.6f), tilt, ProceduralTextures.SpikeBase, scale, SpriteEffects.None, 0);
			}

			ProceduralTextures.Draw(ProceduralTextures.Glow, basePoint, Glow(palette.Hot) * (0.6f * extension), spec.Width * 2.5f);
		}
	}
}
