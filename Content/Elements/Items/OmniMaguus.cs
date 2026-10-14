using System.Collections.Generic;
using LunaticMovset.Content.Players;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements.Items
{
	// An item holding a whole cycle of forms (see FormCycles). F takes the form selected
	// on it and Q turns to the next one (Shift + Q to the previous), even mid-form. See
	// ElementalFormPlayer.UpdateCycleKey.
	public abstract class FormCycleItem : ModItem
	{
		public abstract int Cycle { get; }

		public override void SetDefaults()
		{
			Item.width = 32;
			Item.height = 32;
			Item.accessory = true;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useTime = 30;
			Item.useAnimation = 30;
			Item.UseSound = SoundID.Item29;
			Item.value = Item.sellPrice(gold: 10);
			Item.rare = ItemRarityID.Purple;
			Item.maxStack = 1;
		}

		public override void UpdateInventory(Player player)
		{
			player.GetModPlayer<ElementalFormPlayer>().CarriesCycle[Cycle] = true;
		}

		public override void UpdateAccessory(Player player, bool hideVisual)
		{
			player.GetModPlayer<ElementalFormPlayer>().CarriesCycle[Cycle] = true;
		}

		// Below the item's own description: the spell power, the selected form and its
		// full spell list, taken from its mask.
		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			Player player = Main.LocalPlayer;
			ElementalFormPlayer form = player.GetModPlayer<ElementalFormPlayer>();
			bool inThisCycle = form.Active && FormCycles.CycleOf(form.Form) == Cycle;
			Element selected = inThisCycle ? form.Form : form.CycleSelection[Cycle];
			ElementKit kit = ElementKits.Get(selected);
			float power = player.GetModPlayer<LunaticFormPlayer>().SpellPower;

			tooltips.Add(new TooltipLine(Mod, "CyclePower", Language.GetTextValue("Mods.LunaticMovset.Mages.PowerLine", (power * 100f).ToString("0"))));
			tooltips.Add(new TooltipLine(Mod, "CycleSelected", Language.GetTextValue("Mods.LunaticMovset.Mages.OmniSelected", kit.Name)) { OverrideColor = kit.Palette.Hot });

			string[] lines = Language.GetTextValue($"Mods.LunaticMovset.Items.{selected}Mask.Tooltip").Split('\n');

			for (int i = 0; i < lines.Length; i++)
			{
				// The mask's line about F is covered by this item's own description.
				if (i == 1 || string.IsNullOrWhiteSpace(lines[i]))
				{
					continue;
				}

				tooltips.Add(new TooltipLine(Mod, $"CycleSpell{i}", lines[i]));
			}
		}

		public override bool? UseItem(Player player)
		{
			if (player.whoAmI == Main.myPlayer)
			{
				FormMasks.Toggle(player, Item);
			}

			return true;
		}
	}

	// Every mage in one mask.
	public class OmniMaguus : FormCycleItem
	{
		public override int Cycle => FormCycles.MageCycle;

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient<WaterMask>()
				.AddIngredient<FireMask>()
				.AddIngredient<EarthMask>()
				.AddIngredient<AirMask>()
				.AddIngredient<LightningMask>()
				.AddIngredient<VoidMask>()
				.AddIngredient<LightMask>()
				.AddIngredient<DarkMask>()
				.AddIngredient<BloodMask>()
				.AddIngredient<IceMask>()
				.AddTile(TileID.TinkerersWorkbench)
				.Register();
		}
	}

	// Every planetary cultist in one tablet: the cultists' own relic, carved with the four
	// pillars.
	public class CelestialTablet : FormCycleItem
	{
		public override int Cycle => FormCycles.CultistCycle;

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient<SolarMask>()
				.AddIngredient<NebulaMask>()
				.AddIngredient<StardustMask>()
				.AddIngredient<VortexMask>()
				.AddTile(TileID.TinkerersWorkbench)
				.Register();
		}
	}
}
