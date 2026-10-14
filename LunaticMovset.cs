using System.IO;
using LunaticMovset.Common;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset
{
	public class LunaticMovset : Mod
	{
		public override void HandlePacket(BinaryReader reader, int whoAmI)
		{
			LunaticPacket type = (LunaticPacket)reader.ReadByte();

			switch (type)
			{
				case LunaticPacket.TimeAction:
					TimeAction action = (TimeAction)reader.ReadByte();

					// Only the server may change the world; it then syncs everyone.
					if (Main.netMode == NetmodeID.Server)
					{
						TimeControlSystem.Apply(action);
					}

					break;

				case LunaticPacket.SummonBoss:
					int boss = reader.ReadByte();

					// whoAmI is the sender, so the boss appears on whoever asked for it.
					if (Main.netMode == NetmodeID.Server)
					{
						BossSummoner.Summon(boss, whoAmI);
					}

					break;
			}
		}
	}
}
