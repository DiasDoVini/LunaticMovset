using LunaticMovset.Content.Elements.Buffs;
using LunaticMovset.Content.Elements.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace LunaticMovset.Content.Elements
{
	// The electromancer: the snappiest flight; sparks that leap between enemies, a
	// crackling arc and thunderbolts; a ride on a bolt of lightning; and a storm of wrath.
	// Signatures after: Kakashi (Chidori) and Sasuke (Kirin).
	public class LightningKit : ElementKit
	{
		private const int RideTicks = 10;
		private const float RideSpeed = 40f;
		private const float RideSteering = 0.1f;
		private const int RideDamage = 55;
		private const int ChidoriDamage = 160;
		private const int StormDamage = 90;
		private const int StormDuration = 360;

		public override Element Element => Element.Lightning;

		public override float FlightSpeed => 8.5f;

		public override float FlightAcceleration => 0.3f;

		public override int MovementCooldown => 40;

		protected override SpellAction[] CreateSpells() => new SpellAction[]
		{
			// Sparks that jump to a second enemy.
			Repeat(7, form =>
			{
				form.PoseCast(8);
				form.Sound(SoundID.Item12 with { Volume = 0.5f, MaxInstances = 4 });
				Cast.Bolt(form, Spellbook.Spark, form.Hands, form.Aim.RotatedByRandom(0.1f) * 22f, form.Damage(22), 2f);
			}),

			// Arc beam.
			Channel(60, (form, slot) =>
			{
				form.Sound(SoundID.Item93);
				Cast.Beam(form, Spellbook.ArcBeam, form.Damage(20), 180, slot);
			}),

			// Thunderbolt from the sky.
			Tap(70, form =>
			{
				form.PoseCast(16);
				Cast.Blast(form, Main.MouseWorld, form.Damage(120), 130f, lightning: true);
				Common.SpellDistortionSystem.SetBrightness(0.3f);
			}),

			// Shift: Chidori (Kakashi, Naruto): a hand of lightning driven through everything
			// between the mage and the cursor.
			Tap(120, form =>
			{
				form.MoveTimer = RideTicks;
				form.MoveDirection = form.Aim;
				form.PoseCast(RideTicks + 4);
				form.Sound(SoundID.Item93 with { Pitch = 0.5f, Volume = 1.3f });
				form.Burst(DustID.Electric, 30, 6f);
				form.Spawn<ElementAura>(form.Player.Center, Vector2.Zero, form.Damage(ChidoriDamage), 8f, (float)Element.Lightning, RideTicks);
			}),

			// Shift: chain lightning, leaping from the enemy nearest the cursor.
			Tap(50, form =>
			{
				form.PoseCast(14);
				NPC first = Chain.Nearest(Main.MouseWorld, 360f);

				if (first == null)
				{
					Chain.Arc(form.Player, form.Hands, Main.MouseWorld, form.Damage(60), Element.Lightning);
					return;
				}

				Chain.Arc(form.Player, form.Hands, first.Center, form.Damage(60), Element.Lightning);
				Chain.Strike(form.Player, first.Center, first.whoAmI, 6, 320f, form.Damage(60), Element.Lightning);
			}),

			// Shift: lightning rod, planted in the ground under the cursor.
			Tap(300, form =>
			{
				form.PoseCast(16);
				form.Spawn<LightningRod>(Cast.GroundAtCursor(), Vector2.Zero, form.Damage(55), 4f, form.Duration(420));
			}),

			// Ctrl: plasma charge, which blasts a crater in the terrain.
			Tap(30, form =>
			{
				form.PoseCast(12);
				form.Sound(SoundID.Item92);
				Cast.Bolt(form, Spellbook.PlasmaCharge, form.Hands, form.Aim * 14f, form.Damage(50), 5f);
			}),

			// Ctrl: thunder wisps.
			Summon(Spellbook.ThunderWisp, 20),

			// Ctrl: tesla coil.
			Sentry(Spellbook.TeslaCoil, 32, 300, 1800),

			// Alt: overcharge.
			Empower<Overcharge>(1200, 900),

			// Alt: galvanize, with a jolt of healing.
			Tap(1800, form =>
			{
				form.Buff<Galvanize>(900);
				form.Heal(0.1f);
				form.PoseSummon(24);
				form.Sound(SoundID.Item93);
				form.Burst(30, 6f);
			}),

			// Alt: storm ward.
			Ward(45),
		};

		public override void UpdatePassive(ElementalFormPlayer form)
		{
			Player player = form.Player;
			player.buffImmune[BuffID.Electrified] = true;
			player.moveSpeed += 0.1f;
			Lighting.AddLight(player.Center, 0.5f, 0.5f, 0.2f);

			if (Main.rand.NextBool(10))
			{
				Dust dust = Dust.NewDustDirect(player.position, player.width, player.height, DustID.Electric, 0f, 0f, 0, default, 0.7f);
				dust.noGravity = true;
				dust.velocity *= 0.5f;
			}
		}

		// Bolt Ride: the mage becomes a streak of lightning, untouchable and hurting all it
		// passes through, and lands with a crack of thunder.
		public override void Movement(ElementalFormPlayer form, Vector2 direction)
		{
			form.MoveTimer = RideTicks;
			form.MoveDirection = direction;
			form.Sound(SoundID.Item94);
			form.Burst(DustID.Electric, 24, 6f);
			form.Spawn<ElementAura>(form.Player.Center, Vector2.Zero, form.Damage(RideDamage), 4f, (float)Element.Lightning, RideTicks);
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
				form.MoveDirection = Vector2.Lerp(form.MoveDirection, input, RideSteering).SafeNormalize(input);
			}

			Player player = form.Player;
			player.velocity = form.MoveDirection * RideSpeed;
			player.maxFallSpeed = RideSpeed;

			Dust dust = Dust.NewDustDirect(player.position, player.width, player.height, DustID.Electric);
			dust.noGravity = true;
			dust.velocity = -form.MoveDirection * 3f;

			if (form.MoveTimer == 0)
			{
				player.velocity = form.MoveDirection * 6f;

				if (player.whoAmI == Main.myPlayer)
				{
					Cast.Blast(form, player.Center, form.Damage(RideDamage), 110f);
				}
			}

			return true;
		}

		public override bool Invulnerable(ElementalFormPlayer form)
		{
			return form.MoveTimer > 0;
		}

		public override void Ultimate(ElementalFormPlayer form)
		{
			form.Spawn<ElementRite>(form.Player.Center, Vector2.Zero, form.Damage(StormDamage), 5f, (float)Element.Lightning, form.Duration(StormDuration));
		}
	}
}
