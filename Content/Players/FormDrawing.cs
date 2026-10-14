using Terraria.DataStructures;

namespace LunaticMovset.Content.Players
{
	public static class FormDrawing
	{
		// Every form draws its own robed body, so the vanilla body, clothes and the
		// accessories worn on them are hidden while it is up.
		public static void HideVanillaBody()
		{
			PlayerDrawLayers.ArmOverItem.Hide();
			PlayerDrawLayers.HandOnAcc.Hide();
			PlayerDrawLayers.BladedGlove.Hide();
			PlayerDrawLayers.ProjectileOverArm.Hide();
			PlayerDrawLayers.Skin.Hide();
			PlayerDrawLayers.Leggings.Hide();
			PlayerDrawLayers.Shoes.Hide();
			PlayerDrawLayers.Robe.Hide();
			PlayerDrawLayers.SkinLongCoat.Hide();
			PlayerDrawLayers.ArmorLongCoat.Hide();
			PlayerDrawLayers.Torso.Hide();
			PlayerDrawLayers.Head.Hide();
			PlayerDrawLayers.HeadBack.Hide();
			PlayerDrawLayers.HairBack.Hide();
			PlayerDrawLayers.FaceAcc.Hide();
			PlayerDrawLayers.NeckAcc.Hide();
			PlayerDrawLayers.WaistAcc.Hide();
			PlayerDrawLayers.BackAcc.Hide();
			PlayerDrawLayers.OffhandAcc.Hide();
			PlayerDrawLayers.FrontAccBack.Hide();
			PlayerDrawLayers.FrontAccFront.Hide();
			PlayerDrawLayers.Wings.Hide();
			PlayerDrawLayers.Tails.Hide();
			PlayerDrawLayers.Shield.Hide();
			PlayerDrawLayers.SolarShield.Hide();
			PlayerDrawLayers.Backpacks.Hide();
			PlayerDrawLayers.BalloonAcc.Hide();
			PlayerDrawLayers.JimsCloak.Hide();
			PlayerDrawLayers.ForbiddenSetRing.Hide();
			PlayerDrawLayers.LeinforsHairShampoo.Hide();
			PlayerDrawLayers.Carpet.Hide();
			PlayerDrawLayers.PortableStool.Hide();
			PlayerDrawLayers.EyebrellaCloud.Hide();
			PlayerDrawLayers.BeetleBuff.Hide();
			PlayerDrawLayers.CaptureTheGem.Hide();
			PlayerDrawLayers.IceBarrier.Hide();
		}
	}
}
