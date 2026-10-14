using LunaticMovset.Content.Elements.Buffs;
using LunaticMovset.Content.Elements.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace LunaticMovset.Content.Elements
{
	// The aeromancer: the fastest flight and a blade for every stroke. Wind blades, a slash
	// drawn with the cursor and cut along its whole length, a thousand cuts across a point,
	// the Duke Fishron's sharknado and a gust that clears the air, a wyvern and harpy feathers;
	// a short blink that can be chained; and a hurricane to finish.
	// Signatures after: Zoro and Temari (flying slashes, great sickle weasel).
	// Boss art: Wyvern, Duke Fishron (sharknado), Harpy.
	public class AirKit : ElementKit
	{
		private const int SickleBlades = 7;
		private const float SickleSpacing = 40f;
		private const float BlinkDistance = 200f;
		private const float BlinkStep = 8f;
		private const float BlinkCarry = 10f;
		private const int HurricaneDamage = 30;
		private const int HurricaneDuration = 420;
		private const int WyvernCooldown = 900;
		private const int WyvernDamage = 48;
		private const int WyvernDuration = 720;

		// 14 segments at size 2.2 (see ElementSerpent).
		private const int WyvernShape = 22 * 100 + 14;

		public override Element Element => Element.Air;

		// Air is the quickest of all.
		public override float FlightSpeed => 9f;

		public override float FlightAcceleration => 0.25f;

		// Short, so blinks can be chained.
		public override int MovementCooldown => 14;

		protected override SpellAction[] CreateSpells() => new SpellAction[]
		{
			// Wind blades.
			Repeat(10, form =>
			{
				form.PoseCast(10);
				form.Sound(SoundID.Item7);
				form.Spawn<WindBlade>(form.Hands, form.Aim * 18f, form.Damage(28), 4f);
			}),

			// Drawn slash: hold and draw a stroke with the cursor, let go to cut along it.
			Channel(40, (form, slot) =>
			{
				form.Sound(SoundID.Item7 with { Pitch = 0.4f });
				form.Spawn<DrawnSlash>(form.Player.Center, Vector2.Zero, form.Damage(70), 6f, slot);
			}),

			// Gust.
			Tap(50, form =>
			{
				form.PoseCast(14);
				form.Spawn<GustWave>(form.Player.Center, form.Aim, form.Damage(40), 10f);
			}),

			// Shift: a thousand cuts across the cursor.
			Tap(80, form =>
			{
				form.PoseCast(16);
				form.Spawn<ThousandCuts>(Main.MouseWorld, Vector2.Zero, form.Damage(26), 2f, 10 + (int)(form.Power.PoolProgress * 8f));
			}),

			// Shift: tornado along the ground.
			Tap(120, form =>
			{
				form.PoseCast(16);
				Player player = form.Player;
				float direction = Main.MouseWorld.X >= player.Center.X ? 1f : -1f;
				Vector2 ground = ElementProjectile.FindGround(player.Center + new Vector2(direction * 60f, 0f));
				form.Spawn<Tornado>(ground, new Vector2(direction * 5f, 0f), form.Damage(20), 2f, form.Duration(240));
			}),

			// Shift: great sickle weasel (Temari, Naruto): a wall of wind blades swept forward.
			Tap(90, form =>
			{
				form.PoseCast(16);
				form.Sound(SoundID.Item7 with { Pitch = -0.5f, Volume = 1.2f });
				Vector2 side = form.Aim.RotatedBy(MathHelper.PiOver2);

				for (int i = 0; i < SickleBlades; i++)
				{
					float offset = (i - (SickleBlades - 1) / 2f) * SickleSpacing;
					form.Spawn<WindBlade>(form.Hands + side * offset, form.Aim * 16f, form.Damage(34), 5f);
				}

				form.Spawn<GustWave>(form.Player.Center, form.Aim, form.Damage(20), 12f);
			}),

			// Ctrl: wind drill, which cuts a narrow tunnel.
			Tap(12, form =>
			{
				form.PoseCast(8);
				form.Sound(SoundID.Item7 with { Pitch = -0.3f });
				Cast.Bolt(form, Spellbook.WindDrill, form.Hands, form.Aim * 14f, form.Damage(22));
			}),

			// Ctrl: a wyvern, the dragon of the sky, called down to hunt beside the mage.
			Tap(WyvernCooldown, form =>
			{
				form.PoseSummon(20);
				form.Sound(SoundID.NPCHit7 with { Pitch = -0.3f });
				form.Spawn<ElementSerpent>(form.Player.Center - new Vector2(0f, 120f), form.Aim * 12f, form.Damage(WyvernDamage), 6f, (float)Element.Air, form.Duration(WyvernDuration), WyvernShape);
			}),

			// Ctrl: wind chime sentry, loosing harpy feathers.
			Sentry(Spellbook.WindChime, 22, 300, 1800),

			// Alt: tailwind.
			Empower<Tailwind>(1200, 900),

			// Alt: second wind.
			Tap(1800, form =>
			{
				form.Heal(MathHelper.Lerp(0.15f, 0.3f, form.Power.PoolProgress));
				form.Buff<SecondWind>(480);
				ClearDebuffs(form.Player);
				form.PoseSummon(24);
				form.Sound(SoundID.Item4);
				form.Burst(30, 6f);
			}),

			// Alt: wind ward.
			Ward(35),
		};

		private static void ClearDebuffs(Player player)
		{
			for (int i = Player.MaxBuffs - 1; i >= 0; i--)
			{
				int type = player.buffType[i];

				if (type > 0 && Main.debuff[type] && !BuffID.Sets.NurseCannotRemoveDebuff[type])
				{
					player.DelBuff(i);
				}
			}
		}

		public override void UpdatePassive(ElementalFormPlayer form)
		{
			Player player = form.Player;
			player.noFallDmg = true;
			player.buffImmune[BuffID.WindPushed] = true;

			if (Main.rand.NextBool(8))
			{
				Dust dust = Dust.NewDustDirect(player.position, player.width, player.height, DustID.Cloud, 0f, 0f, 150);
				dust.noGravity = true;
				dust.velocity = -player.velocity * 0.2f;
			}
		}

		// Blink: steps forward up to a set distance, stopping short of any wall.
		public override void Movement(ElementalFormPlayer form, Vector2 direction)
		{
			Player player = form.Player;
			Vector2 start = player.Center;

			for (float travelled = 0f; travelled < BlinkDistance; travelled += BlinkStep)
			{
				Vector2 next = player.position + direction * BlinkStep;

				if (Collision.SolidCollision(next, player.width, player.height))
				{
					break;
				}

				player.position = next;
			}

			player.velocity = direction * BlinkCarry;
			player.fallStart = (int)(player.position.Y / 16f);
			form.Sound(SoundID.Item24);

			// A streak of wind between where the mage was and where they are now.
			for (int i = 0; i < 20; i++)
			{
				Vector2 along = Vector2.Lerp(start, player.Center, i / 19f);
				Dust dust = Dust.NewDustPerfect(along, DustID.Cloud, Main.rand.NextVector2Circular(2f, 2f), 100, Color.White, 1.5f);
				dust.noGravity = true;
			}

			Common.SpellDistortionSystem.AddPulse(start, 120f, 12f, 14, Palette.Hot, 0.15f);
		}

		public override void Ultimate(ElementalFormPlayer form)
		{
			form.Spawn<Hurricane>(form.Player.Center, Vector2.Zero, form.Damage(HurricaneDamage), 3f, form.Duration(HurricaneDuration));
		}
	}
}
