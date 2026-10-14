using LunaticMovset.Content.Elements.Items;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Items
{
	// A crate of every spell tome in the mod, made from a single dirt block so a null
	// cultist can be tried out without writing two hundred books first. What does not fit
	// in the inventory falls at your feet.
	public class TomeCrate : ModItem
	{
		public override string Texture => $"Terraria/Images/Item_{ItemID.DungeonFishingCrate}";

		public override void SetStaticDefaults()
		{
			ItemID.Sets.OpenableBag[Type] = true;
		}

		public override void SetDefaults()
		{
			Item.width = 32;
			Item.height = 32;
			Item.maxStack = Item.CommonMaxStack;
			Item.consumable = true;
			Item.rare = ItemRarityID.Purple;
			Item.value = 0;
		}

		public override bool CanRightClick() => true;

		public override void ModifyItemLoot(ItemLoot itemLoot)
		{
			foreach (ModItem item in Mod.GetContent<ModItem>())
			{
				if (item is SpellTome)
				{
					itemLoot.Add(ItemDropRule.Common(item.Type));
				}
			}
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.DirtBlock)
				.Register();
		}
	}
}
