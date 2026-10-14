using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements
{
	// ZA WARUDO: time stops for everything but the one who stopped it. Enemies and their
	// projectiles freeze where they are; the world's colours invert for a heartbeat and
	// then drain. It only affects this client, as it exists for single player.
	public class TimeStopSystem : ModSystem
	{
		private const int FlashTicks = 10;

		private static int ticks;
		private static int total;

		public static bool Active => ticks > 0;

		public static void Begin(int duration)
		{
			ticks = duration;
			total = duration;
		}

		public override void PostUpdateEverything()
		{
			if (ticks <= 0)
			{
				return;
			}

			ticks--;
			int elapsed = total - ticks;

			if (elapsed < FlashTicks)
			{
				SpellDistortionSystem.SetInvert(1f - elapsed / (float)FlashTicks);
			}

			SpellDistortionSystem.SetBrightness(-0.25f);
		}

		public override void OnWorldUnload()
		{
			ticks = 0;
		}
	}

	public class TimeStopNPC : GlobalNPC
	{
		public override bool PreAI(NPC npc)
		{
			if (!TimeStopSystem.Active || npc.friendly || npc.townNPC)
			{
				return true;
			}

			npc.velocity = Vector2.Zero;
			return false;
		}
	}

	public class TimeStopProjectile : GlobalProjectile
	{
		private Vector2 held;
		private bool frozen;

		public override bool InstancePerEntity => true;

		public override bool PreAI(Projectile projectile)
		{
			if (TimeStopSystem.Active && projectile.hostile)
			{
				if (!frozen)
				{
					held = projectile.velocity;
					frozen = true;
				}

				// Its clock stops too.
				projectile.velocity = Vector2.Zero;
				projectile.timeLeft++;
				return false;
			}

			if (frozen)
			{
				projectile.velocity = held;
				frozen = false;
			}

			return true;
		}
	}
}
