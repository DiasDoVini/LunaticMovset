using Microsoft.Xna.Framework;

namespace LunaticMovset.Common
{
	// Drains the colour out of what is being drawn right now. The null cultist casts
	// spells that were never his, and they come out grey: BleachedSpells turns this on
	// around his projectiles, and the drawing helpers run their colours through it.
	public static class Ink
	{
		// 0 draws as it is, 1 draws in grey.
		public static float Bleach;

		public static Color Apply(Color color)
		{
			if (Bleach <= 0f)
			{
				return color;
			}

			// The same weights the eye uses, so bright colours stay bright.
			float grey = (color.R * 0.299f + color.G * 0.587f + color.B * 0.114f) / 255f;
			Color drained = new((byte)(grey * 255f), (byte)(grey * 255f), (byte)(grey * 255f), color.A);
			return Color.Lerp(color, drained, Bleach);
		}
	}
}
