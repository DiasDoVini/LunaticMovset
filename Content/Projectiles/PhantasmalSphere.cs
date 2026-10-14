using LunaticMovset.Common;
using Microsoft.Xna.Framework;

namespace LunaticMovset.Content.Projectiles
{
	// The cultist's energy orb, drawn as a small black hole in his own night-sky colours:
	// a magenta and teal disk around a starlit horizon.
	public class PhantasmalSphere : ChargedSphere
	{
		protected override Color GlowColor => CosmicPalette.Violet;

		protected override Color? HoleHot => CosmicPalette.Magenta;

		protected override Color? HoleCool => CosmicPalette.Teal;

		protected override Color? HolePhoton => CosmicPalette.Star;
	}
}
