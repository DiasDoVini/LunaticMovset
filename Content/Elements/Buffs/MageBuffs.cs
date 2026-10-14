using LunaticMovset.Content.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements.Buffs
{
	// The mages' self buffs. Each borrows a vanilla icon and grows with the character's
	// life and mana like the rest of their spells; the bonuses that only the mages' own
	// spells use are written to ElementalFormPlayer, which resets them every tick.
	public abstract class MageBuff : ModBuff
	{
		protected abstract int Icon { get; }

		protected abstract Element Element { get; }

		public override string Texture => $"Terraria/Images/Buff_{Icon}";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = false;
			Main.buffNoSave[Type] = true;
		}

		public override void Update(Player player, ref int buffIndex)
		{
			float progress = player.GetModPlayer<LunaticFormPlayer>().PoolProgress;
			Apply(player, player.GetModPlayer<ElementalFormPlayer>(), progress);

			if (Main.rand.NextBool(8))
			{
				Dust dust = Dust.NewDustDirect(player.position, player.width, player.height, Projectiles.ElementProjectile.DustFor(Element), 0f, -1.5f, 0, default, 1.1f);
				dust.noGravity = true;
			}
		}

		protected abstract void Apply(Player player, ElementalFormPlayer form, float progress);
	}

	public class TidalFlow : MageBuff
	{
		protected override int Icon => BuffID.ManaRegeneration;

		protected override Element Element => Element.Water;

		protected override void Apply(Player player, ElementalFormPlayer form, float progress)
		{
			form.DamageBonus += MathHelper.Lerp(0.1f, 0.25f, progress);
			form.FlightBonus += 0.2f;
			player.manaRegenBonus += 60;
			player.lifeRegen += (int)MathHelper.Lerp(4f, 12f, progress);
		}
	}

	public class KindledFury : MageBuff
	{
		protected override int Icon => BuffID.Inferno;

		protected override Element Element => Element.Fire;

		protected override void Apply(Player player, ElementalFormPlayer form, float progress)
		{
			form.DamageBonus += MathHelper.Lerp(0.15f, 0.35f, progress);
			form.CritBonus += MathHelper.Lerp(5f, 15f, progress);
			form.HitDebuff = BuffID.Daybreak;
			form.HitDebuffTime = 180;
			Lighting.AddLight(player.Center, 0.8f, 0.4f, 0.1f);
		}
	}

	// Brings the mage back from death once (see ElementalFormPlayer.PreKill).
	public class PhoenixBlessing : MageBuff
	{
		protected override int Icon => BuffID.Warmth;

		protected override Element Element => Element.Fire;

		protected override void Apply(Player player, ElementalFormPlayer form, float progress)
		{
			player.lifeRegen += 4;
		}
	}

	public class Stoneskin : MageBuff
	{
		protected override int Icon => BuffID.Ironskin;

		protected override Element Element => Element.Earth;

		protected override void Apply(Player player, ElementalFormPlayer form, float progress)
		{
			player.statDefense += (int)MathHelper.Lerp(20f, 60f, progress);
			player.endurance += MathHelper.Lerp(0.08f, 0.2f, progress);
			player.thorns = MathHelper.Max(player.thorns, 1f);
			player.noKnockback = true;
		}
	}

	public class GaiaVigor : MageBuff
	{
		protected override int Icon => BuffID.Regeneration;

		protected override Element Element => Element.Earth;

		protected override void Apply(Player player, ElementalFormPlayer form, float progress)
		{
			player.lifeRegen += (int)MathHelper.Lerp(16f, 50f, progress);
			player.statLifeMax2 += (int)MathHelper.Lerp(40f, 120f, progress);
		}
	}

	public class Tailwind : MageBuff
	{
		protected override int Icon => BuffID.Swiftness;

		protected override Element Element => Element.Air;

		protected override void Apply(Player player, ElementalFormPlayer form, float progress)
		{
			form.FlightBonus += MathHelper.Lerp(0.3f, 0.6f, progress);
			form.DodgeChance += MathHelper.Lerp(0.08f, 0.2f, progress);
			form.CooldownScale *= 0.9f;
			player.moveSpeed += 0.3f;
		}
	}

	public class SecondWind : MageBuff
	{
		protected override int Icon => BuffID.Lifeforce;

		protected override Element Element => Element.Air;

		protected override void Apply(Player player, ElementalFormPlayer form, float progress)
		{
			player.lifeRegen += (int)MathHelper.Lerp(10f, 30f, progress);
			player.buffImmune[BuffID.Slow] = true;
			player.buffImmune[BuffID.Chilled] = true;
			player.buffImmune[BuffID.Webbed] = true;
		}
	}

	public class Overcharge : MageBuff
	{
		protected override int Icon => BuffID.Rage;

		protected override Element Element => Element.Lightning;

		protected override void Apply(Player player, ElementalFormPlayer form, float progress)
		{
			form.CooldownScale *= MathHelper.Lerp(0.75f, 0.55f, progress);
			form.CritBonus += MathHelper.Lerp(10f, 25f, progress);
			form.HitDebuff = BuffID.Electrified;
			form.HitDebuffTime = 180;
		}
	}

	public class Galvanize : MageBuff
	{
		protected override int Icon => BuffID.Electrified;

		protected override Element Element => Element.Lightning;

		protected override void Apply(Player player, ElementalFormPlayer form, float progress)
		{
			player.lifeRegen += (int)MathHelper.Lerp(8f, 24f, progress);
			player.manaRegenBonus += 80;
			form.FlightBonus += 0.15f;
			player.buffImmune[BuffID.Electrified] = true;
		}
	}

	public class Entropy : MageBuff
	{
		protected override int Icon => BuffID.Titan;

		protected override Element Element => Element.Void;

		protected override void Apply(Player player, ElementalFormPlayer form, float progress)
		{
			form.ArmorPenetration += (int)MathHelper.Lerp(15f, 50f, progress);
			form.DamageBonus += MathHelper.Lerp(0.05f, 0.15f, progress);
			form.WeakenOnHit = true;
		}
	}

	public class Radiance : MageBuff
	{
		protected override int Icon => BuffID.Shine;

		protected override Element Element => Element.Light;

		protected override void Apply(Player player, ElementalFormPlayer form, float progress)
		{
			form.DamageBonus += MathHelper.Lerp(0.12f, 0.3f, progress);
			form.CritBonus += MathHelper.Lerp(5f, 15f, progress);
			player.lifeRegen += 4;
			Lighting.AddLight(player.Center, 1.2f, 1.1f, 0.8f);
		}
	}

	public class Blessing : MageBuff
	{
		private static readonly int[] Cleansed =
		{
			BuffID.Poisoned, BuffID.Venom, BuffID.OnFire, BuffID.OnFire3, BuffID.CursedInferno,
			BuffID.Ichor, BuffID.Bleeding, BuffID.Confused, BuffID.Darkness, BuffID.Blackout,
			BuffID.Weak, BuffID.BrokenArmor, BuffID.Silenced, BuffID.Cursed, BuffID.Slow,
			BuffID.Frostburn, BuffID.Frostburn2, BuffID.Chilled, BuffID.Electrified, BuffID.ShadowFlame,
		};

		protected override int Icon => BuffID.Heartreach;

		protected override Element Element => Element.Light;

		protected override void Apply(Player player, ElementalFormPlayer form, float progress)
		{
			player.lifeRegen += (int)MathHelper.Lerp(10f, 30f, progress);

			foreach (int debuff in Cleansed)
			{
				player.buffImmune[debuff] = true;
			}
		}
	}

	public class Bloodlust : MageBuff
	{
		protected override int Icon => BuffID.Wrath;

		protected override Element Element => Element.Dark;

		protected override void Apply(Player player, ElementalFormPlayer form, float progress)
		{
			form.LifeSteal += MathHelper.Lerp(0.04f, 0.1f, progress);
			form.DamageBonus += MathHelper.Lerp(0.1f, 0.2f, progress);
		}
	}

	public class Shroud : MageBuff
	{
		protected override int Icon => BuffID.Invisibility;

		protected override Element Element => Element.Dark;

		protected override void Apply(Player player, ElementalFormPlayer form, float progress)
		{
			player.aggro -= 1000;
			player.invis = true;
			form.CritBonus += MathHelper.Lerp(15f, 30f, progress);
			form.DodgeChance += 0.1f;
		}
	}

	public class BloodFrenzy : MageBuff
	{
		protected override int Icon => BuffID.Rage;

		protected override Element Element => Element.Blood;

		// Great power at the price of the body's own mending.
		protected override void Apply(Player player, ElementalFormPlayer form, float progress)
		{
			form.DamageBonus += MathHelper.Lerp(0.2f, 0.45f, progress);
			form.LifeSteal += MathHelper.Lerp(0.03f, 0.06f, progress);
			form.CooldownScale *= 0.85f;
			player.lifeRegen = System.Math.Min(player.lifeRegen, 0);
		}
	}

	public class Frostbite : MageBuff
	{
		protected override int Icon => BuffID.Frostburn;

		protected override Element Element => Element.Ice;

		protected override void Apply(Player player, ElementalFormPlayer form, float progress)
		{
			form.CritBonus += MathHelper.Lerp(10f, 25f, progress);
			form.ChillBonus += MathHelper.Lerp(0.1f, 0.2f, progress);
			form.HitDebuff = BuffID.Frostburn2;
			form.HitDebuffTime = 240;
		}
	}

	public class GlacialArmor : MageBuff
	{
		protected override int Icon => BuffID.IceBarrier;

		protected override Element Element => Element.Ice;

		protected override void Apply(Player player, ElementalFormPlayer form, float progress)
		{
			player.statDefense += (int)MathHelper.Lerp(15f, 45f, progress);
			player.endurance += MathHelper.Lerp(0.1f, 0.25f, progress);
			player.lifeRegen += (int)MathHelper.Lerp(6f, 18f, progress);
			player.buffImmune[BuffID.Chilled] = true;
			player.buffImmune[BuffID.Frozen] = true;
		}
	}

	// ---------------------------------------------------------------- planetary cultists

	public class SolarBlaze : MageBuff
	{
		protected override int Icon => BuffID.Inferno;

		protected override Element Element => Element.Solar;

		protected override void Apply(Player player, ElementalFormPlayer form, float progress)
		{
			form.DamageBonus += MathHelper.Lerp(0.15f, 0.35f, progress);
			form.HitDebuff = BuffID.Daybreak;
			form.HitDebuffTime = 240;
			Lighting.AddLight(player.Center, 1f, 0.6f, 0.2f);
		}
	}

	// The solar armour's shields: much less damage taken, and attackers are burned.
	public class SolarShield : MageBuff
	{
		protected override int Icon => BuffID.SolarShield3;

		protected override Element Element => Element.Solar;

		protected override void Apply(Player player, ElementalFormPlayer form, float progress)
		{
			player.endurance += MathHelper.Lerp(0.2f, 0.35f, progress);
			player.thorns = MathHelper.Max(player.thorns, 1.5f);
			player.noKnockback = true;
		}
	}

	public class NebulaDamage : MageBuff
	{
		protected override int Icon => BuffID.NebulaUpDmg3;

		protected override Element Element => Element.Nebula;

		protected override void Apply(Player player, ElementalFormPlayer form, float progress)
		{
			form.DamageBonus += MathHelper.Lerp(0.2f, 0.45f, progress);
			form.CritBonus += MathHelper.Lerp(5f, 15f, progress);
		}
	}

	public class NebulaLife : MageBuff
	{
		protected override int Icon => BuffID.NebulaUpLife3;

		protected override Element Element => Element.Nebula;

		protected override void Apply(Player player, ElementalFormPlayer form, float progress)
		{
			player.lifeRegen += (int)MathHelper.Lerp(20f, 60f, progress);
			player.manaRegenBonus += 100;
		}
	}

	public class StellarGuardian : MageBuff
	{
		protected override int Icon => BuffID.StardustGuardianMinion;

		protected override Element Element => Element.Stardust;

		protected override void Apply(Player player, ElementalFormPlayer form, float progress)
		{
			player.statDefense += (int)MathHelper.Lerp(15f, 40f, progress);
			player.endurance += MathHelper.Lerp(0.08f, 0.15f, progress);
			form.DamageBonus += MathHelper.Lerp(0.1f, 0.2f, progress);
		}
	}

	public class StardustRenewal : MageBuff
	{
		protected override int Icon => BuffID.StardustMinion;

		protected override Element Element => Element.Stardust;

		protected override void Apply(Player player, ElementalFormPlayer form, float progress)
		{
			player.lifeRegen += (int)MathHelper.Lerp(14f, 40f, progress);
			form.FlightBonus += 0.15f;
		}
	}

	// The vortex armour's stealth: hard to see, hard to track, and deadly.
	public class VortexStealth : MageBuff
	{
		protected override int Icon => BuffID.ShadowDodge;

		protected override Element Element => Element.Vortex;

		protected override void Apply(Player player, ElementalFormPlayer form, float progress)
		{
			player.aggro -= 800;
			form.CritBonus += MathHelper.Lerp(15f, 35f, progress);
			form.DamageBonus += MathHelper.Lerp(0.1f, 0.2f, progress);
			form.BodyAlpha = 0.45f;
		}
	}

	public class VortexOverdrive : MageBuff
	{
		protected override int Icon => BuffID.VortexDebuff;

		protected override Element Element => Element.Vortex;

		protected override void Apply(Player player, ElementalFormPlayer form, float progress)
		{
			form.CooldownScale *= MathHelper.Lerp(0.8f, 0.6f, progress);
			form.FlightBonus += MathHelper.Lerp(0.2f, 0.4f, progress);
			form.ArmorPenetration += 20;
		}
	}
}
