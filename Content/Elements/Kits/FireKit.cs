using LunaticMovset.Content.Elements.Buffs;
using LunaticMovset.Content.Elements.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace LunaticMovset.Content.Elements
{
	// The pyromancer: quick, aggressive flight; fireballs, a flamethrower and meteors; a
	// rocket burst that leaves the ground burning; and a sun of their own to finish.
	// Signatures after: Roy Mustang (flame alchemy snap) and Ace (fire fist).
	public class FireKit : ElementKit
	{
		private const float SnapRadius = 150f;
		private const float MeteorFallSpeed = 22f;
		private const float MeteorDropHeight = 800f;
		private const int RocketTicks = 18;
		private const float RocketSpeed = 26f;
		private const float RocketSteering = 0.15f;
		private const int TrailDamage = 22;
		private const int TrailInterval = 2;
		private const int SunDamage = 70;
		private const int SunDuration = 480;

		public override Element Element => Element.Fire;

		// Fire is eager: fast and snappy.
		public override float FlightSpeed => 7.5f;

		public override float FlightAcceleration => 0.22f;

		public override int MovementCooldown => 50;

		protected override SpellAction[] CreateSpells() => new SpellAction[]
		{
			// Fireballs.
			Repeat(14, form =>
			{
				form.PoseCast(12);
				form.Sound(SoundID.Item20);
				form.Spawn<Fireball>(form.Hands, form.Aim * 13f, form.Damage(34), 3f);
			}),

			// Flamethrower.
			Flamethrower,

			// Meteor.
			Tap(150, form =>
			{
				form.PoseSummon(24);
				form.Sound(SoundID.Item88);
				Vector2 target = Main.MouseWorld;
				Vector2 start = target + new Vector2(Main.rand.NextFloat(-250f, 250f), -MeteorDropHeight);
				Vector2 velocity = (target - start).SafeNormalize(Vector2.UnitY) * MeteorFallSpeed;
				form.Spawn<Meteor>(start, velocity, form.Damage(190), 8f, 0f, target.Y);
			}),

			// Shift: a scatter of bouncing embers.
			Repeat(30, form =>
			{
				form.PoseCast(12);
				form.Sound(SoundID.Item45);
				Cast.Fan(form, Spellbook.Ember, 6, 0.6f, 12f, form.Damage(20), 2f);
			}),

			// Shift: fire fist (Ace, One Piece): a colossal fist of flame that ploughs through all.
			Tap(120, form =>
			{
				form.PoseCast(18);
				form.Spawn<FireFist>(form.Hands, form.Aim * 18f, form.Damage(120), 10f);
			}),

			// Shift: flame alchemy (Roy Mustang, Fullmetal Alchemist): a snap of the fingers and
			// the air itself explodes at the cursor.
			Tap(45, form =>
			{
				form.PoseCast(12);
				form.Sound(SoundID.Item157 with { Pitch = 0.6f });
				Chain.Arc(form.Player, form.Hands, Main.MouseWorld, 0, Element.Fire);
				Cast.Blast(form, Main.MouseWorld, form.Damage(90), SnapRadius);
			}),

			// Ctrl: magma bore, which melts through terrain.
			Tap(20, form =>
			{
				form.PoseCast(12);
				form.Sound(SoundID.Item74 with { Volume = 0.6f });
				Cast.Bolt(form, Spellbook.MagmaBore, form.Hands, form.Aim * 9f, form.Damage(30));
			}),

			// Ctrl: phoenixes.
			Summon(Spellbook.Phoenix, 40),

			// Ctrl: brazier sentry.
			Sentry(Spellbook.Brazier, 36, 300, 1800),

			// Alt: kindled fury.
			Empower<KindledFury>(1200, 900),

			// Alt: phoenix blessing, which brings the mage back once.
			Empower<PhoenixBlessing>(5400, 3600),

			// Alt: flame ward.
			Ward(45),
		};

		// Held: a gout of flame every other tick.
		private static void Flamethrower(ElementalFormPlayer form, int slot, bool pressed, bool held)
		{
			form.PoseBeam(4);

			if (!form.Ready(slot))
			{
				return;
			}

			form.StartCooldown(slot, 2);

			if (Main.GameUpdateCount % 8 == 0)
			{
				form.Sound(SoundID.Item34);
			}

			for (int i = 0; i < 2; i++)
			{
				Vector2 velocity = form.Aim.RotatedByRandom(0.2f) * Main.rand.NextFloat(11f, 15f) + form.Player.velocity * 0.5f;
				form.Spawn<FlameJet>(form.Hands, velocity, form.Damage(14), 0.5f);
			}
		}

		public override void UpdatePassive(ElementalFormPlayer form)
		{
			Player player = form.Player;
			player.lavaImmune = true;
			player.fireWalk = true;
			player.buffImmune[BuffID.OnFire] = true;
			player.buffImmune[BuffID.OnFire3] = true;
			player.buffImmune[BuffID.Burning] = true;
			Lighting.AddLight(player.Center, 0.5f, 0.25f, 0.05f);

			if (Main.rand.NextBool(6))
			{
				Dust dust = Dust.NewDustDirect(player.position, player.width, player.height, DustID.Torch);
				dust.noGravity = true;
				dust.velocity = new Vector2(0f, -1.5f);
			}
		}

		// Rocket: a burst of flight that leaves burning ground behind it.
		public override void Movement(ElementalFormPlayer form, Vector2 direction)
		{
			form.MoveTimer = RocketTicks;
			form.MoveDirection = direction;
			form.Counter = 0;
			form.Sound(SoundID.Item45);
			form.Burst(DustID.Torch, 30, 7f);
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
				form.MoveDirection = Vector2.Lerp(form.MoveDirection, input, RocketSteering).SafeNormalize(input);
			}

			Player player = form.Player;
			player.velocity = form.MoveDirection * RocketSpeed;
			player.maxFallSpeed = RocketSpeed;

			if (++form.Counter % TrailInterval == 0 && player.whoAmI == Main.myPlayer)
			{
				form.Spawn<FlameJet>(player.Center, Vector2.Zero, form.Damage(TrailDamage), 0f, 0f, 1f);
			}

			return true;
		}

		public override void Ultimate(ElementalFormPlayer form)
		{
			form.Spawn<SunCore>(form.Player.Center - new Vector2(0f, 180f), Vector2.Zero, form.Damage(SunDamage), 4f, form.Duration(SunDuration));
		}
	}
}
