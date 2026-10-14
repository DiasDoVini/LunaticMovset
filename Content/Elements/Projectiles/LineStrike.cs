using System.Collections.Generic;
using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;

namespace LunaticMovset.Content.Elements.Projectiles
{
	// Instant strikes along a line: lightning arcs, chains that jump between enemies and
	// the light mage's streak.
	public static class Chain
	{
		// One arc from a point to another, hurting everything on the way.
		public static void Arc(Player owner, Vector2 from, Vector2 to, int damage, Element element)
		{
			var source = owner.GetSource_Misc("LunaticMovsetElemental");
			Projectile.NewProjectile(source, from, Vector2.Zero, ModContent.ProjectileType<LineStrike>(), damage, 2f, owner.whoAmI, (float)element, to.X, to.Y);
		}

		// Jumps from enemy to nearest enemy, up to jumps times, each within range of the
		// last. exclude is an NPC to skip (the one just hit), or -1.
		public static int Strike(Player owner, Vector2 from, int exclude, int jumps, float range, int damage, Element element)
		{
			HashSet<int> struck = new();

			if (exclude >= 0)
			{
				struck.Add(exclude);
			}

			Vector2 current = from;
			int count = 0;

			for (int i = 0; i < jumps; i++)
			{
				NPC next = Nearest(current, range, struck);

				if (next == null)
				{
					break;
				}

				Arc(owner, current, next.Center, damage, element);
				struck.Add(next.whoAmI);
				current = next.Center;
				count++;
			}

			return count;
		}

		public static NPC Nearest(Vector2 point, float range, HashSet<int> skip = null)
		{
			NPC best = null;
			float bestDistance = range;

			foreach (NPC npc in Main.ActiveNPCs)
			{
				if (!npc.CanBeChasedBy() || (skip != null && skip.Contains(npc.whoAmI)))
				{
					continue;
				}

				float distance = Vector2.Distance(npc.Center, point);

				if (distance < bestDistance)
				{
					bestDistance = distance;
					best = npc;
				}
			}

			return best;
		}

		// A glowing segment between two screen points.
		public static void DrawSegment(Vector2 from, Vector2 to, float thickness, Color outer, Color core)
		{
			Vector2 middle = (from + to) / 2f;
			float length = Vector2.Distance(from, to) + thickness;
			float rotation = (to - from).ToRotation();
			ProceduralTextures.DrawStretched(ProceduralTextures.Glow, middle, ProceduralTextures.Additive(outer), length * 1.15f, thickness * 3f, rotation);
			ProceduralTextures.DrawStretched(ProceduralTextures.Glow, middle, ProceduralTextures.Additive(core), length, thickness, rotation);
		}

		// A jagged bolt between two screen points; the same seed gives the same shape.
		public static void DrawJagged(Vector2 from, Vector2 to, float thickness, Color outer, Color core, int seed)
		{
			UnifiedRandom random = new UnifiedRandom(seed);
			Vector2 along = to - from;
			float length = along.Length();
			int segments = System.Math.Max(2, (int)(length / 26f));
			Vector2 normal = along.SafeNormalize(Vector2.UnitX).RotatedBy(MathHelper.PiOver2);
			Vector2 previous = from;

			for (int i = 1; i <= segments; i++)
			{
				float t = i / (float)segments;
				float wander = i == segments ? 0f : random.NextFloat(-1f, 1f) * System.Math.Min(22f, length * 0.08f);
				Vector2 next = from + along * t + normal * wander;
				DrawSegment(previous, next, thickness, outer, core);
				previous = next;
			}
		}
	}

	// An instant strike from its position to (ai[1], ai[2]): ai[0] is the element.
	// Lightning and shadow draw it jagged, the others as a straight ray.
	public class LineStrike : ElementProjectile
	{
		private const int LifeTicks = 14;

		protected override Element Element => ElementPalette.FromAi(Projectile.ai[0]);

		private Vector2 End => new Vector2(Projectile.ai[1], Projectile.ai[2]);

		private float Fade => Projectile.timeLeft / (float)LifeTicks;

		private float Thickness => Element == Element.Light ? 16f : 6f;

		private bool Jagged => Element == Element.Lightning || Element == Element.Dark || Element == Element.Void;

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
			Projectile.localNPCHitCooldown = LifeTicks + 1;
		}

		public override void AI()
		{
			Projectile.velocity = Vector2.Zero;

			if (Projectile.localAI[0] == 0f)
			{
				Projectile.localAI[0] = 1f;
				SoundEngine.PlaySound((Element == Element.Lightning ? SoundID.Item93 : SoundID.Item8) with { Volume = 0.5f, MaxInstances = 4 }, Projectile.Center);

				for (int i = 0; i < 8; i++)
				{
					Vector2 at = Vector2.Lerp(Projectile.Center, End, Main.rand.NextFloat());
					Dust dust = Dust.NewDustPerfect(at, ElementDust, Main.rand.NextVector2Circular(3f, 3f), 0, Color.White, 1.2f);
					dust.noGravity = true;
				}
			}

			Lighting.AddLight(End, Palette.Hot.ToVector3() * Fade);
		}

		// Only the first ticks hurt; the rest is the afterglow.
		public override bool? CanDamage()
		{
			return Projectile.timeLeft > LifeTicks - 4 ? null : false;
		}

		// Arcs carry their element's own debuff.
		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			int debuff = DebuffFor(Element);

			if (debuff > 0)
			{
				target.AddBuff(debuff, 180);
			}
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			float collisionPoint = 0f;
			return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center, End, Thickness * 2f + 8f, ref collisionPoint);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			ElementPalette palette = Palette;
			Vector2 start = Projectile.Center - Main.screenPosition;
			Vector2 end = End - Main.screenPosition;
			float fade = Fade;

			if (Jagged)
			{
				// A new shape every few ticks makes the arc crackle.
				int seed = Projectile.identity * 97 + Projectile.timeLeft / 3;
				Chain.DrawJagged(start, end, Thickness * fade + 1f, palette.Hot * fade, palette.Core * fade, seed);
			}
			else
			{
				Vector2 direction = (end - start).SafeNormalize(Vector2.UnitX);
				ProceduralFx.DrawBeam(start, direction, Vector2.Distance(start, end), Thickness * 2f * fade, palette.Hot, palette.Core, Projectile.timeLeft, fade);
			}

			ProceduralTextures.Draw(ProceduralTextures.Glow, end, Glow(palette.Hot) * fade, 60f);
			return false;
		}
	}
}
