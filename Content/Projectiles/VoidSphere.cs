using LunaticMovset.Common;
using Microsoft.Xna.Framework;

namespace LunaticMovset.Content.Projectiles
{
	// The corrupted orb: a black hole in the eclipse colours of the cultist's palette, the
	// night sky burning crimson, that eats a tunnel through the terrain once thrown.
	public class VoidSphere : ChargedSphere
	{
		// The tunnel is a little wider than the drawn horizon.
		private const float CarvePerHorizon = 1.2f;

		private static readonly Color Ember = CosmicPalette.EclipseHot;
		private static readonly Color Crimson = CosmicPalette.EclipseCool;
		private static readonly Color EmberEdge = CosmicPalette.EclipseEdge;

		protected override float MaxDamageMultiplier => 2.5f;

		protected override Color GlowColor => new Color(170, 30, 100);

		protected override Color? HoleHot => Ember;

		protected override Color? HoleCool => Crimson;

		protected override Color? HolePhoton => EmberEdge;

		// ai[2]: 1 for orbs thrown by Supernova Genesis, whose tunnels are too big to drop
		// every block as an item.
		private bool DropsBlocks => Projectile.ai[2] != 1f;

		protected override void WhileLaunched()
		{
			TileCarver.CarveCircle(Projectile.Center, Horizon * CarvePerHorizon, noItem: !DropsBlocks);
		}
	}
}
