using LunaticMovset.Content.Elements.Buffs;
using LunaticMovset.Content.Elements.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace LunaticMovset.Content.Elements
{
	// The geomancer: slow, sturdy flight and a tough body; thrown stones, rows of spikes
	// and a boulder grown overhead; a leap that ends in a seismic slam; and an earthquake.
	// Signatures after: Gaara (sand coffin and burial) and Toph (seismic sense).
	public class EarthKit : ElementKit
	{
		private const int SpikeCount = 8;
		private const float SpikeSpacing = 52f;
		private const int SpikeDelay = 3;
		private const int LeapTicks = 16;
		private const float LeapSpeed = 20f;
		private const int SlamDamage = 90;
		private const float SlamRadius = 170f;
		private const int QuakeDamage = 60;
		private const int QuakeDuration = 240;

		public override Element Element => Element.Earth;

		// Earth is heavy: slower flight, but firm.
		public override float FlightSpeed => 5.2f;

		public override float FlightAcceleration => 0.14f;

		public override int MovementCooldown => 60;

		protected override SpellAction[] CreateSpells() => new SpellAction[]
		{
			// Thrown stones, lobbed a little high since they drop along the way.
			Repeat(12, form =>
			{
				form.PoseCast(12);
				form.Sound(SoundID.Item1 with { Pitch = -0.3f });
				Vector2 velocity = (form.Aim + new Vector2(0f, -0.12f)).SafeNormalize(form.Aim) * 14f;
				form.Spawn<RockShard>(form.Hands, velocity, form.Damage(36), 4f);
			}),

			// A row of spikes walking out toward the cursor.
			Tap(70, SpikeRow),

			// Boulder: grows overhead while held, thrown on release.
			RaiseBoulder,

			// Shift: a shotgun of pebbles.
			Repeat(34, form =>
			{
				form.PoseCast(12);
				form.Sound(SoundID.Item1 with { Pitch = -0.5f });
				Cast.Fan(form, Spellbook.Pebble, 5, 0.45f, 13f, form.Damage(22), 4f);
			}),

			// Shift: a great stone pillar under the cursor.
			Tap(90, form =>
			{
				form.PoseCast(16);
				form.Spawn<StoneSpike>(Cast.GroundAtCursor(), Vector2.Zero, form.Damage(110), 8f, 0f, 2.4f);
			}),

			// Shift: sand coffin (Gaara, Naruto): sand wraps the enemy nearest the cursor, then the
			// sand burial crushes it.
			Tap(150, form =>
			{
				NPC target = Chain.Nearest(Main.MouseWorld, 350f);

				if (target == null)
				{
					form.NoTarget();
					return;
				}

				form.PoseCast(16);
				form.Spawn<SandCoffin>(target.Center, Vector2.Zero, form.Damage(60), 0f, target.whoAmI);
			}),

			// Ctrl: tunnel drill, which bores a wide passage.
			Tap(40, form =>
			{
				form.PoseCast(14);
				form.Sound(SoundID.Item69);
				Cast.Bolt(form, Spellbook.TunnelDrill, form.Hands, form.Aim * 7f, form.Damage(40), 6f);
			}),

			// Ctrl: stone golems.
			Summon(Spellbook.Golem, 34),

			// Ctrl: crystal turret.
			Sentry(Spellbook.CrystalTurret, 30, 300, 1800),

			// Alt: stoneskin.
			Empower<Stoneskin>(1200, 900),

			// Alt: Gaia's vigour, with a burst of healing.
			Tap(1800, form =>
			{
				form.Buff<GaiaVigor>(900);
				form.Heal(0.15f);
				form.PoseSummon(24);
				form.Sound(SoundID.Item4);
				form.Burst(30, 6f);
			}),

			// Alt: stone ward.
			Ward(50),
		};

		private static void SpikeRow(ElementalFormPlayer form)
		{
			form.PoseCast(16);
			Player player = form.Player;
			float direction = Main.MouseWorld.X >= player.Center.X ? 1f : -1f;
			int damage = form.Damage(60);

			for (int i = 1; i <= SpikeCount; i++)
			{
				Vector2 above = player.Center + new Vector2(direction * SpikeSpacing * i, -40f);
				Vector2 ground = ElementProjectile.FindGround(above);
				form.Spawn<StoneSpike>(ground, Vector2.Zero, damage, 4f, i * SpikeDelay, 0.8f + i * 0.08f);
			}
		}

		private static void RaiseBoulder(ElementalFormPlayer form, int slot, bool pressed, bool held)
		{
			if (pressed)
			{
				if (!form.Ready(slot))
				{
					form.ShowCooldown(slot);
					return;
				}

				form.StartCooldown(slot, 90);
				form.Charge = 0f;
				form.Sound(SoundID.Item69);
				form.Spawn<Projectiles.Boulder>(form.Player.Center, Vector2.Zero, form.Damage(80), 8f, 1f, 0f, slot);
				return;
			}

			if (held && form.Charge < Projectiles.Boulder.MaxCharge)
			{
				form.Charge = MathHelper.Min(form.Charge + form.Power.ChargeSpeed, Projectiles.Boulder.MaxCharge);
				form.PoseCast(4);

				if (form.Charge >= Projectiles.Boulder.MaxCharge)
				{
					form.Sound(SoundID.MaxMana);
				}
			}
		}

		public override void UpdatePassive(ElementalFormPlayer form)
		{
			Player player = form.Player;
			float progress = form.Power.PoolProgress;

			player.statDefense += (int)MathHelper.Lerp(15f, 40f, progress);
			player.endurance += MathHelper.Lerp(0.05f, 0.12f, progress);
			player.noKnockback = true;

			// Toph's seismic sense: every creature nearby is felt through the ground.
			player.detectCreature = true;
		}

		// Seismic Leap: a heavy jump that ends by slamming into the ground.
		public override void Movement(ElementalFormPlayer form, Vector2 direction)
		{
			// Sideways leaps arc upward a little.
			if (direction.Y == 0f)
			{
				direction = (direction + new Vector2(0f, -0.35f)).SafeNormalize(direction);
			}

			form.MoveTimer = LeapTicks;
			form.MoveDirection = direction;
			form.Sound(SoundID.Item69);
			form.Burst(DustID.Dirt, 20, 5f);
		}

		public override bool UpdateMovement(ElementalFormPlayer form, Vector2 input)
		{
			if (form.MoveTimer <= 0)
			{
				return false;
			}

			Player player = form.Player;
			form.MoveTimer--;

			// The leap slows as it rises and the landing comes down hard.
			float progress = 1f - form.MoveTimer / (float)LeapTicks;
			player.velocity = form.MoveDirection * LeapSpeed * (1f - progress * 0.6f) + new Vector2(0f, progress * 14f);
			player.maxFallSpeed = LeapSpeed;

			bool landed = progress > 0.3f && Collision.SolidCollision(player.position + new Vector2(0f, player.height), player.width, 6);

			if (form.MoveTimer == 0 || landed)
			{
				form.MoveTimer = 0;
				Slam(form);
			}

			return true;
		}

		private static void Slam(ElementalFormPlayer form)
		{
			Player player = form.Player;
			player.velocity *= 0.2f;

			if (player.whoAmI == Main.myPlayer)
			{
				form.Spawn<ElementBlast>(player.Bottom, Vector2.Zero, form.Damage(SlamDamage), 9f, (float)Element.Earth, SlamRadius);

				// A small crown of spikes around the landing.
				for (int i = -1; i <= 1; i += 2)
				{
					Vector2 ground = ElementProjectile.FindGround(player.Center + new Vector2(i * 70f, -20f));
					form.Spawn<StoneSpike>(ground, Vector2.Zero, form.Damage(SlamDamage) / 2, 4f, 2f, 1.1f);
				}
			}
		}

		public override void Ultimate(ElementalFormPlayer form)
		{
			form.Spawn<EarthquakeRite>(form.Player.Center, Vector2.Zero, form.Damage(QuakeDamage), 4f, form.Duration(QuakeDuration));
		}
	}
}
