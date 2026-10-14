using LunaticMovset.Common;
using LunaticMovset.Content.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Projectiles
{
	// An illusion of the cultist that drifts beside the caster and throws bolts of its own.
	// It works like a summon: it stays until dismissed with the same command, or until the
	// caster dies or leaves the form. ai[0] is its slot in the ring of clones.
	public class CultistClone : ModProjectile
	{
		// The cultist's own sheet, so the illusion wears his robe.
		public override string Texture => "LunaticMovset/Content/Players/CultistBodyLayer";

		private const float HoverRadius = 120f;
		private const float FollowSpeed = 0.09f;
		private const int ShootInterval = 42;
		private const int BoltDamage = 33;
		private const float TargetRange = 720f;
		private const int FadeInTicks = 20;
		private const float Opacity = 0.62f;
		private const int FloatFirstFrame = 4;
		private const int FloatFrames = 3;
		private const int TicksPerFrame = 12;

		// Refreshed every tick, so the clone only goes away when told to.
		private const int KeepAliveTicks = 2;

		private static readonly Color CloneColor = CosmicPalette.Violet;

		// localAI[1] counts the clone's age; timeLeft is held up and can't be used for it.
		private int Age => (int)Projectile.localAI[1];

		public override void SetDefaults()
		{
			Projectile.width = 30;
			Projectile.height = 48;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = KeepAliveTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
		}

		public override void AI()
		{
			Player owner = Main.player[Projectile.owner];

			if (!owner.active || owner.dead || !owner.GetModPlayer<LunaticFormPlayer>().CastsCosmic)
			{
				Projectile.Kill();
				return;
			}

			Projectile.timeLeft = KeepAliveTicks;

			// The copy tears into existence with a small ripple of space.
			if (Age == 0)
			{
				SpellDistortionSystem.AddPulse(Projectile.Center, 170f, 20f, 20, CloneColor, 0.25f);
			}

			Drift(owner);

			if (Age > 0 && Age % ShootInterval == 0)
			{
				Shoot();
			}

			if (Main.rand.NextBool(6))
			{
				Dust dust = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, CosmicPalette.Dust(Main.rand.Next(3)));
				dust.noGravity = true;
				dust.velocity *= 0.3f;
			}

			Projectile.localAI[1]++;
		}

		private void Drift(Player owner)
		{
			// Each clone keeps its own slot in the ring and sways so they do not look pinned.
			float angle = MathHelper.TwoPi * Projectile.ai[0] / LunaticFormPlayer.CloneCount + Age * 0.01f;
			float bob = (float)System.Math.Sin(Age * 0.06f + Projectile.ai[0]) * 14f;
			Vector2 anchor = owner.Center + angle.ToRotationVector2() * HoverRadius + new Vector2(0f, bob - 30f);

			Projectile.velocity = Vector2.Lerp(Projectile.velocity, (anchor - Projectile.Center) * FollowSpeed, 0.25f);
		}

		private void Shoot()
		{
			if (Projectile.owner != Main.myPlayer)
			{
				return;
			}

			NPC target = FindTarget();

			if (target == null)
			{
				return;
			}

			Vector2 velocity = (target.Center - Projectile.Center).SafeNormalize(Vector2.UnitX) * 11f;
			var source = Projectile.GetSource_FromAI();
			int damage = Main.player[Projectile.owner].GetModPlayer<LunaticFormPlayer>().ScaledDamage(BoltDamage);

			SoundEngine.PlaySound(SoundID.Item20, Projectile.Center);
			Projectile.NewProjectile(source, Projectile.Center, velocity, ModContent.ProjectileType<PhantasmalBolt>(), damage, 1f, Projectile.owner);
		}

		private NPC FindTarget()
		{
			NPC target = null;
			float bestDist = TargetRange;

			foreach (NPC npc in Main.npc)
			{
				if (!npc.active || npc.friendly || !npc.CanBeChasedBy(Projectile))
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

		// The illusion shatters into light when dismissed.
		public override void OnKill(int timeLeft)
		{
			SpellDistortionSystem.AddPulse(Projectile.Center, 140f, 16f, 16, CloneColor, 0.25f);

			for (int i = 0; i < 14; i++)
			{
				Dust dust = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, CosmicPalette.Dust(Main.rand.Next(3)));
				dust.noGravity = true;
				dust.velocity *= 1.8f;
			}
		}

		public override bool PreDraw(ref Color lightColor)
		{
			float opacity = MathHelper.Clamp(Age / (float)FadeInTicks, 0f, 1f) * Opacity;

			if (opacity <= 0f)
			{
				return false;
			}

			Texture2D texture = TextureAssets.Projectile[Type].Value;
			int frameHeight = texture.Height / LunaticFormPlayer.BodyFrameCount;
			int frame = FloatFirstFrame + Age / TicksPerFrame % FloatFrames;
			Rectangle source = new Rectangle(0, frame * frameHeight, texture.Width, frameHeight);

			// Source art faces left, so mirror it when the illusion drifts rightward.
			SpriteEffects effects = Projectile.velocity.X > 0f ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
			// The illusion wears the same night-sky robe, a little see-through.
			CosmicFill.Begin();
			CosmicFill.Robe(texture, Projectile.Center - Main.screenPosition, source, Color.White * (0.85f * opacity), 0f, source.Size() / 2f, 1f, effects);
			CosmicFill.End();

			return false;
		}
	}
}
