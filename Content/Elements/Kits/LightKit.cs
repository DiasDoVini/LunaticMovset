using LunaticMovset.Content.Elements.Buffs;
using LunaticMovset.Content.Elements.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace LunaticMovset.Content.Elements
{
	// The photomancer: the weapons of light, after Gilgamesh and his treasury. Nightglow
	// darts, the Last Prism's converging beams, a Rainbow Rod steered by the cursor,
	// Kaleidoscope lances, a rain of ethereal lances, Excalibur's swing, Terraprisma blades, a
	// sacred sword and the Sun Dance; a dash at the speed of light; and the Gate of Babylon,
	// worn with the Empress of Light's wings.
	// Signatures after: Gilgamesh (Gate of Babylon) and the Empress of Light.
	public class LightKit : ElementKit
	{
		private const float FlashDistance = 400f;
		private const int RainSwords = 10;
		private const int ExtraRainSwords = 6;
		private const float RainSpread = 220f;
		private const float RainHeight = 440f;
		private const float RainSpeed = 24f;
		private const int GateDamage = 70;
		private const int GateDuration = 420;
		private const float FlashStep = 8f;
		private const int FlashDamage = 60;
		private const int FlashGuard = 14;
		private const int SunDanceDamage = 45;
		private const int SunDanceTicks = 100;

		public override Element Element => Element.Light;

		public override float FlightSpeed => 7.5f;

		public override float FlightAcceleration => 0.2f;

		public override int MovementCooldown => 45;

		protected override SpellAction[] CreateSpells() => new SpellAction[]
		{
			// Seeking darts of light.
			Repeat(10, form =>
			{
				form.PoseCast(10);
				form.Sound(SoundID.Item9 with { Volume = 0.5f, MaxInstances = 4 });
				Cast.Bolt(form, Spellbook.LightDart, form.Hands, form.Aim.RotatedByRandom(0.2f) * 16f, form.Damage(26), 2f);
			}),

			// Last Prism: six rainbow beams that converge on the cursor as they are held.
			Channel(60, (form, slot) =>
			{
				form.Sound(SoundID.Item15);
				form.Spawn<LastPrism>(form.Player.Center, form.Aim, form.Damage(30), 1f, slot, form.Duration(240));
			}),

			// Rainbow Rod: an orb of light that follows the cursor while held.
			Channel(45, (form, slot) =>
			{
				form.PoseCast(14);
				form.Sound(SoundID.Item9);
				form.Spawn<RainbowRod>(form.Hands, form.Aim * 8f, form.Damage(44), 3f, slot);
			}),

			// Shift: a fan of prism shards in every colour.
			Repeat(26, form =>
			{
				form.PoseCast(12);
				form.Sound(SoundID.Item9);
				Cast.Fan(form, Spellbook.PrismShard, 5, 0.5f, 17f, form.Damage(20), 2f, rainbow: true);
			}),

			// Shift: sword rain: the Empress's ethereal lances, and a few blades of the treasury,
			// fall from gates in the sky onto the cursor.
			Tap(90, SwordRain),

			// Shift: Excalibur: a great sword of light swung in an arc, its edge flying on.
			Tap(70, form =>
			{
				form.Spawn<LightSwordSwing>(form.Player.Center, Vector2.Zero, form.Damage(85), 8f, form.Player.direction, form.Aim.ToRotation());
			}),

			// Ctrl: laser drill, which melts a path through terrain.
			Channel(20, (form, slot) =>
			{
				form.Sound(SoundID.Item15 with { Pitch = 0.5f });
				Cast.Beam(form, Spellbook.LaserDrill, form.Damage(18), 900, slot);
			}),

			// Ctrl: terraprisma, rainbow blades that hunt beside the mage.
			Summon(Spellbook.Fairy, 24),

			// Ctrl: sacred sword, planted at the cursor, firing light and mending the mage.
			Sentry(Spellbook.Beacon, 24, 360, 1800),

			// Alt: radiance.
			Empower<Radiance>(1200, 900),

			// Alt: blessing, a large heal that also wards off ailments, and the Empress's Sun
			// Dance: blades of sunlight wheel around the mage.
			Tap(1800, form =>
			{
				form.Heal(MathHelper.Lerp(0.25f, 0.4f, form.Power.PoolProgress));
				form.Buff<Blessing>(600);
				form.Spawn<SunDance>(form.Player.Center, Vector2.Zero, form.Damage(SunDanceDamage), 4f, form.Duration(SunDanceTicks));
				form.PoseSummon(24);
				form.Sound(SoundID.Item29);
				form.Burst(40, 7f);
			}),

			// Alt: divine ward.
			Ward(45),
		};

		private static void SwordRain(ElementalFormPlayer form)
		{
			form.PoseSummon(20);
			form.Sound(SoundID.Item29 with { Pitch = 0.2f });
			int count = RainSwords + (int)(form.Power.PoolProgress * ExtraRainSwords);

			for (int i = 0; i < count; i++)
			{
				float offset = Main.rand.NextFloat(-RainSpread, RainSpread);
				Vector2 from = Main.MouseWorld + new Vector2(offset, -RainHeight - Main.rand.NextFloat(150f));
				Vector2 to = Main.MouseWorld + new Vector2(offset * 0.35f, 0f);
				Vector2 velocity = (to - from).SafeNormalize(Vector2.UnitY) * RainSpeed;
				form.Spawn<BabylonWeapon>(from, velocity, form.Damage(55), 4f, BabylonArsenal.RandomRain(), 10 + i * 3);
			}
		}

		public override void UpdatePassive(ElementalFormPlayer form)
		{
			Player player = form.Player;
			player.lifeRegen += 4;
			player.nightVision = true;
			player.buffImmune[BuffID.Darkness] = true;
			player.buffImmune[BuffID.Blackout] = true;
			player.buffImmune[BuffID.Obstructed] = true;
			Lighting.AddLight(player.Center, 1f, 0.95f, 0.75f);

			if (Main.rand.NextBool(10))
			{
				Dust dust = Dust.NewDustDirect(player.position, player.width, player.height, DustID.GoldFlame, 0f, -1f, 0, default, 0.9f);
				dust.noGravity = true;
			}
		}

		// Light Speed: the mage crosses a long stretch in an instant, leaving a beam of
		// light that burns everything along the way.
		public override void Movement(ElementalFormPlayer form, Vector2 direction)
		{
			Player player = form.Player;
			Vector2 start = player.Center;

			for (float travelled = 0f; travelled < FlashDistance; travelled += FlashStep)
			{
				Vector2 next = player.position + direction * FlashStep;

				if (Collision.SolidCollision(next, player.width, player.height))
				{
					break;
				}

				player.position = next;
			}

			player.velocity = direction * 8f;
			player.fallStart = (int)(player.position.Y / 16f);
			form.MoveTimer = FlashGuard;
			form.Sound(SoundID.Item9);

			if (player.whoAmI == Main.myPlayer)
			{
				Chain.Arc(player, start, player.Center, form.Damage(FlashDamage), Element.Light);
			}

			Common.SpellDistortionSystem.AddPulse(start, 150f, 14f, 16, Palette.Hot, 0.2f);
		}

		// A few ticks of grace after the dash.
		public override bool UpdateMovement(ElementalFormPlayer form, Vector2 input)
		{
			if (form.MoveTimer > 0)
			{
				form.MoveTimer--;
			}

			return false;
		}

		public override bool Invulnerable(ElementalFormPlayer form)
		{
			return form.MoveTimer > 0;
		}

		public override void Ultimate(ElementalFormPlayer form)
		{
			form.Spawn<GateOfBabylon>(form.Player.Center, Vector2.Zero, form.Damage(GateDamage), 4f, form.Duration(GateDuration));
		}
	}
}
