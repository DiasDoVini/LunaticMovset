using LunaticMovset.Content.Players;
using Terraria;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Buffs
{
	public class LunaticForm : ModBuff
	{
		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = false;
			Main.buffNoTimeDisplay[Type] = true;
			Main.buffNoSave[Type] = true;
		}

		public override void Update(Player player, ref int buffIndex)
		{
			LunaticFormPlayer modPlayer = player.GetModPlayer<LunaticFormPlayer>();

			if (!modPlayer.Transformed)
			{
				player.DelBuff(buffIndex);
				buffIndex--;
				return;
			}

			player.buffTime[buffIndex] = 18000;
		}
	}
}
