using LunaticMovset.Common;
using LunaticMovset.Content.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Projectiles
{
	// A world held in place as a gravity well: it drags enemies and loose items inward
	// while debris tightens around it, then implodes and detonates.
	public abstract class GravityWell : ModProjectile
	{
		public const int PullTicks = 190;
		public const int CollapseTicks = 34;

		private const float BasePullRadius = 560f;
		private const float PullStrength = 1.15f;
		private const float BlastRadius = 520f;
		private const int DebrisCount = 3;
		private const float DebrisOrbit = 165f;
		private const int ReleaseTicks = 60;
		private const float ItemPullStrength = 0.9f;
		private const float ItemMaxSpeed = 14f;
		private const float ItemHoverRadius = 60f;
		private const float ItemHoverSpring = 0.12f;
		private const int ItemSyncInterval = 10;

		// White-hot centre of the detonation, shared by every well.
		private static readonly Color BlastCore = new Color(255, 240, 255);

		private Asset<Texture2D>[] debris;

		protected abstract int RimDust { get; }

		protected abstract int AccentDust { get; }

		protected abstract Color DebrisTint { get; }

		protected abstract Color BlastTint { get; }

		protected abstract Vector3 Glow { get; }

		protected virtual float PlanetDiameter => 130f;

		protected virtual float MaxPullRadius => 980f;

		protected virtual int GrowTicks => 90;

		protected virtual int DustPerTick => 9;

		// Angle added to the inward dust, turning a straight suck into a spiral.
		protected virtual float Swirl => 0f;

		// When true the well holds open for as long as the caster keeps the button down,
		// and only winds down once it is let go.
		protected virtual bool SustainWhileHeld => false;

		// How big the planet is drawn while pulling, before the collapse shrinks it away.
		protected virtual float WellSize => MathHelper.Lerp(0.55f, 1.25f, 1f - Projectile.timeLeft / (float)(PullTicks + CollapseTicks));

		protected virtual void WhilePulling()
		{
		}

		protected virtual void DrawBehind(Vector2 screenCenter, float size)
		{
		}

		protected virtual void DrawInFront(Vector2 screenCenter, float size)
		{
		}

		// Return true after drawing the world yourself to skip the default planet sprite.
		protected virtual bool DrawPlanet(Vector2 screenCenter, float size)
		{
			return false;
		}

		protected bool Collapsing => Projectile.timeLeft <= CollapseTicks;

		protected float CollapseProgress => 1f - Projectile.timeLeft / (float)CollapseTicks;

		private float Spin => Projectile.localAI[0] * 0.012f;

		private float collapseStartSize = 1.25f;

		// The planet's current draw scale, shrinking to nothing through the collapse.
		protected float CurrentSize => Collapsing ? MathHelper.Lerp(collapseStartSize, 0f, CollapseProgress) : WellSize;

		// ai[0] accumulates while the caster keeps the button down, widening the well's reach.
		protected float GrowProgress => MathHelper.Clamp(Projectile.ai[0] / GrowTicks, 0f, 1f);

		protected float PullRadius => MathHelper.Lerp(BasePullRadius, MaxPullRadius, GrowProgress);

		public override void SetDefaults()
		{
			Projectile.width = 2;
			Projectile.height = 2;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = PullTicks + CollapseTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = CollapseTicks;
		}

		public override void AI()
		{
			Projectile.velocity = Vector2.Zero;
			Projectile.localAI[0]++;

			if (Projectile.timeLeft == CollapseTicks)
			{
				Implode();
			}

			if (!Collapsing)
			{
				Player owner = Main.player[Projectile.owner];
				bool held = owner.active && !owner.dead && (owner.GetModPlayer<LunaticFormPlayer>().HoldingCollapse || owner.GetModPlayer<Elements.ElementalFormPlayer>().PlanetHeld);

				if (held)
				{
					// Grows faster the stronger the caster.
					Projectile.ai[0] = MathHelper.Min(Projectile.ai[0] + owner.GetModPlayer<LunaticFormPlayer>().ChargeSpeed, GrowTicks);
				}

				Sustain(held);
				collapseStartSize = WellSize;

				DragEnemiesIn();
				DragItemsIn();
				PullDust();
				WhilePulling();
			}

			float glow = Collapsing ? 1.5f : 0.7f;
			Lighting.AddLight(Projectile.Center, Glow * glow);

			Warp();
		}

		// Space sinks toward the planet and slowly turns with the debris; the implosion
		// then throws out a shockwave. The black hole replaces this with its own lens.
		protected virtual void Warp()
		{
			if (Collapsing)
			{
				SpellDistortionSystem.Add(Projectile.Center, BlastRadius * 1.5f, 25f, DistortionKind.Shockwave, CollapseProgress, BlastTint, 0.15f);
				return;
			}

			// A core ratio of 0.2 on a radius of 2.4 diameters leaves the planet itself alone.
			float size = CurrentSize;
			SpellDistortionSystem.Add(Projectile.Center, PlanetDiameter * size * 2.4f, 0.25f, DistortionKind.Pinch, 0.2f, BlastTint, 0.15f);
			SpellDistortionSystem.Add(Projectile.Center, PullRadius * 0.6f, 0.35f, DistortionKind.Swirl, 0f, BlastTint, 0.05f);
		}

		// localAI[1]: 0 never held, 1 being held, 2 released.
		private void Sustain(bool held)
		{
			if (!SustainWhileHeld)
			{
				return;
			}

			if (held)
			{
				// Undo this tick's countdown so the well stays open.
				Projectile.timeLeft++;
				Projectile.localAI[1] = 1f;
				return;
			}

			if (Projectile.localAI[1] == 1f)
			{
				Projectile.localAI[1] = 2f;
				Projectile.timeLeft = System.Math.Min(Projectile.timeLeft, CollapseTicks + ReleaseTicks);
			}
		}

		// Enemies that resist knockback stay put, the same rule vanilla uses for shoves.
		private void DragEnemiesIn()
		{
			foreach (NPC npc in Main.npc)
			{
				if (!npc.active || npc.friendly || npc.boss || npc.knockBackResist <= 0f || npc.dontTakeDamage)
				{
					continue;
				}

				float distance = Vector2.Distance(npc.Center, Projectile.Center);

				if (distance > PullRadius || distance < 8f)
				{
					continue;
				}

				Vector2 inward = (Projectile.Center - npc.Center).SafeNormalize(Vector2.Zero);
				float falloff = 1f - distance / PullRadius;

				npc.velocity += inward * PullStrength * falloff * npc.knockBackResist;
			}
		}

		// Dropped items drift toward the well and then hover around its core. Item movement
		// belongs to the server, so clients leave it alone.
		private void DragItemsIn()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
			{
				return;
			}

			float radius = PullRadius;
			bool sync = Main.netMode == NetmodeID.Server && Projectile.timeLeft % ItemSyncInterval == 0;

			for (int i = 0; i < Main.maxItems; i++)
			{
				Item item = Main.item[i];

				if (!item.active || item.IsAir)
				{
					continue;
				}

				Vector2 toCenter = Projectile.Center - item.Center;
				float distance = toCenter.Length();

				if (distance > radius)
				{
					continue;
				}

				if (distance < ItemHoverRadius)
				{
					// Spring toward the core, which also cancels the item's own gravity.
					item.velocity = toCenter * ItemHoverSpring;
				}
				else
				{
					float falloff = 1f - distance / radius;
					item.velocity += toCenter / distance * ItemPullStrength * (0.35f + falloff);

					if (item.velocity.LengthSquared() > ItemMaxSpeed * ItemMaxSpeed)
					{
						item.velocity = item.velocity.SafeNormalize(Vector2.Zero) * ItemMaxSpeed;
					}
				}

				if (sync)
				{
					NetMessage.SendData(MessageID.SyncItem, -1, -1, null, i);
				}
			}
		}

		private void PullDust()
		{
			float radius = PullRadius;

			for (int i = 0; i < DustPerTick; i++)
			{
				// Start somewhere inside the reach, not only on the rim, so the whole
				// field reads as being dragged in rather than just its edge.
				Vector2 spawn = Projectile.Center + Main.rand.NextVector2CircularEdge(radius, radius) * Main.rand.NextFloat(0.45f, 1f);
				int type = Main.rand.NextBool(3) ? AccentDust : RimDust;

				Dust dust = Dust.NewDustPerfect(spawn, type, Vector2.Zero, 0, Color.White, Main.rand.NextFloat(1.1f, 1.8f));
				dust.noGravity = true;
				dust.fadeIn = 1.1f;
				dust.velocity = (Projectile.Center - spawn).SafeNormalize(Vector2.Zero).RotatedBy(Swirl) * Main.rand.NextFloat(5f, 11f);
			}
		}

		private void Implode()
		{
			Projectile.friendly = true;
			SoundEngine.PlaySound(SoundID.Item92, Projectile.Center);

			for (int i = 0; i < 40; i++)
			{
				Vector2 outward = Main.rand.NextVector2CircularEdge(1f, 1f);
				Dust dust = Dust.NewDustPerfect(Projectile.Center, RimDust, outward * Main.rand.NextFloat(4f, 12f), 0, Color.White, 1.4f);
				dust.noGravity = true;
			}
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			if (!Collapsing)
			{
				return false;
			}

			return targetHitbox.Intersects(Utils.CenteredRectangle(Projectile.Center, new Vector2(BlastRadius * 2f)));
		}

		public override bool PreDraw(ref Color lightColor)
		{
			LoadAssets();

			Vector2 screenCenter = Projectile.Center - Main.screenPosition;
			Texture2D planet = TextureAssets.Projectile[Type].Value;

			// The well swells as it feeds, then snaps shut when it goes off.
			float size = CurrentSize;
			float planetScale = size * PlanetDiameter / planet.Width;

			DrawBehind(screenCenter, size);

			if (!DrawPlanet(screenCenter, size))
			{
				Main.EntitySpriteDraw(planet, screenCenter, null, Color.White, Spin, planet.Size() / 2f, planetScale, SpriteEffects.None, 0);
			}

			DrawInFront(screenCenter, size);

			DrawDebris(screenCenter, size);

			if (Collapsing)
			{
				DrawBlast(screenCenter);
			}

			return false;
		}

		private void LoadAssets()
		{
			if (debris != null)
			{
				return;
			}

			debris = new Asset<Texture2D>[DebrisCount];

			for (int i = 0; i < DebrisCount; i++)
			{
				debris[i] = ModContent.Request<Texture2D>($"LunaticMovset/Content/Assets/Utils/NebulaSky/Misc_FloatingRock_{i}", AssetRequestMode.ImmediateLoad);
			}
		}

		private void DrawDebris(Vector2 screenCenter, float size)
		{
			// Debris spirals inward as the well tightens.
			float orbit = DebrisOrbit * size * (Collapsing ? 1f - CollapseProgress : 1f);

			for (int i = 0; i < DebrisCount; i++)
			{
				float angle = Spin * 2.4f + MathHelper.TwoPi * i / DebrisCount;
				Vector2 offset = angle.ToRotationVector2() * orbit;
				Texture2D rock = debris[i].Value;

				// The rocks ship as grey asteroids; tinting keeps them in the well's palette.
				Main.EntitySpriteDraw(rock, screenCenter + offset, null, DebrisTint, angle * 3f, rock.Size() / 2f, 1.15f, SpriteEffects.None, 0);
			}
		}

		private void DrawBlast(Vector2 screenCenter)
		{
			ProceduralFx.DrawBlast(screenCenter, BlastRadius * 1.2f, CollapseProgress, BlastTint, DebrisTint, BlastCore, rays: 6);
		}
	}
}
