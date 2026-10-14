using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.Chat;
using Terraria.GameContent.Events;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace LunaticMovset.Common
{
	// Sent over the network as a byte, so keep the values stable.
	public enum TimeAction : byte
	{
		Dawn,
		Noon,
		Dusk,
		Midnight,
		FreezeTime,
		Rain,
		Sandstorm,
		SlimeRain,
		Wind,
		ClearSky,
		BloodMoon,
		Eclipse,
		GoblinArmy,
		Pirates,
		FrostLegion,
		Martians,
		PumpkinMoon,
		FrostMoon,
		Party,
		StopEvents,
	}

	public enum LunaticPacket : byte
	{
		TimeAction,
		SummonBoss,
	}

	// The cultist's command over time, weather and events. World state belongs to the
	// server, so a client only asks for the change and the server applies and syncs it.
	public class TimeControlSystem : ModSystem
	{
		private const float StrongWind = 0.8f;
		private const int WindHoldTicks = 60 * 60 * 10;

		// While frozen the clock stops, but the world keeps updating as usual.
		public static bool Frozen { get; private set; }

		public static bool Windy => Math.Abs(Main.windSpeedTarget) >= StrongWind * 0.9f;

		public static bool InvasionActive(int type) => Main.invasionType == type && Main.invasionSize > 0;

		public static void Request(TimeAction action)
		{
			SoundEngine.PlaySound(SoundID.Item4);

			if (Main.netMode == NetmodeID.MultiplayerClient)
			{
				ModPacket packet = ModContent.GetInstance<TimeControlSystem>().Mod.GetPacket();
				packet.Write((byte)LunaticPacket.TimeAction);
				packet.Write((byte)action);
				packet.Send();
				return;
			}

			Apply(action);
		}

		public static void Apply(TimeAction action)
		{
			string message = Perform(action);

			if (Main.netMode == NetmodeID.Server)
			{
				NetMessage.SendData(MessageID.WorldData);
				ChatHelper.BroadcastChatMessage(NetworkText.FromLiteral(message), MessageColor);
			}
			else
			{
				Main.NewText(message, MessageColor);
			}
		}

		private static readonly Color MessageColor = new Color(150, 210, 255);

		private static string Perform(TimeAction action)
		{
			switch (action)
			{
				case TimeAction.Dawn:
					Main.SkipToTime(0, true);
					return "O Cultista chama o amanhecer.";

				case TimeAction.Noon:
					Main.SkipToTime(27000, true);
					return "O sol se ergue ao meio-dia.";

				case TimeAction.Dusk:
					Main.SkipToTime(0, false);
					return "O Cultista chama o anoitecer.";

				case TimeAction.Midnight:
					Main.SkipToTime(16200, false);
					return "A lua chega ao seu ponto mais alto.";

				case TimeAction.FreezeTime:
					Frozen = !Frozen;
					return Frozen ? "O tempo para." : "O tempo volta a correr.";

				case TimeAction.Rain:
					if (Main.raining)
					{
						Main.StopRain();
						return "A chuva cessa.";
					}

					Main.StartRain();
					return "Nuvens de chuva se formam.";

				case TimeAction.Sandstorm:
					if (Sandstorm.Happening)
					{
						Sandstorm.StopSandstorm();
						return "A tempestade de areia se dissipa.";
					}

					Sandstorm.StartSandstorm();
					return "Uma tempestade de areia se levanta.";

				case TimeAction.SlimeRain:
					if (Main.slimeRain)
					{
						Main.StopSlimeRain(true);
					}
					else
					{
						Main.StartSlimeRain(true);
					}

					return Main.slimeRain ? "Slimes caem do ceu!" : "A chuva de slimes termina.";

				case TimeAction.Wind:
					if (Windy)
					{
						Main.windSpeedTarget = 0f;
						Main.windCounter = 60;
						return "O vento se acalma.";
					}

					// Holding the counter keeps vanilla from rolling a new wind right away.
					Main.windSpeedTarget = Main.rand.NextBool() ? StrongWind : -StrongWind;
					Main.windCounter = WindHoldTicks;
					return "Um vendaval sopra.";

				case TimeAction.ClearSky:
					Main.StopRain();
					Sandstorm.StopSandstorm();

					if (Main.slimeRain)
					{
						Main.StopSlimeRain(true);
					}

					Main.windSpeedTarget = 0f;
					Main.windCounter = 60;
					return "O ceu se abre.";

				case TimeAction.BloodMoon:
					if (Main.bloodMoon)
					{
						Main.bloodMoon = false;
						return "A lua de sangue se apaga.";
					}

					// A blood moon only exists at night.
					if (Main.dayTime)
					{
						Main.SkipToTime(0, false);
					}

					Main.bloodMoon = true;
					return "A lua de sangue esta nascendo...";

				case TimeAction.Eclipse:
					if (Main.eclipse)
					{
						Main.eclipse = false;
						return "O eclipse termina.";
					}

					if (!Main.dayTime)
					{
						Main.SkipToTime(0, true);
					}

					Main.eclipse = true;
					return "Um eclipse solar esta acontecendo!";

				case TimeAction.GoblinArmy:
					return ToggleInvasion(InvasionID.GoblinArmy, "O exercito goblin");

				case TimeAction.Pirates:
					return ToggleInvasion(InvasionID.PirateInvasion, "A invasao pirata");

				case TimeAction.FrostLegion:
					return ToggleInvasion(InvasionID.SnowLegion, "A Legiao Gelada");

				case TimeAction.Martians:
					return ToggleInvasion(InvasionID.MartianMadness, "A invasao marciana");

				case TimeAction.PumpkinMoon:
					return ToggleMoonEvent(Main.pumpkinMoon, Main.startPumpkinMoon, "A Lua de Abobora");

				case TimeAction.FrostMoon:
					return ToggleMoonEvent(Main.snowMoon, Main.startSnowMoon, "A Lua Gelada");

				case TimeAction.Party:
					BirthdayParty.ToggleManualParty();
					return BirthdayParty.ManualParty ? "Hora da festa!" : "A festa acabou.";

				case TimeAction.StopEvents:
					StopEvents();
					return "O Cultista silencia todos os eventos.";
			}

			return string.Empty;
		}

		private static string ToggleInvasion(int type, string name)
		{
			if (InvasionActive(type))
			{
				StopInvasion();
				return name + " recua.";
			}

			StopInvasion();
			Main.invasionDelay = 0;
			Main.StartInvasion(type);

			// Vanilla refuses to start an invasion until someone has at least 200 max life.
			return Main.invasionType == type ? name + " se aproxima!" : name + " ainda nao responde ao chamado (precisa de 200 de vida maxima).";
		}

		private static string ToggleMoonEvent(bool active, Action start, string name)
		{
			if (active)
			{
				Main.stopMoonEvent();
				return name + " termina.";
			}

			if (Main.pumpkinMoon || Main.snowMoon)
			{
				Main.stopMoonEvent();
			}

			// The moon events only run at night.
			if (Main.dayTime)
			{
				Main.SkipToTime(0, false);
			}

			start();
			return name + " esta nascendo...";
		}

		private static void StopInvasion()
		{
			Main.invasionType = InvasionID.None;
			Main.invasionSize = 0;
		}

		private static void StopEvents()
		{
			Main.bloodMoon = false;
			Main.eclipse = false;

			if (Main.pumpkinMoon || Main.snowMoon)
			{
				Main.stopMoonEvent();
			}

			StopInvasion();

			if (BirthdayParty.ManualParty)
			{
				BirthdayParty.ToggleManualParty();
			}

			if (Main.slimeRain)
			{
				Main.StopSlimeRain(true);
			}
		}

		public override void ModifyTimeRate(ref double timeRate, ref double tileUpdateRate, ref double eventUpdateRate)
		{
			if (Frozen)
			{
				timeRate = 0;
			}
		}

		public override void OnWorldLoad()
		{
			Frozen = false;
		}

		public override void OnWorldUnload()
		{
			Frozen = false;
		}

		public override void NetSend(BinaryWriter writer)
		{
			writer.Write(Frozen);
		}

		public override void NetReceive(BinaryReader reader)
		{
			Frozen = reader.ReadBoolean();
		}
	}
}
