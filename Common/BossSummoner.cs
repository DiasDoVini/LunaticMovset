using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.Chat;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace LunaticMovset.Common
{
	// Summons vanilla bosses on a player, the way their summoning items do. Like the time
	// control, a client only asks and the server does the spawning.
	public static class BossSummoner
	{
		public sealed class Boss
		{
			public string Name;
			public int Icon;
			public int[] Types;
		}

		// Sent over the network by index, so keep the order stable.
		public static readonly Boss[] Bosses =
		{
			Entry("Rei Slime", ItemID.SlimeCrown, NPCID.KingSlime),
			Entry("Olho de Cthulhu", ItemID.SuspiciousLookingEye, NPCID.EyeofCthulhu),
			Entry("Devorador de Mundos", ItemID.WormFood, NPCID.EaterofWorldsHead),
			Entry("Cerebro de Cthulhu", ItemID.BloodySpine, NPCID.BrainofCthulhu),
			Entry("Abelha Rainha", ItemID.Abeemination, NPCID.QueenBee),
			Entry("Deerclops", ItemID.DeerThing, NPCID.Deerclops),
			Entry("Esqueletron", ItemID.ClothierVoodooDoll, NPCID.SkeletronHead),
			Entry("Parede de Carne", ItemID.GuideVoodooDoll, NPCID.WallofFlesh),
			Entry("Rainha Slime", ItemID.QueenSlimeCrystal, NPCID.QueenSlimeBoss),
			Entry("O Destruidor", ItemID.MechanicalWorm, NPCID.TheDestroyer),
			Entry("Os Gemeos", ItemID.MechanicalEye, NPCID.Retinazer, NPCID.Spazmatism),
			Entry("Esqueletron Primordial", ItemID.MechanicalSkull, NPCID.SkeletronPrime),
			Entry("Plantera", ItemID.PlanteraBossBag, NPCID.Plantera),
			Entry("Golem", ItemID.LihzahrdPowerCell, NPCID.Golem),
			Entry("Duque Fishron", ItemID.TruffleWorm, NPCID.DukeFishron),
			Entry("Imperatriz da Luz", ItemID.EmpressButterfly, NPCID.HallowBoss),
			Entry("Cultista Lunatico", ItemID.CultistBossBag, NPCID.CultistBoss),
			Entry("Senhor da Lua", ItemID.CelestialSigil, NPCID.MoonLordCore),
		};

		private static readonly Color MessageColor = new Color(255, 120, 120);

		private static Boss Entry(string name, int icon, params int[] types)
		{
			return new Boss { Name = name, Icon = icon, Types = types };
		}

		public static void Request(int index)
		{
			if (index < 0 || index >= Bosses.Length)
			{
				return;
			}

			if (Main.netMode == NetmodeID.MultiplayerClient)
			{
				ModPacket packet = ModContent.GetInstance<TimeControlSystem>().Mod.GetPacket();
				packet.Write((byte)LunaticPacket.SummonBoss);
				packet.Write((byte)index);
				packet.Send();
				return;
			}

			Summon(index, Main.myPlayer);
		}

		public static void Summon(int index, int playerIndex)
		{
			if (index < 0 || index >= Bosses.Length)
			{
				return;
			}

			Boss boss = Bosses[index];
			Player player = Main.player[playerIndex];

			if (!player.active || player.dead)
			{
				return;
			}

			if (NPC.AnyNPCs(boss.Types[0]))
			{
				Say(boss.Name + " ja esta presente.");
				return;
			}

			if (boss.Types[0] == NPCID.WallofFlesh)
			{
				SummonWallOfFlesh(player, boss);
				return;
			}

			SoundEngine.PlaySound(SoundID.Roar, player.Center);

			// SpawnOnPlayer announces the boss and syncs it, like a summoning item.
			foreach (int type in boss.Types)
			{
				NPC.SpawnOnPlayer(playerIndex, type);
			}
		}

		// The wall can only rise from the underworld, the same rule its voodoo doll follows.
		private static void SummonWallOfFlesh(Player player, Boss boss)
		{
			if (player.Center.Y / 16f < Main.UnderworldLayer)
			{
				Say(boss.Name + " so pode ser invocada no Submundo.");
				return;
			}

			SoundEngine.PlaySound(SoundID.Roar, player.Center);
			NPC.SpawnWOF(player.Center);
		}

		private static void Say(string message)
		{
			if (Main.netMode == NetmodeID.Server)
			{
				ChatHelper.BroadcastChatMessage(NetworkText.FromLiteral(message), MessageColor);
			}
			else
			{
				Main.NewText(message, MessageColor);
			}
		}
	}
}
