using Microsoft.Xna.Framework;

namespace LunaticMovset.Content.Elements
{
	// Stored in projectile ai slots as a float, so keep the values stable.
	public enum Element
	{
		None = 0,
		Water = 1,
		Fire = 2,
		Earth = 3,
		Air = 4,
		Lightning = 5,
		Void = 6,
		Light = 7,
		Dark = 8,
		Blood = 9,
		Ice = 10,
		Solar = 11,
		Nebula = 12,
		Stardust = 13,
		Vortex = 14,

		// The null cultist, whose spells are borrowed from the others.
		Null = 15,

		// The Lunatic Cultist's own magic, which only his tomes carry.
		Cosmic = 16,
	}

	// The three colours each element's procedural effects are drawn with.
	public readonly struct ElementPalette
	{
		public readonly Color Hot;
		public readonly Color Cool;
		public readonly Color Core;

		public ElementPalette(Color hot, Color cool, Color core)
		{
			Hot = hot;
			Cool = cool;
			Core = core;
		}

		public static ElementPalette Of(Element element)
		{
			return element switch
			{
				Element.Water => new ElementPalette(new Color(70, 170, 255), new Color(40, 90, 210), new Color(215, 240, 255)),
				Element.Fire => new ElementPalette(new Color(255, 140, 40), new Color(220, 50, 20), new Color(255, 235, 170)),
				Element.Earth => new ElementPalette(new Color(200, 150, 85), new Color(120, 150, 70), new Color(245, 225, 175)),
				Element.Air => new ElementPalette(new Color(170, 255, 225), new Color(110, 210, 200), new Color(255, 255, 255)),
				Element.Lightning => new ElementPalette(new Color(255, 235, 90), new Color(120, 110, 255), new Color(255, 255, 225)),
				Element.Void => new ElementPalette(new Color(175, 90, 255), new Color(70, 25, 140), new Color(235, 210, 255)),
				Element.Light => new ElementPalette(new Color(255, 235, 160), new Color(140, 210, 255), new Color(255, 255, 255)),
				Element.Dark => new ElementPalette(new Color(225, 50, 95), new Color(95, 20, 70), new Color(255, 170, 200)),
				Element.Blood => new ElementPalette(new Color(235, 45, 60), new Color(125, 10, 30), new Color(255, 175, 170)),
				Element.Ice => new ElementPalette(new Color(160, 225, 255), new Color(70, 130, 225), new Color(240, 252, 255)),
				Element.Solar => new ElementPalette(new Color(255, 170, 50), new Color(210, 60, 20), new Color(255, 240, 185)),
				Element.Nebula => new ElementPalette(new Color(255, 90, 205), new Color(140, 40, 195), new Color(255, 215, 245)),
				Element.Stardust => new ElementPalette(new Color(95, 180, 255), new Color(40, 90, 225), new Color(225, 245, 255)),
				Element.Vortex => new ElementPalette(new Color(95, 235, 185), new Color(20, 125, 110), new Color(215, 255, 235)),
				Element.Null => new ElementPalette(new Color(185, 175, 225), new Color(60, 50, 92), new Color(245, 242, 255)),
				Element.Cosmic => new ElementPalette(new Color(235, 75, 195), new Color(125, 55, 215), new Color(245, 238, 255)),
				_ => new ElementPalette(Color.White, Color.Gray, Color.White),
			};
		}

		// Element stored in a projectile's ai slot.
		public static Element FromAi(float value)
		{
			return (Element)(int)value;
		}
	}
}
