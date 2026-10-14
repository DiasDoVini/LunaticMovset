using LunaticMovset.Common;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements.Projectiles
{
	// The null cultist's mark: the spells he borrows come out drained of colour, while the
	// same spell cast by the mage it belongs to keeps its own. The bleach is switched on
	// around his projectiles and off again once they are drawn, so every shape and sprite
	// drawn in between comes out grey (see Ink).
	public class BleachedSpells : GlobalProjectile
	{
		// Not quite white: a little of the element still shows through.
		private const float Strength = 0.88f;

		public override bool PreDraw(Projectile projectile, ref Color lightColor)
		{
			if (Bleached(projectile))
			{
				Ink.Bleach = Strength;
			}

			return true;
		}

		public override void PostDraw(Projectile projectile, Color lightColor)
		{
			Ink.Bleach = 0f;
		}

		// Any spell of this mod, cast by someone wearing the null cultist's form: the elemental
		// ones and the lunatic cultist's own alike.
		private static bool Bleached(Projectile projectile)
		{
			if (projectile.ModProjectile?.Mod != ModContent.GetInstance<LunaticMovset>() || projectile.owner < 0 || projectile.owner >= Main.maxPlayers)
			{
				return false;
			}

			Player owner = Main.player[projectile.owner];
			return owner.active && owner.GetModPlayer<ElementalFormPlayer>().Form == Element.Null;
		}
	}
}
