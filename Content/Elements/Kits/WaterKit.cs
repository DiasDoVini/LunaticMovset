using LunaticMovset.Content.Elements.Buffs;
using LunaticMovset.Content.Elements.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace LunaticMovset.Content.Elements
{
	// The hydromancer: flowing, drifting flight; bubbles, a pressure jet and whirlpools; a
	// technique that turns the body into a surging current; and a tsunami to finish.
	// Signatures after: Tobirama and Kisame (water dragon bullet).
	public class WaterKit : ElementKit
	{
		private const int TideDamage = 45;
		private const int TideTicks = 24;
		private const float TideSpeed = 24f;
		private const float TideSteering = 0.2f;
		private const int TsunamiDamage = 450;
		private const float TsunamiSpeed = 20f;
		private const float TsunamiStartDistance = 1100f;

		public override Element Element => Element.Water;

		// Water drifts: it glides fast but turns and stops slowly.
		public override float FlightSpeed => 7f;

		public override float FlightAcceleration => 0.1f;

		public override int MovementCooldown => 45;

		protected override SpellAction[] CreateSpells() => new SpellAction[]
		{
			// Bubble barrage.
			Repeat(9, form =>
			{
				form.PoseCast(10);
				form.Sound(SoundID.Item85 with { Volume = 0.5f });
				form.Spawn<WaterBolt>(form.Hands, form.Aim.RotatedByRandom(0.08f) * 15f, form.Damage(30), 2f);
			}),

			// Hydro jet.
			Channel(60, (form, slot) =>
			{
				form.Sound(SoundID.Item13);
				Cast.Beam(form, Spellbook.WaterJet, form.Damage(24), 180, slot);
			}),

			// Whirlpool.
			Tap(200, form =>
			{
				form.PoseCast(16);
				form.Spawn<Whirlpool>(Main.MouseWorld, Vector2.Zero, form.Damage(22), 0f, form.Duration(300));
			}),

			// Shift: ice shards.
			Repeat(22, form =>
			{
				form.PoseCast(12);
				form.Sound(SoundID.Item28);
				Cast.Fan(form, Spellbook.IceShard, 3, 0.25f, 16f, form.Damage(32));
			}),

			// Shift: water dragon bullet (Tobirama, Naruto): a serpent of water that hunts.
			Tap(150, form =>
			{
				form.PoseCast(16);
				form.Spawn<ElementSerpent>(form.Hands, form.Aim * 16f, form.Damage(45), 6f, (float)Element.Water, form.Duration(240), 16 * 100 + 14);
			}),

			// Shift: bubble prison, around the enemy nearest the cursor.
			Tap(200, form =>
			{
				NPC target = Chain.Nearest(Main.MouseWorld, 300f);

				if (target == null)
				{
					form.NoTarget();
					return;
				}

				form.PoseCast(16);
				form.Spawn<BubblePrison>(target.Center, Vector2.Zero, form.Damage(20), 0f, target.whoAmI);
			}),

			// Ctrl: hydro cutter, which slices through terrain.
			Channel(20, (form, slot) =>
			{
				form.Sound(SoundID.Item13 with { Pitch = 0.5f });
				Cast.Beam(form, Spellbook.HydroCutter, form.Damage(16), 900, slot);
			}),

			// Ctrl: water spirits.
			Summon(Spellbook.WaterSpirit, 24),

			// Ctrl: rain cloud.
			Tap(300, form =>
			{
				form.PoseSummon(24);
				Cast.Zone(form, Spellbook.RainCloud, Main.MouseWorld - new Vector2(0f, 260f), form.Damage(20), 420);
			}),

			// Alt: tidal flow.
			Empower<TidalFlow>(1200, 900),

			// Alt: healing spring.
			Tap(1800, form =>
			{
				form.PoseSummon(24);
				Cast.Zone(form, Spellbook.HealingSpring, form.Player.Bottom - new Vector2(0f, 20f), 0, 480);
			}),

			// Alt: water ward.
			Ward(40),
		};

		public override void UpdatePassive(ElementalFormPlayer form)
		{
			Player player = form.Player;
			player.gills = true;
			player.ignoreWater = true;
			player.accFlipper = true;
			player.breath = player.breathMax;

			if (Main.rand.NextBool(12))
			{
				Dust dust = Dust.NewDustDirect(player.position, player.width, player.height, DustID.Water);
				dust.noGravity = true;
				dust.velocity *= 0.3f;
			}
		}

		// Tide: the mage becomes a surge of water for a moment, steerable and untouchable.
		public override void Movement(ElementalFormPlayer form, Vector2 direction)
		{
			form.MoveTimer = TideTicks;
			form.MoveDirection = direction;
			form.Sound(SoundID.Item21);
			form.Burst(DustID.Water, 24, 5f);
			form.Spawn<ElementAura>(form.Player.Center, Vector2.Zero, form.Damage(TideDamage), 4f, (float)Element.Water, TideTicks);
		}

		public override bool UpdateMovement(ElementalFormPlayer form, Vector2 input)
		{
			if (form.MoveTimer <= 0)
			{
				return false;
			}

			form.MoveTimer--;

			if (input != Vector2.Zero)
			{
				form.MoveDirection = Vector2.Lerp(form.MoveDirection, input, TideSteering).SafeNormalize(input);
			}

			Player player = form.Player;
			player.velocity = form.MoveDirection * TideSpeed;
			player.maxFallSpeed = TideSpeed;

			Dust dust = Dust.NewDustDirect(player.position, player.width, player.height, DustID.Water);
			dust.noGravity = true;
			dust.velocity = -form.MoveDirection * 4f;

			return true;
		}

		public override bool Invulnerable(ElementalFormPlayer form)
		{
			return form.MoveTimer > 0;
		}

		// Tsunami: the wave starts off-screen behind the mage and rolls the way they face.
		public override void Ultimate(ElementalFormPlayer form)
		{
			Player player = form.Player;
			float direction = player.direction;
			Vector2 start = player.Center - new Vector2(direction * TsunamiStartDistance, 0f);
			form.Spawn<TsunamiWave>(start, new Vector2(direction * TsunamiSpeed, 0f), form.Damage(TsunamiDamage), 12f);
		}
	}
}
