using System;
using LunaticMovset.Content.Elements.Buffs;
using LunaticMovset.Content.Elements.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements
{
	// The cryomancer: gliding flight; shards, sickles and spikes of ice from the ground;
	// a frozen orb spraying shards in a spiral; a flash freeze that stops enemies dead and
	// a shatter that bursts whatever is frozen. Frozen enemies take more damage. A slide
	// on ice to move, and absolute zero to finish.
	// Signatures after: Todoroki (glacier) and Sub-Zero (ice clone).
	public class IceKit : ElementKit
	{
		private const int GlacierSpikes = 10;
		private const float GlacierSpacing = 55f;
		private const int SpikeCount = 5;
		private const float SpikeSpread = 120f;
		private const int SlideTicks = 22;
		private const float SlideSpeed = 22f;
		private const float SlideSteering = 0.12f;
		private const int SlideDamage = 40;
		private const float ChillBonus = 0.15f;
		private const float ShatterReach = 450f;
		private const int ShatterDamage = 50;
		private const float ShatterRadius = 110f;
		private const int ShatterShards = 6;
		private const int ZeroDamage = 70;
		private const int ZeroDuration = 300;

		public override Element Element => Element.Ice;

		// Ice glides: good speed, slow to turn.
		public override float FlightSpeed => 7f;

		public override float FlightAcceleration => 0.14f;

		public override int MovementCooldown => 45;

		protected override SpellAction[] CreateSpells() => new SpellAction[]
		{
			// Ice shards.
			Repeat(9, form =>
			{
				form.PoseCast(10);
				form.Sound(SoundID.Item28 with { Volume = 0.5f, MaxInstances = 4 });
				Cast.Bolt(form, Spellbook.IceShardBolt, form.Hands, form.Aim.RotatedByRandom(0.06f) * 17f, form.Damage(22), 2f);
			}),

			// Shatter: every frozen or frostbitten enemy near the cursor bursts apart.
			Tap(90, Shatter),

			// Glacier (Todoroki, My Hero Academia): a surge of ice races along the ground toward
			// the cursor, its spikes growing into a wall.
			Tap(100, form =>
			{
				form.PoseCast(18);
				form.Sound(SoundID.Item30 with { Pitch = -0.4f, Volume = 1.3f });
				float direction = Main.MouseWorld.X >= form.Player.Center.X ? 1f : -1f;

				for (int i = 1; i <= GlacierSpikes; i++)
				{
					Vector2 ground = ElementProjectile.FindGround(form.Player.Center + new Vector2(direction * GlacierSpacing * i, -40f));
					PillarSpec spec = i > GlacierSpikes / 2 ? Spellbook.IceGlacier : Spellbook.IceSpikePillar;
					Cast.Pillar(form, spec, ground, form.Damage(60), i * 2);
				}
			}),

			// Shift: ice sickles.
			Repeat(26, form =>
			{
				form.PoseCast(12);
				form.Sound(SoundID.Item71);
				Cast.Fan(form, Spellbook.IceSickle, 2, 0.3f, 11f, form.Damage(30), 3f);
			}),

			// Shift: frozen orb, spraying shards in a spiral as it drifts.
			Tap(150, form =>
			{
				form.PoseCast(16);
				form.Sound(SoundID.Item120);
				form.Spawn<FrozenOrb>(form.Hands, form.Aim * 4f, form.Damage(44), 3f);
			}),

			// Shift: flash freeze.
			Tap(300, form =>
			{
				form.PoseCast(16);
				Cast.Zone(form, Spellbook.FlashFreeze, Main.MouseWorld, form.Damage(30), 40);
			}),

			// Ctrl: ice spear, which bores through terrain.
			Tap(30, form =>
			{
				form.PoseCast(12);
				form.Sound(SoundID.Item28);
				Cast.Bolt(form, Spellbook.IceSpear, form.Hands, form.Aim * 12f, form.Damage(30), 3f);
			}),

			// Ctrl: frost sprites.
			Summon(Spellbook.FrostSprite, 22),

			// Ctrl: ice clone (Sub-Zero, Mortal Kombat): a frozen copy of the mage at the cursor
			// that freezes whatever comes near and shatters when it melts.
			Tap(480, form =>
			{
				form.PoseSummon(24);
				Vector2 ground = Cast.GroundAtCursor();
				form.Spawn<IceClone>(ground - new Vector2(0f, 21f), Vector2.Zero, form.Damage(90), 6f, form.Duration(600));
			}),

			// Alt: frostbite.
			Empower<Frostbite>(1200, 900),

			// Alt: glacial armor, with a little healing.
			Tap(1800, form =>
			{
				form.Buff<GlacialArmor>(900);
				form.Heal(0.1f);
				form.PoseSummon(24);
				form.Sound(SoundID.Item30);
				form.Burst(40, 7f);
			}),

			// Alt: ice ward.
			Ward(45),
		};

		// Frozen enemies near the cursor shatter for three times the damage, frostbitten ones
		// for the plain amount; each spits shards of itself outward.
		private static void Shatter(ElementalFormPlayer form)
		{
			int freeze = ModContent.BuffType<DeepFreeze>();
			int shattered = 0;

			foreach (NPC npc in Main.ActiveNPCs)
			{
				if (npc.friendly || npc.lifeMax <= 5 || Vector2.Distance(npc.Center, Main.MouseWorld) > ShatterReach)
				{
					continue;
				}

				int index = npc.FindBuffIndex(freeze);
				bool frozen = index >= 0;

				if (!frozen && !npc.HasBuff(BuffID.Frostburn2))
				{
					continue;
				}

				if (frozen)
				{
					npc.DelBuff(index);
				}

				int damage = form.Damage(ShatterDamage) * (frozen ? 3 : 1);
				form.Spawn<ElementBlast>(npc.Center, Vector2.Zero, damage, 6f, (float)Element.Ice, ShatterRadius, ElementBlast.NoDebuff);

				for (int i = 0; i < ShatterShards; i++)
				{
					Vector2 velocity = (MathHelper.TwoPi * i / ShatterShards).ToRotationVector2() * 12f;
					Cast.Bolt(form, Spellbook.IceShardBolt, npc.Center, velocity, form.Damage(ShatterDamage) / 3, 2f);
				}

				shattered++;
			}

			if (shattered == 0)
			{
				form.NoTarget();
				return;
			}

			form.PoseCast(16);
			form.Sound(SoundID.Item27 with { Volume = 1.3f, Pitch = -0.3f });
		}

		public override void UpdatePassive(ElementalFormPlayer form)
		{
			Player player = form.Player;
			form.ChillBonus += ChillBonus;
			player.iceSkate = true;
			player.buffImmune[BuffID.Chilled] = true;
			player.buffImmune[BuffID.Frozen] = true;
			player.buffImmune[BuffID.Frostburn] = true;
			player.buffImmune[BuffID.Frostburn2] = true;

			if (Main.rand.NextBool(10))
			{
				Dust dust = Dust.NewDustDirect(player.position, player.width, player.height, DustID.IceTorch, 0f, 0f, 100, default, 0.9f);
				dust.noGravity = true;
				dust.velocity *= 0.3f;
			}
		}

		// Glacial Slide: a long, steerable skate across a trail of frost, untouchable, that
		// ends in a burst of cold.
		public override void Movement(ElementalFormPlayer form, Vector2 direction)
		{
			form.MoveTimer = SlideTicks;
			form.MoveDirection = direction;
			form.Sound(SoundID.Item30);
			form.Burst(DustID.IceTorch, 30, 6f);
			form.Spawn<ElementAura>(form.Player.Center, Vector2.Zero, form.Damage(SlideDamage), 4f, (float)Element.Ice, SlideTicks);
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
				form.MoveDirection = Vector2.Lerp(form.MoveDirection, input, SlideSteering).SafeNormalize(input);
			}

			Player player = form.Player;
			player.velocity = form.MoveDirection * SlideSpeed;
			player.maxFallSpeed = SlideSpeed;

			Dust dust = Dust.NewDustDirect(player.position, player.width, player.height, DustID.IceTorch);
			dust.noGravity = true;
			dust.velocity = -form.MoveDirection * 2f;

			if (form.MoveTimer == 0 && player.whoAmI == Main.myPlayer)
			{
				player.velocity = form.MoveDirection * 5f;
				Cast.Blast(form, player.Center, form.Damage(SlideDamage), 130f);
			}

			return true;
		}

		public override bool Invulnerable(ElementalFormPlayer form)
		{
			return form.MoveTimer > 0;
		}

		public override void Ultimate(ElementalFormPlayer form)
		{
			form.Spawn<ElementRite>(form.Player.Center, Vector2.Zero, form.Damage(ZeroDamage), 4f, (float)Element.Ice, form.Duration(ZeroDuration));
		}
	}
}
