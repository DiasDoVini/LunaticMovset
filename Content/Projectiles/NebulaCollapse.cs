using Microsoft.Xna.Framework;
using Terraria.ID;

namespace LunaticMovset.Content.Projectiles
{
	public class NebulaCollapse : GravityWell
	{
		protected override int RimDust => DustID.PurpleTorch;

		protected override int AccentDust => DustID.PinkTorch;

		protected override Color DebrisTint => new Color(235, 130, 255);

		protected override Color BlastTint => new Color(210, 120, 255);

		protected override Vector3 Glow => new Vector3(0.7f, 0.25f, 0.8f);
	}
}
