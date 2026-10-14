using System;
using System.Collections.Generic;
using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements.Projectiles
{
	// A stardust dragon: a head that hunts the nearest enemy (or circles the cultist when
	// there is none) and a body that follows the path the head has taken. ai[0] is the
	// number of body segments, ai[1] how long it lasts (0 keeps it until dismissed or the
	// form ends) and ai[2] its size (1 when unset).
	public class StarDragon : ElementProjectile
	{
		private const float SegmentSpacing = 22f;
		private const float SegmentRadius = 14f;
		private const float Speed = 15f;
		private const float Turn = 0.07f;
		private const float Range = 900f;
		private const float IdleRadius = 160f;

		// Every head position for the last few seconds, newest first.
		private readonly List<Vector2> path = new();

		protected override Element Element => Element.Stardust;

		private int Segments => Math.Max(2, (int)Projectile.ai[0]);

		private float Size => Projectile.ai[2] > 0f ? Projectile.ai[2] : 1f;

		private bool Persistent => Projectile.ai[1] <= 0f;

		private int Age => (int)Projectile.localAI[0];

		public override void SetDefaults()
		{
			Projectile.width = 30;
			Projectile.height = 30;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 2;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = 12;
			Projectile.netImportant = true;
		}

		// Calls a dragon, or sends it away if one is already out.
		public static void Toggle(ElementalFormPlayer form, int segments, int damage)
		{
			foreach (Projectile projectile in Main.ActiveProjectiles)
			{
				if (projectile.owner == form.Player.whoAmI && projectile.type == ModContent.ProjectileType<StarDragon>() && projectile.ai[1] <= 0f)
				{
					projectile.Kill();
					form.Sound(SoundID.Item8);
					CombatText.NewText(form.Player.getRect(), form.Kit.Palette.Cool, Language.GetTextValue("Mods.LunaticMovset.Mages.Dismissed"));
					return;
				}
			}

			form.PoseSummon(30);
			form.Sound(SoundID.Item44);
			form.Spawn<StarDragon>(form.Player.Center, new Vector2(form.Player.direction * 6f, -6f), damage, 4f, segments);
		}

		public override void AI()
		{
			if (!OwnerInForm)
			{
				Projectile.Kill();
				return;
			}

			if (Age == 0 && !Persistent)
			{
				Projectile.timeLeft = (int)Projectile.ai[1];
				SoundEngine.PlaySound(SoundID.Roar with { Pitch = 0.4f }, Projectile.Center);
			}

			if (Persistent)
			{
				Projectile.timeLeft = 2;
			}

			Projectile.localAI[0]++;
			Steer();
			Record();

			Lighting.AddLight(Projectile.Center, Palette.Hot.ToVector3() * Size);

			if (Main.rand.NextBool(3))
			{
				Vector2 at = PointAlong(Main.rand.Next(Segments + 1));
				Dust dust = Dust.NewDustPerfect(at, DustID.BlueTorch, Main.rand.NextVector2Circular(1f, 1f), 0, Color.White, 1.2f * Size);
				dust.noGravity = true;
			}
		}

		private void Steer()
		{
			float speed = Speed * (0.8f + 0.2f * Size);
			NPC target = FindTarget(Range * Size);
			Vector2 goal;

			if (target != null)
			{
				goal = target.Center;
			}
			else
			{
				// Circles lazily around the cultist while there is nothing to hunt.
				float angle = Age * 0.03f;
				goal = Owner.Center + angle.ToRotationVector2() * IdleRadius * Size;
			}

			Vector2 wanted = (goal - Projectile.Center).SafeNormalize(Vector2.UnitY) * speed;
			Projectile.velocity = Vector2.Lerp(Projectile.velocity, wanted, Turn).SafeNormalize(Vector2.UnitY) * speed;
			Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;

			if (Vector2.Distance(Projectile.Center, Owner.Center) > 2400f)
			{
				Projectile.Center = Owner.Center;
				path.Clear();
			}
		}

		private void Record()
		{
			path.Insert(0, Projectile.Center);
			int keep = (int)(Segments * SegmentSpacing * Size / Speed) + 4;

			if (path.Count > keep)
			{
				path.RemoveRange(keep, path.Count - keep);
			}
		}

		// Where segment i sits: 0 is the head, then evenly along the recorded path.
		private Vector2 PointAlong(int segment)
		{
			if (segment == 0 || path.Count == 0)
			{
				return Projectile.Center;
			}

			float wanted = segment * SegmentSpacing * Size;
			float travelled = 0f;

			for (int i = 1; i < path.Count; i++)
			{
				float step = Vector2.Distance(path[i - 1], path[i]);

				if (travelled + step >= wanted)
				{
					return Vector2.Lerp(path[i - 1], path[i], (wanted - travelled) / Math.Max(step, 0.01f));
				}

				travelled += step;
			}

			return path[^1];
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			float radius = SegmentRadius * Size;

			for (int i = 0; i <= Segments; i++)
			{
				Vector2 closest = Vector2.Clamp(PointAlong(i), targetHitbox.TopLeft(), targetHitbox.BottomRight());

				if (Vector2.Distance(closest, PointAlong(i)) <= radius)
				{
					return true;
				}
			}

			return false;
		}

		public override bool PreDraw(ref Color lightColor)
		{
			ElementPalette palette = Palette;
			float size = Size;

			// Tail first, so the head is drawn on top.
			for (int i = Segments; i >= 0; i--)
			{
				Vector2 here = PointAlong(i);
				Vector2 ahead = PointAlong(Math.Max(0, i - 1));
				float rotation = i == 0 ? Projectile.rotation : (ahead - here).ToRotation() + MathHelper.PiOver2;
				Vector2 screen = here - Main.screenPosition;

				SpriteArt art = i == 0 ? Spellbook.DragonHeadArt : i == Segments ? Spellbook.DragonTailArt : i % 2 == 0 ? Spellbook.DragonBodyAltArt : Spellbook.DragonBodyArt;
				ProceduralTextures.Draw(ProceduralTextures.Glow, screen, Glow(palette.Hot) * 0.35f, 60f * size);
				art.Draw(screen, 0, rotation, Color.White, size);
			}

			return false;
		}
	}
}
