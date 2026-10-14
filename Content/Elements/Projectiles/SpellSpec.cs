using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements.Projectiles
{
	// The generic spell projectiles (bolts, zones, beams, pillars, minions) are each one
	// class driven by a spec: a plain description of how that spell behaves and looks.
	// Specs are registered once, in Spellbook, and a projectile finds its spec through the
	// id stored in ai[0], which is all that has to travel over the network.
	public abstract class SpellSpec
	{
		public int Id { get; internal set; }

		public Element Element;
	}

	public static class SpecRegistry<T> where T : SpellSpec
	{
		private static readonly List<T> specs = new();

		public static T Register(T spec)
		{
			spec.Id = specs.Count;
			specs.Add(spec);
			return spec;
		}

		public static T Get(float id)
		{
			Spellbook.EnsureLoaded();
			int index = (int)id;
			return index >= 0 && index < specs.Count ? specs[index] : specs[0];
		}
	}

	// Makes sure every spec is registered before the first spell can arrive, including on
	// clients that only ever receive other players' spells.
	public class SpellbookSystem : ModSystem
	{
		public override void OnModLoad()
		{
			Spellbook.EnsureLoaded();
		}
	}

	// Helpers the kits use to cast the generic spells.
	public static class Cast
	{
		public static int Bolt(ElementalFormPlayer form, BoltSpec spec, Vector2 position, Vector2 velocity, int damage, float knockback = 3f, float extra = 0f)
		{
			return form.Spawn<SpellBolt>(position, velocity, damage, knockback, spec.Id, extra);
		}

		// Several bolts fanned out evenly around the aim; rainbow gives each its own hue.
		public static void Fan(ElementalFormPlayer form, BoltSpec spec, int count, float spread, float speed, int damage, float knockback = 3f, bool rainbow = false)
		{
			for (int i = 0; i < count; i++)
			{
				float offset = count == 1 ? 0f : MathHelper.Lerp(-spread / 2f, spread / 2f, i / (float)(count - 1));
				Vector2 velocity = form.Aim.RotatedBy(offset) * speed;
				form.Spawn<SpellBolt>(form.Hands, velocity, damage, knockback, spec.Id, rainbow ? (i + 0.5f) / count : 0f);
			}
		}

		public static int Zone(ElementalFormPlayer form, ZoneSpec spec, Vector2 position, int damage, int baseDuration, int slot = -1, float knockback = 2f)
		{
			return form.Spawn<SpellZone>(position, Vector2.Zero, damage, knockback, spec.Id, form.Duration(baseDuration), slot + 1);
		}

		public static int Beam(ElementalFormPlayer form, BeamSpec spec, int damage, int baseDuration, int slot)
		{
			return form.Spawn<SpellBeam>(form.Player.Center, form.Aim, damage, 1f, spec.Id, form.Duration(baseDuration), slot);
		}

		public static int Pillar(ElementalFormPlayer form, PillarSpec spec, Vector2 ground, int damage, int delay = 0)
		{
			return form.Spawn<SpellPillar>(ground, Vector2.Zero, damage, 4f, spec.Id, delay);
		}

		public static int Ward(ElementalFormPlayer form, int damage, int baseDuration)
		{
			return form.Spawn<SpellWard>(form.Player.Center, Vector2.Zero, damage, 6f, (float)form.Form, form.Duration(baseDuration));
		}

		// A burst of an element at a point.
		public static int Blast(ElementalFormPlayer form, Vector2 position, int damage, float radius, bool lightning = false)
		{
			return form.Spawn<ElementBlast>(position, Vector2.Zero, damage, 6f, (float)form.Form, radius, lightning ? 1f : 0f);
		}

		// The ground under the cursor, for spells that rise from the floor.
		public static Vector2 GroundAtCursor(float lift = 40f)
		{
			return ElementProjectile.FindGround(Main.MouseWorld - new Vector2(0f, lift), 60);
		}
	}
}
