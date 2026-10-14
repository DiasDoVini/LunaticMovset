using LunaticMovset.Content.Players;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Items
{
	// Testing aid: worn in an accessory slot or just carried, it keeps every form's
	// ultimate off cooldown: the cultist's supernova and all eight mages' ultimates.
	public class StarlitHourglass : ModItem
	{
		public override string Texture => $"Terraria/Images/Item_{ItemID.FallenStar}";

		public override void SetDefaults()
		{
			Item.width = 22;
			Item.height = 24;
			Item.maxStack = 1;
			Item.value = 0;
			Item.rare = ItemRarityID.Red;
			Item.accessory = true;
		}

		public override void UpdateAccessory(Player player, bool hideVisual)
		{
			ResetUltimates(player);
		}

		public override void UpdateInventory(Player player)
		{
			ResetUltimates(player);
		}

		private static void ResetUltimates(Player player)
		{
			player.GetModPlayer<LunaticFormPlayer>().ResetSupernovaCooldown();
			player.GetModPlayer<Elements.ElementalFormPlayer>().ResetUltimate();
		}

		public override void AddRecipes()
		{
			// Free to craft anywhere, since it only exists for testing.
			CreateRecipe()
				.AddIngredient(ItemID.DirtBlock)
				.Register();
		}
	}
}
