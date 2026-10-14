using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements.Projectiles
{
	// A held beam: see SpellBeam.
	public sealed class BeamSpec : SpellSpec
	{
		public float Width = 30f;
		public float MaxLength = 900f;
		public float Push = 3.5f;
		public int Debuff;
		public int DebuffTime = 240;
		public float LifeSteal;
		public bool Jagged;
		public bool Rainbow;
		public int HitCooldown = 8;

		// Digs where the beam meets the terrain: MineRadius world pixels every MineInterval
		// ticks, a few tiles at a time.
		public float MineRadius;
		public int MineInterval = 5;
		public int MinePerStrike = 6;
	}

	// One class for every beam that follows the cursor while its button is held. ai[0] is
	// the spec id, ai[1] the most ticks it may last and ai[2] the slot it was cast from.
	public class SpellBeam : ElementProjectile
	{
		private const float StepSize = 8f;
		private const int FadeTicks = 6;

		private float length;

		private BeamSpec Spec => SpecRegistry<BeamSpec>.Get(Projectile.ai[0]);

		protected override Element Element => Spec.Element;

		private int Slot => (int)Projectile.ai[2];

		private int Age => (int)Projectile.localAI[0];

		private float Thickness => MathHelper.Min(MathHelper.Clamp(Age / (float)FadeTicks, 0f, 1f), MathHelper.Clamp(Projectile.timeLeft / (float)FadeTicks, 0f, 1f));

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 2;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 8;
		}

		public override void AI()
		{
			BeamSpec spec = Spec;

			if (!OwnerInForm)
			{
				Projectile.Kill();
				return;
			}

			if (Age == 0)
			{
				Projectile.localNPCHitCooldown = spec.HitCooldown;
			}

			// While held the beam is kept alive; once let go it fades over a few ticks.
			if (Form.SlotHeld(Slot) && Age < Projectile.ai[1])
			{
				Projectile.timeLeft = FadeTicks;
			}

			Projectile.localAI[0]++;
			Form.PoseBeam(4);

			if (Projectile.owner == Main.myPlayer)
			{
				Vector2 aim = Form.Aim;

				if (aim != Projectile.velocity)
				{
					Projectile.velocity = aim;
					Projectile.netUpdate = true;
				}
			}

			Projectile.Center = Owner.Center + Projectile.velocity * 24f;
			length = MeasureLength(spec);

			if (spec.MineRadius > 0f && Age % spec.MineInterval == 0 && length < spec.MaxLength)
			{
				TileCarver.CarveCircle(Projectile.Center + Projectile.velocity * (length + 8f), spec.MineRadius, false, spec.MinePerStrike);

				for (int i = 0; i < 4; i++)
				{
					Dust dust = Dust.NewDustPerfect(Projectile.Center + Projectile.velocity * length, ElementDust, Main.rand.NextVector2Circular(4f, 4f), 0, Color.White, 1.4f);
					dust.noGravity = true;
				}
			}

			Color hot = BeamColor;

			for (float dist = 0f; dist < length; dist += 60f)
			{
				Lighting.AddLight(Projectile.Center + Projectile.velocity * dist, hot.ToVector3());
			}

			SpellDistortionSystem.Add(Projectile.Center, spec.Width * 2f, 3f, DistortionKind.Beam, 0f, hot, 0.15f, Projectile.velocity.ToRotation(), length);

			if (Main.rand.NextBool(2))
			{
				Vector2 at = Projectile.Center + Projectile.velocity * Main.rand.NextFloat(length);
				Dust dust = Dust.NewDustPerfect(at, ElementDust, Projectile.velocity.RotatedByRandom(0.6f) * Main.rand.NextFloat(2f, 6f), 0, Color.White, 1.3f);
				dust.noGravity = true;
			}
		}

		private Color BeamColor => Spec.Rainbow ? Main.hslToRgb(Main.GlobalTimeWrappedHourly * 0.5f % 1f, 1f, 0.75f) : Palette.Hot;

		private float MeasureLength(BeamSpec spec)
		{
			for (float dist = 0f; dist < spec.MaxLength; dist += StepSize)
			{
				Point tile = (Projectile.Center + Projectile.velocity * dist).ToTileCoordinates();

				if (!WorldGen.InWorld(tile.X, tile.Y, 1) || WorldGen.SolidTile(tile.X, tile.Y))
				{
					return dist;
				}
			}

			return spec.MaxLength;
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			float collisionPoint = 0f;
			Vector2 end = Projectile.Center + Projectile.velocity * length;
			return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center, end, Spec.Width * Thickness, ref collisionPoint);
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			BeamSpec spec = Spec;

			if (spec.Push != 0f && target.knockBackResist > 0f && !target.boss)
			{
				target.velocity += Projectile.velocity * spec.Push * target.knockBackResist;
			}

			if (spec.Debuff > 0)
			{
				target.AddBuff(spec.Debuff, spec.DebuffTime);
			}

			if (spec.LifeSteal > 0f)
			{
				Form.StealLife(damageDone * spec.LifeSteal);
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			BeamSpec spec = Spec;
			ElementPalette palette = Palette;
			Vector2 start = Projectile.Center - Main.screenPosition;
			float thickness = Thickness;

			if (spec.Jagged)
			{
				Vector2 end = start + Projectile.velocity * length;
				int seed = Projectile.identity * 53 + Age / 2;
				Chain.DrawJagged(start, end, spec.Width * 0.3f * thickness + 1f, palette.Hot * thickness, palette.Core * thickness, seed);
				Chain.DrawJagged(start, end, spec.Width * 0.15f * thickness + 1f, palette.Cool * thickness, palette.Core * thickness, seed + 7);
			}
			else
			{
				ProceduralFx.DrawBeam(start, Projectile.velocity, length, spec.Width * thickness, BeamColor, palette.Core, Age, thickness);
			}

			if (length < spec.MaxLength)
			{
				ProceduralTextures.Draw(ProceduralTextures.Glow, start + Projectile.velocity * length, Glow(BeamColor) * thickness, spec.Width * 2.5f);
			}

			return false;
		}
	}
}
