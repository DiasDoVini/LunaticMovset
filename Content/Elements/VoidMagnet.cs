using Terraria;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements
{
	// The voidmancer's gravity reaches for loose items from far away.
	public class VoidMagnet : GlobalItem
	{
		private const int ExtraReach = 480;

		public override void GrabRange(Item item, Player player, ref int grabRange)
		{
			ElementalFormPlayer form = player.GetModPlayer<ElementalFormPlayer>();

			if (form.Active && form.Form == Element.Void)
			{
				grabRange += ExtraReach;
			}
		}
	}
}
