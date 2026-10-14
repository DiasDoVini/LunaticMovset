using System;
using LunaticMovset.Content.Elements.Projectiles;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements.Buffs
{
	// Each mage and cultist has a debuff of their own. The buffs only mark the enemy; what
	// they do lives in ElementDebuffNPC.
	public abstract class ElementDebuff : ModBuff
	{
		protected abstract int Icon { get; }

		public override string Texture => $"Terraria/Images/Buff_{Icon}";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}
	}

	// Water: soaked through, slow and easier to hurt.
	public class Soaked : ElementDebuff
	{
		protected override int Icon => BuffID.Wet;
	}

	// Fire: burning hard, and bursting into flame on death.
	public class Scorched : ElementDebuff
	{
		protected override int Icon => BuffID.Burning;
	}

	// Earth: turning to stone, very slow and with its armour cracked.
	public class Petrified : ElementDebuff
	{
		protected override int Icon => BuffID.Stoned;
	}

	// Air: swept off its feet, drifting helplessly in the air.
	public class Windswept : ElementDebuff
	{
		protected override int Icon => BuffID.WindPushed;
	}

	// Lightning: seized by the current again and again.
	public class Paralyzed : ElementDebuff
	{
		protected override int Icon => BuffID.Electrified;
	}

	// Void: crushed by its own weight, dragged to the ground.
	public class Crushed : ElementDebuff
	{
		protected override int Icon => BuffID.Gravitation;
	}

	// Light: marked by radiance, taking more damage from everything.
	public class RadiantMark : ElementDebuff
	{
		protected override int Icon => BuffID.Shine;
	}

	// Darkness: terrified, fleeing and hitting weakly.
	public class Terrified : ElementDebuff
	{
		protected override int Icon => BuffID.Horrified;
	}

	// Blood: bleeding out.
	public class Hemorrhage : ElementDebuff
	{
		public const int LifeLossPerSecond = 24;

		protected override int Icon => BuffID.Bleeding;
	}

	// Ice: frozen solid. Ordinary enemies stop acting entirely; bosses only slow down.
	public class DeepFreeze : ElementDebuff
	{
		public const float BossSlow = 0.9f;

		protected override int Icon => BuffID.Frozen;
	}

	// Solar: a sun waking inside it, which bursts when this runs out.
	public class SolarDetonation : ElementDebuff
	{
		protected override int Icon => BuffID.Daybreak;
	}

	// Nebula: its mind is not its own; it turns on its allies.
	public class Mindbroken : ElementDebuff
	{
		protected override int Icon => BuffID.Confused;
	}

	// Stardust: one star of a constellation; what hurts one hurts all.
	public class Constellation : ElementDebuff
	{
		protected override int Icon => BuffID.StardustMinionBleed;
	}

	// Darkness: the black flames of Amaterasu, which burn until they have consumed it.
	public class Amaterasu : ElementDebuff
	{
		public const int LifeLossPerSecond = 45;

		protected override int Icon => BuffID.ShadowFlame;
	}

	// Vortex: its armour shredded further with every vortex hit.
	public class VortexShred : ElementDebuff
	{
		public const int MaxStacks = 8;
		public const int DefensePerStack = 6;

		protected override int Icon => BuffID.VortexDebuff;
	}

	public class ElementDebuffNPC : GlobalNPC
	{
		private const int ParalyzeCycle = 50;
		private const int ParalyzeStun = 15;
		private const float ConstellationShare = 0.3f;
		private const float ConstellationRange = 800f;
		private const int CharmStrikeInterval = 20;

		private static readonly Color FrozenTint = new Color(150, 210, 255);

		// Guards the constellation's shared damage from echoing back and forth.
		private static bool sharing;

		private int paralyzeTimer;
		private int charmTimer;
		private bool hadDetonation;

		public int ShredStacks;

		public override bool InstancePerEntity => true;

		private static bool Movable(NPC npc) => !npc.boss && npc.knockBackResist > 0f;

		private static bool Authority => Main.netMode != NetmodeID.MultiplayerClient;

		public override void UpdateLifeRegen(NPC npc, ref int damage)
		{
			int loss = 0;

			if (npc.HasBuff<Hemorrhage>())
			{
				loss += Hemorrhage.LifeLossPerSecond;
			}

			if (npc.HasBuff<Scorched>())
			{
				loss += 20;
			}

			if (npc.HasBuff<Mindbroken>())
			{
				loss += 8;
			}

			if (npc.HasBuff<Amaterasu>())
			{
				loss += Amaterasu.LifeLossPerSecond;
			}

			if (loss <= 0)
			{
				return;
			}

			if (npc.lifeRegen > 0)
			{
				npc.lifeRegen = 0;
			}

			// lifeRegen is in half points per second.
			npc.lifeRegen -= loss * 2;
			damage = Math.Max(damage, loss / 4);
		}

		public override bool PreAI(NPC npc)
		{
			if (npc.HasBuff<DeepFreeze>())
			{
				if (npc.boss)
				{
					npc.velocity *= DeepFreeze.BossSlow;
					return true;
				}

				npc.velocity = Vector2.Zero;
				return false;
			}

			if (npc.HasBuff<Paralyzed>() && paralyzeTimer++ % ParalyzeCycle < ParalyzeStun)
			{
				if (npc.boss)
				{
					npc.velocity *= 0.9f;
					return true;
				}

				npc.velocity *= 0.5f;
				return false;
			}

			if (npc.HasBuff<Mindbroken>() && Movable(npc))
			{
				Charmed(npc);
				return false;
			}

			return true;
		}

		// A charmed enemy seeks out its nearest ally and hurts it on contact.
		private void Charmed(NPC npc)
		{
			NPC victim = null;
			float best = 900f;

			foreach (NPC other in Main.ActiveNPCs)
			{
				if (other.whoAmI == npc.whoAmI || other.friendly || other.lifeMax <= 5 || other.dontTakeDamage)
				{
					continue;
				}

				float distance = Vector2.Distance(other.Center, npc.Center);

				if (distance < best)
				{
					best = distance;
					victim = other;
				}
			}

			if (victim == null)
			{
				npc.velocity *= 0.95f;
				return;
			}

			Vector2 wanted = (victim.Center - npc.Center).SafeNormalize(Vector2.Zero) * 7f;
			npc.velocity = Vector2.Lerp(npc.velocity, wanted, 0.1f);
			npc.direction = npc.spriteDirection = wanted.X >= 0f ? 1 : -1;

			if (Authority && ++charmTimer % CharmStrikeInterval == 0 && npc.Hitbox.Intersects(victim.Hitbox))
			{
				int damage = Math.Max(20, npc.damage * 2);
				victim.SimpleStrikeNPC(damage, npc.direction);
			}
		}

		public override void PostAI(NPC npc)
		{
			bool movable = Movable(npc);

			if (movable && npc.HasBuff<Soaked>())
			{
				npc.velocity *= 0.97f;
			}

			if (movable && npc.HasBuff<Petrified>())
			{
				npc.velocity.X *= 0.88f;
			}

			if (movable && npc.HasBuff<Windswept>())
			{
				npc.velocity.Y = MathHelper.Lerp(npc.velocity.Y, -2.5f, 0.15f);
				npc.velocity.X *= 0.97f;
			}

			if (movable && npc.HasBuff<Crushed>())
			{
				npc.velocity.Y = Math.Min(npc.velocity.Y + 0.9f, 16f);
				npc.velocity.X *= 0.92f;
			}

			if (movable && npc.HasBuff<Terrified>() && npc.target >= 0 && npc.target < Main.maxPlayers)
			{
				Player player = Main.player[npc.target];
				float away = npc.Center.X >= player.Center.X ? 1f : -1f;
				npc.velocity.X = MathHelper.Lerp(npc.velocity.X, away * 4f, 0.1f);
				npc.direction = npc.spriteDirection = (int)away;
			}

			if (!npc.HasBuff<VortexShred>())
			{
				ShredStacks = 0;
			}

			// The solar mark bursts the moment it runs out.
			bool detonation = npc.HasBuff<SolarDetonation>();

			if (hadDetonation && !detonation && npc.life > 0)
			{
				Burst(npc, Element.Solar, 130f);
			}

			hadDetonation = detonation;
		}

		public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
		{
			int armour = 0;

			if (npc.HasBuff<Soaked>())
			{
				armour += 8;
			}

			if (npc.HasBuff<Petrified>())
			{
				armour += 15;
			}

			if (npc.HasBuff<Crushed>())
			{
				armour += 5;
			}

			armour += ShredStacks * VortexShred.DefensePerStack;

			if (armour > 0)
			{
				modifiers.Defense.Flat -= armour;
			}

			if (npc.HasBuff<RadiantMark>())
			{
				modifiers.FinalDamage *= 1.2f;
			}
		}

		public override void ModifyHitPlayer(NPC npc, Player target, ref Player.HurtModifiers modifiers)
		{
			if (npc.HasBuff<Terrified>())
			{
				modifiers.FinalDamage *= 0.7f;
			}

			if (npc.HasBuff<Mindbroken>())
			{
				modifiers.FinalDamage *= 0.2f;
			}
		}

		public override void OnHitByProjectile(NPC npc, Projectile projectile, NPC.HitInfo hit, int damageDone)
		{
			if (projectile.ModProjectile is ElementProjectile element && element.SpellElement == Element.Vortex && npc.HasBuff<VortexShred>())
			{
				ShredStacks = Math.Min(VortexShred.MaxStacks, ShredStacks + 1);
			}

			if (sharing || !npc.HasBuff<Constellation>() || !projectile.friendly || projectile.owner < 0 || projectile.owner >= Main.maxPlayers)
			{
				return;
			}

			// The constellation carries part of the blow to every other marked star.
			int share = (int)(damageDone * ConstellationShare);

			if (share <= 0)
			{
				return;
			}

			sharing = true;

			foreach (NPC other in Main.ActiveNPCs)
			{
				if (other.whoAmI != npc.whoAmI && other.HasBuff<Constellation>() && Vector2.Distance(other.Center, npc.Center) < ConstellationRange)
				{
					other.SimpleStrikeNPC(share, 0);
					Chain.Arc(Main.player[projectile.owner], npc.Center, other.Center, 0, Element.Stardust);
				}
			}

			sharing = false;
		}

		public override void OnKill(NPC npc)
		{
			LeaveShadow(npc);

			if (npc.HasBuff<Scorched>())
			{
				Burst(npc, Element.Fire, 110f);
			}

			if (npc.HasBuff<SolarDetonation>())
			{
				hadDetonation = false;
				Burst(npc, Element.Solar, 130f);
			}
		}

		// An enemy killed by the umbramancer leaves its shadow behind, for ARISE to raise.
		private static void LeaveShadow(NPC npc)
		{
			if (!Authority || npc.boss || npc.townNPC || npc.friendly || npc.lifeMax <= 5 || npc.SpawnedFromStatue || NPCID.Sets.CountsAsCritter[npc.type])
			{
				return;
			}

			int owner = npc.lastInteraction;

			if (owner < 0 || owner >= Main.maxPlayers || !Main.player[owner].active)
			{
				return;
			}

			ElementalFormPlayer form = Main.player[owner].GetModPlayer<ElementalFormPlayer>();

			if (form.Active && form.Form == Element.Dark)
			{
				Projectile.NewProjectile(npc.GetSource_Death(), npc.Center, Vector2.Zero, ModContent.ProjectileType<ShadowRemnant>(), 0, 0f, owner, npc.type);
			}
		}

		// A burst of an element where the enemy is, credited to whoever last hurt it.
		private static void Burst(NPC npc, Element element, float radius)
		{
			if (!Authority)
			{
				return;
			}

			int owner = npc.lastInteraction >= 0 && npc.lastInteraction < Main.maxPlayers && Main.player[npc.lastInteraction].active ? npc.lastInteraction : Main.myPlayer;
			int damage = Math.Min(400, 30 + npc.lifeMax / 10);
			Projectile.NewProjectile(npc.GetSource_Death(), npc.Center, Vector2.Zero, ModContent.ProjectileType<ElementBlast>(), damage, 6f, owner, (float)element, radius, ElementBlast.NoDebuff);
		}

		public override void DrawEffects(NPC npc, ref Color drawColor)
		{
			if (npc.HasBuff<DeepFreeze>())
			{
				drawColor = drawColor.MultiplyRGB(FrozenTint);
				Sprinkle(npc, DustID.IceTorch, 6);
			}

			if (npc.HasBuff<Petrified>())
			{
				drawColor = drawColor.MultiplyRGB(new Color(160, 150, 140));
				Sprinkle(npc, DustID.Stone, 8, gravity: true);
			}

			if (npc.HasBuff<RadiantMark>())
			{
				drawColor = Color.Lerp(drawColor, new Color(255, 240, 180), 0.35f);
				Lighting.AddLight(npc.Center, 0.8f, 0.7f, 0.4f);
			}

			if (npc.HasBuff<Paralyzed>() && paralyzeTimer % ParalyzeCycle < ParalyzeStun)
			{
				drawColor = Color.Lerp(drawColor, new Color(255, 255, 140), 0.5f);
				Sprinkle(npc, DustID.Electric, 2);
			}

			if (npc.HasBuff<Mindbroken>())
			{
				drawColor = Color.Lerp(drawColor, new Color(255, 120, 230), 0.35f);
				Sprinkle(npc, DustID.PinkTorch, 5);
			}

			if (npc.HasBuff<Hemorrhage>())
			{
				Sprinkle(npc, DustID.Blood, 4, gravity: true);
			}

			if (npc.HasBuff<Soaked>())
			{
				Sprinkle(npc, DustID.Water, 4, gravity: true);
			}

			if (npc.HasBuff<Scorched>())
			{
				Sprinkle(npc, DustID.Torch, 3);
			}

			if (npc.HasBuff<Windswept>())
			{
				Sprinkle(npc, DustID.Cloud, 5);
			}

			if (npc.HasBuff<Crushed>())
			{
				Sprinkle(npc, DustID.Shadowflame, 5);
			}

			if (npc.HasBuff<Terrified>())
			{
				Sprinkle(npc, DustID.Wraith, 6);
			}

			if (npc.HasBuff<Amaterasu>())
			{
				drawColor = Color.Lerp(drawColor, Color.Black, 0.4f);

				if (Main.rand.NextBool(2))
				{
					Dust flame = Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.Smoke, 0f, -2f, 0, Color.Black, 1.8f);
					flame.noGravity = true;
				}
			}

			if (npc.HasBuff<SolarDetonation>())
			{
				drawColor = Color.Lerp(drawColor, new Color(255, 170, 60), 0.25f + 0.2f * (float)Math.Sin(Main.GlobalTimeWrappedHourly * 12f));
				Sprinkle(npc, DustID.SolarFlare, 4);
			}

			if (npc.HasBuff<Constellation>())
			{
				Sprinkle(npc, DustID.BlueTorch, 4);
			}

			if (npc.HasBuff<VortexShred>())
			{
				Sprinkle(npc, DustID.Vortex, 7 - Math.Min(5, ShredStacks / 2));
			}
		}

		private static void Sprinkle(NPC npc, int type, int chance, bool gravity = false)
		{
			if (!Main.rand.NextBool(Math.Max(1, chance)))
			{
				return;
			}

			Dust dust = Dust.NewDustDirect(npc.position, npc.width, npc.height, type, 0f, 0f, 100, default, 1.1f);
			dust.noGravity = !gravity;
			dust.velocity *= 0.3f;
		}
	}
}
