using System.Collections.Generic;
using LunaticMovset.Content.Elements.Items;
using LunaticMovset.Content.Players;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Items
{
	public class CultistMask : ModItem
	{
		public override void SetDefaults()
		{
			Item.width = 32;
			Item.height = 32;
			Item.accessory = true;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useTime = 30;
			Item.useAnimation = 30;
			Item.UseSound = SoundID.Item29;
			Item.value = 0;
			Item.rare = ItemRarityID.LightRed;
			Item.maxStack = 1;
			Item.consumable = false;
		}

		public override void UpdateAccessory(Player player, bool hideVisual)
		{
			player.GetModPlayer<LunaticFormPlayer>().MaskEquipped = true;
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			float power = Main.LocalPlayer.GetModPlayer<LunaticFormPlayer>().SpellPower;

			string[] lines =
			{
				$"Poder das magias: {power * 100f:0}% (cresce com vida e mana maximas, assim como recargas, cargas e duracoes)",
				"F assume ou deixa a forma, com a mascara equipada ou no inventario",
				"Voo: direcionais movem, dois toques para cima travam o voo",
				"Dois toques em esquerda/direita: teleporte para o cursor",
				"Shift acelera; Shift + dois toques numa direcao: corrida em alta velocidade (solte as direcoes para parar)",
				"Esquerdo: esfera de energia (segure para carregar)",
				"Meio: raio fantasmal",
				"Direito: orbe verde (segure para carregar) que ergue um pilar de luz",
				"Ctrl + esquerdo / meio / direito: esfera corrompida / clones / dragao",
				"Os clones ficam ate voce repetir Ctrl + meio para desfaze-los",
				"Shift + esquerdo: chuva de energia enquanto segurar",
				"Shift + meio: planeta selecionado (Q troca)",
				"Shift + direito: selo estelar (estrelas teleguiadas que confundem e enfraquecem)",
				"Alt + esquerdo / meio / direito: barreira / renovacao / furia",
				"A barreira absorve dano e dura ate ser quebrada",
				"G: roda do Controle do Tempo (hora, clima, eventos e chefes)",
				"R: SUPERNOVA (ultimate, recarga de 60s apos a explosao)",
				"Como estrela - esquerdo / meio / direito: explosao / genesis / raio da morte",
				"Como estrela + Ctrl: versoes corrompidas (destroem o terreno)",
				"Como estrela + Shift + qualquer clique: Stars Volley",
			};

			for (int i = 0; i < lines.Length; i++)
			{
				tooltips.Add(new TooltipLine(Mod, $"Lunatic{i}", lines[i]));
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

		public override void AddRecipes()
		{
			// Placeholder recipe so the item is obtainable in a normal playthrough for testing.
			CreateRecipe()
				.AddIngredient(ItemID.WoodenSword)
				.AddTile(TileID.WorkBenches)
				.Register();
		}
	}
}
