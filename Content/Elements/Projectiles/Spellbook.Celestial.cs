using Microsoft.Xna.Framework;
using Terraria.ID;
using Terraria.ModLoader;

namespace LunaticMovset.Content.Elements.Projectiles
{
	// The four planetary cultists' specs, drawn with the art from the Solar, Nebula,
	// Stardust and Vortex skies and pillar enemies. Kept self-contained:
	// nothing here refers to the other Spellbook file, whose fields may not be set yet
	// while these are being initialised.
	public static partial class Spellbook
	{
		// ---------------------------------------------------------------- art

		// Solar
		public static readonly SpriteArt SolarBurstArt = new("Terraria/Images/Projectile_953") { Frames = 5, Facing = ArtFacing.None };
		public static readonly SpriteArt DaybreakArt = new("Terraria/Images/Projectile_636") { Facing = ArtFacing.VelocityUp, Scale = 0.9f };
		public static readonly SpriteArt MeteorStreakArt = new("Terraria/Images/Misc/SolarSky/Meteor") { Frames = 4, RotationOffset = -MathHelper.PiOver4 * 3f, Scale = 1.1f, Trail = 0.2f };
		public static readonly SpriteArt HelFireArt = new("Terraria/Images/Projectile_553") { Facing = ArtFacing.Spin, Spin = 0.3f, Scale = 1.4f };
		public static readonly SpriteArt CoriteArt = new("Terraria/Images/NPC_418") { Frames = 8, FrameTicks = 4, Facing = ArtFacing.None, Scale = 0.9f };
		public static readonly SpriteArt DrakomireArt = new("Terraria/Images/NPC_415") { Frames = 10, FrameTicks = 5, Facing = ArtFacing.None, FacesLeft = true, Scale = 0.8f, Lit = true };

		// Nebula
		public static readonly SpriteArt NebulaBlazeArt = new("Terraria/Images/Projectile_634") { Frames = 4, Facing = ArtFacing.Spin, Spin = 0.2f };
		public static readonly SpriteArt NebulaArcanumArt = new("Terraria/Images/Projectile_617") { Facing = ArtFacing.Spin, Spin = 0.12f, Glow = true, Tint = new Color(255, 170, 240), Scale = 1.3f };
		public static readonly SpriteArt SpiritFlameArt = new("Terraria/Images/Projectile_659") { Frames = 6, Facing = ArtFacing.None };
		public static readonly SpriteArt DrakinShotArt = new("Terraria/Images/Projectile_671") { Frames = 2, Facing = ArtFacing.VelocityUp };
		public static readonly SpriteArt MindOrbArt = new("Terraria/Images/Projectile_675") { Facing = ArtFacing.Spin, Spin = 0.2f, Glow = true, Tint = new Color(255, 190, 250) };
		public static readonly SpriteArt NebulaBrainArt = new("Terraria/Images/NPC_420") { Frames = 6, FrameTicks = 6, Facing = ArtFacing.None, FacesLeft = true, Scale = 0.8f };
		public static readonly SpriteArt HeadcrabArt = new("Terraria/Images/NPC_421") { Frames = 6, FrameTicks = 6, Facing = ArtFacing.None, FacesLeft = true };

		// Stardust
		public static readonly SpriteArt StarArt = new("Terraria/Images/Misc/StarDustSky/Star 1") { Facing = ArtFacing.Spin, Spin = 0.1f, Glow = true, Tint = new Color(150, 210, 255), Scale = 0.5f, Trail = 0.3f };
		public static readonly SpriteArt BigStarArt = new("Terraria/Images/Misc/StarDustSky/Star 0") { Facing = ArtFacing.Spin, Spin = 0.05f, Glow = true, Tint = new Color(170, 220, 255), Scale = 0.7f };
		public static readonly SpriteArt CellShotArt = new("Terraria/Images/Projectile_614") { Frames = 4, Facing = ArtFacing.None };
		public static readonly SpriteArt ThunderSpearShotArt = new("Terraria/Images/Projectile_732") { Frames = 4, FrameTicks = 3 };
		public static readonly SpriteArt KrakenArt = new("Terraria/Images/Projectile_554") { Facing = ArtFacing.Spin, Spin = 0.3f, Scale = 1.6f };
		public static readonly SpriteArt StardustCellArt = new("Terraria/Images/NPC_406") { Frames = 2, FrameTicks = 10, Facing = ArtFacing.None };
		public static readonly SpriteArt JellyfishArt = new("Terraria/Images/NPC_407") { Frames = 5, FrameTicks = 7, Facing = ArtFacing.None, Scale = 0.9f };
		public static readonly SpriteArt DragonHeadArt = new("Terraria/Images/Projectile_625") { Facing = ArtFacing.VelocityUp };
		public static readonly SpriteArt DragonBodyArt = new("Terraria/Images/Projectile_626") { Facing = ArtFacing.VelocityUp };
		public static readonly SpriteArt DragonBodyAltArt = new("Terraria/Images/Projectile_627") { Facing = ArtFacing.VelocityUp };
		public static readonly SpriteArt DragonTailArt = new("Terraria/Images/Projectile_628") { Facing = ArtFacing.VelocityUp };

		// Vortex
		public static readonly SpriteArt VortexBurstArt = new("Terraria/Images/Projectile_645") { Frames = 7, Facing = ArtFacing.None };
		public static readonly SpriteArt VortexArrowArt = new("Terraria/Images/Projectile_639") { Facing = ArtFacing.VelocityUp, Trail = 0.3f };
		public static readonly SpriteArt PhantasmArrowArt = new("Terraria/Images/Projectile_631") { Facing = ArtFacing.VelocityUp, Trail = 0.3f };
		public static readonly SpriteArt VortexRocketArt = new("Terraria/Images/Projectile_616") { Facing = ArtFacing.VelocityUp, Scale = 1.2f };
		public static readonly SpriteArt MagnetSphereArt = new("Terraria/Images/Projectile_254") { Frames = 5, Facing = ArtFacing.None, Scale = 1.2f };
		public static readonly SpriteArt PhantasmalBoltArt = new("Terraria/Images/Projectile_462") { Frames = 5, Facing = ArtFacing.VelocityUp, Scale = 1.2f };
		public static readonly SpriteArt VortexPortalArt = new("Terraria/Images/Projectile_579") { Facing = ArtFacing.Spin, Spin = 0.08f, Glow = true, Tint = new Color(140, 255, 210) };
		public static readonly SpriteArt TurretPortalArt = new("Terraria/Images/Projectile_641") { Facing = ArtFacing.Spin, Spin = 0.06f, Scale = 1.3f };
		public static readonly SpriteArt HornetArt = new("Terraria/Images/NPC_427") { Frames = 9, FrameTicks = 4, Facing = ArtFacing.None, FacesLeft = true, Scale = 0.8f, Lit = true };

		// Which elements burst with real art (see ElementBlast).
		public static SpriteArt BurstArtFor(Element element)
		{
			return element switch
			{
				Element.Solar => SolarBurstArt,
				Element.Vortex => VortexBurstArt,
				_ => null,
			};
		}

		// ---------------------------------------------------------------- solar

		public static readonly BoltSpec DaybreakSpear = Bolt(new BoltSpec { Element = Element.Solar, Look = BoltLook.Lance, Radius = 7f, Pierce = 2, Life = 70, BlastRadius = 70f, BlastRatio = 0.5f, Debuff = ModContent.BuffType<Buffs.SolarDetonation>(), DebuffTime = 150, Art = DaybreakArt });
		public static readonly BoltSpec SolarMeteor = Bolt(new BoltSpec { Element = Element.Solar, Radius = 16f, Pierce = -1, Life = 45, TileCollide = false, BlastRadius = 120f, BlastRatio = 1f, Debuff = BuffID.Daybreak, DeathSound = SoundID.Item89, Art = MeteorStreakArt });
		public static readonly BoltSpec HelFire = Bolt(new BoltSpec { Element = Element.Solar, Radius = 8f, Pierce = 3, Life = 150, Gravity = 0.15f, Bounces = 3, Debuff = BuffID.Daybreak, DebuffTime = 120, Art = HelFireArt });
		public static readonly BoltSpec Corite = Bolt(new BoltSpec { Element = Element.Solar, Radius = 18f, Life = 150, Homing = 0.06f, HomingRange = 700f, BlastRadius = 110f, BlastRatio = 1f, Debuff = BuffID.Daybreak, Art = CoriteArt });
		public static readonly BoltSpec SolarDrill = Bolt(new BoltSpec { Element = Element.Solar, Radius = 10f, Pierce = -1, HitCooldown = 15, Life = 110, TileCollide = false, MineRadius = 30f, MineBudget = 100, Debuff = BuffID.Daybreak, Art = HelFireArt });

		public static readonly BeamSpec SolarFlareBeam = Beam(new BeamSpec { Element = Element.Solar, Width = 36f, Push = 2f, Debuff = BuffID.Daybreak });

		public static readonly PillarSpec SolarPillar = Pillar(new PillarSpec { Element = Element.Solar, Width = 110f, Height = 600f, Launch = 14f, Debuff = BuffID.Daybreak, Sound = SoundID.Item74 });

		public static readonly MinionSpec Drakomire = Minion(new MinionSpec { Element = Element.Solar, Mode = MinionMode.Dasher, Look = MinionLook.Flame, Size = 22f, DashSpeed = 17f, DashInterval = 44, Debuff = BuffID.Daybreak, Art = DrakomireArt });
		public static readonly MinionSpec SolarTotem = Minion(new MinionSpec { Element = Element.Solar, Mode = MinionMode.Sentry, Look = MinionLook.Totem, Size = 20f, Shot = DaybreakSpear, ShotSpeed = 16f, FireInterval = 30 });

		// ---------------------------------------------------------------- nebula

		private static int Weakened => ModContent.BuffType<global::LunaticMovset.Content.Buffs.LunarWeakness>();

		public static readonly BoltSpec NebulaBlaze = Bolt(new BoltSpec { Element = Element.Nebula, Radius = 9f, Life = 120, Homing = 0.08f, HomingRange = 600f, Debuff = BuffID.Confused, DebuffTime = 90, Art = NebulaBlazeArt });
		public static readonly BoltSpec NebulaArcanum = Bolt(new BoltSpec { Element = Element.Nebula, Radius = 20f, Pierce = -1, HitCooldown = 20, Life = 240, TileCollide = false, Drag = 0.985f, ZapInterval = 14, ZapRange = 300f, ZapRatio = 0.6f, BlastRadius = 160f, BlastRatio = 1.5f, Art = NebulaArcanumArt });
		public static readonly BoltSpec SpiritFlame = Bolt(new BoltSpec { Element = Element.Nebula, Radius = 8f, Life = 200, Homing = 0.15f, HomingRange = 800f, Debuff = Weakened, DebuffTime = 300, Art = SpiritFlameArt });
		public static readonly BoltSpec MindOrb = Bolt(new BoltSpec { Element = Element.Nebula, Radius = 6f, Life = 100, Homing = 0.05f, Debuff = BuffID.Confused, DebuffTime = 60, Art = MindOrbArt });
		public static readonly BoltSpec DrakinShot = Bolt(new BoltSpec { Element = Element.Nebula, Look = BoltLook.Needle, Radius = 5f, Pierce = 2, Life = 70, Art = DrakinShotArt });
		public static readonly BoltSpec NebulaDrill = Bolt(new BoltSpec { Element = Element.Nebula, Radius = 12f, Pierce = -1, HitCooldown = 15, Life = 110, TileCollide = false, MineRadius = 34f, MineBudget = 110, Art = NebulaArcanumArt });

		public static readonly BeamSpec NebulaBeam = Beam(new BeamSpec { Element = Element.Nebula, Width = 32f, Push = 1f, Debuff = BuffID.Confused, DebuffTime = 120 });

		public static readonly PillarSpec NebulaSkyBeam = Pillar(new PillarSpec { Element = Element.Nebula, FromSky = true, Width = 90f, Height = 900f, Launch = 6f, Debuff = BuffID.Confused, Sound = SoundID.Item117 with { Volume = 0.6f } });

		public static readonly ZoneSpec MindBlast = Zone(new ZoneSpec { Element = Element.Nebula, Look = ZoneLook.Fog, Radius = 240f, HitCooldown = 20, Debuff = BuffID.Confused, DebuffTime = 240, Debuff2 = Weakened, Debuff2Time = 480, Slow = 0.93f, EndBlastRadius = 180f, StartSound = SoundID.Item117 });

		public static readonly MinionSpec NebulaBrain = Minion(new MinionSpec { Element = Element.Nebula, Look = MinionLook.Eye, Size = 16f, Shot = MindOrb, ShotSpeed = 11f, FireInterval = 30, Art = NebulaBrainArt });
		public static readonly MinionSpec Headcrab = Minion(new MinionSpec { Element = Element.Nebula, Mode = MinionMode.Sentry, Look = MinionLook.Eye, Size = 20f, Shot = DrakinShot, ShotSpeed = 15f, FireInterval = 22, ShotCount = 2, Spread = 0.2f, Art = HeadcrabArt });

		// ---------------------------------------------------------------- stardust

		public static readonly BoltSpec StarBolt = Bolt(new BoltSpec { Element = Element.Stardust, Radius = 7f, Pierce = 2, Life = 80, Debuff = BuffID.StardustMinionBleed, DebuffTime = 120, Art = StarArt });
		public static readonly BoltSpec FallingStar = Bolt(new BoltSpec { Element = Element.Stardust, Radius = 10f, Life = 120, BlastRadius = 70f, BlastRatio = 0.5f, Debuff = BuffID.StardustMinionBleed, Art = BigStarArt });
		public static readonly BoltSpec CellShot = Bolt(new BoltSpec { Element = Element.Stardust, Radius = 8f, Life = 150, Homing = 0.1f, HomingRange = 700f, Debuff = BuffID.StardustMinionBleed, Art = CellShotArt });
		public static readonly BoltSpec ThunderSpearShot = Bolt(new BoltSpec { Element = Element.Stardust, Radius = 7f, Pierce = 5, Life = 70, TileCollide = false, Art = ThunderSpearShotArt });
		public static readonly BoltSpec StarMine = Bolt(new BoltSpec { Element = Element.Stardust, Radius = 9f, Life = 40, TileCollide = false, Drag = 0.9f, BlastRadius = 90f, BlastRatio = 1f, Art = BigStarArt });
		public static readonly BoltSpec StarDrill = Bolt(new BoltSpec { Element = Element.Stardust, Radius = 10f, Pierce = -1, HitCooldown = 15, Life = 110, TileCollide = false, MineRadius = 30f, MineBudget = 100, Art = KrakenArt });

		public static readonly ZoneSpec Starfall = Zone(new ZoneSpec { Element = Element.Stardust, Look = ZoneLook.Field, Radius = 220f, HitCooldown = 0, Rain = FallingStar, RainInterval = 5, RainHeight = 520f, RainSpeed = 16f, StartSound = SoundID.Item9 });

		public static readonly MinionSpec StardustCell = Minion(new MinionSpec { Element = Element.Stardust, Size = 14f, Shot = CellShot, ShotSpeed = 10f, FireInterval = 34, Art = StardustCellArt });
		public static readonly MinionSpec Jellyfish = Minion(new MinionSpec { Element = Element.Stardust, Mode = MinionMode.Sentry, Size = 24f, Zap = true, FireInterval = 16, Range = 480f, Art = JellyfishArt });

		// ---------------------------------------------------------------- vortex

		public static readonly BoltSpec VortexArrow = Bolt(new BoltSpec { Element = Element.Vortex, Look = BoltLook.Needle, Radius = 5f, Life = 60, ArmorPenetration = 10, Debuff = ModContent.BuffType<Buffs.VortexShred>(), DebuffTime = 300, Art = VortexArrowArt });
		public static readonly BoltSpec PhantasmArrow = Bolt(new BoltSpec { Element = Element.Vortex, Look = BoltLook.Needle, Radius = 5f, Pierce = 2, Life = 90, Homing = 0.09f, HomingRange = 600f, Art = PhantasmArrowArt });
		public static readonly BoltSpec VortexRocket = Bolt(new BoltSpec { Element = Element.Vortex, Radius = 7f, Life = 140, Homing = 0.07f, HomingRange = 700f, BlastRadius = 80f, BlastRatio = 0.8f, DeathSound = SoundID.Item62, Art = VortexRocketArt });
		public static readonly BoltSpec CircusRocket = Bolt(new BoltSpec { Element = Element.Vortex, Radius = 7f, Life = 180, Homing = 0.13f, HomingRange = 900f, BlastRadius = 70f, BlastRatio = 0.7f, DeathSound = SoundID.Item62, Debuff = ModContent.BuffType<Buffs.VortexShred>(), DebuffTime = 300, Art = VortexRocketArt });
		public static readonly BoltSpec MagnetSphere = Bolt(new BoltSpec { Element = Element.Vortex, Radius = 16f, Pierce = -1, HitCooldown = 20, Life = 300, TileCollide = false, Drag = 0.97f, ZapInterval = 12, ZapRange = 320f, ZapRatio = 0.7f, Debuff = BuffID.Electrified, Art = MagnetSphereArt });
		public static readonly BoltSpec LunarFlare = Bolt(new BoltSpec { Element = Element.Vortex, Look = BoltLook.Lance, Radius = 10f, Pierce = -1, Life = 24, TileCollide = false, BlastRadius = 110f, BlastRatio = 1f, Debuff = BuffID.Electrified, Art = PhantasmalBoltArt });
		public static readonly BoltSpec PhantasmalDrill = Bolt(new BoltSpec { Element = Element.Vortex, Radius = 8f, Pierce = -1, HitCooldown = 15, Life = 90, TileCollide = false, MineRadius = 26f, MineBudget = 90, Art = PhantasmalBoltArt });

		public static readonly ZoneSpec VortexPortal = Zone(new ZoneSpec { Element = Element.Vortex, Look = ZoneLook.Swirl, Radius = 280f, HitCooldown = 12, HitRadius = 0.35f, Pull = 1f, Swirl = 0.5f, ZapInterval = 15, Debuff = BuffID.Electrified, EndBlastRadius = 180f, EndBlastRatio = 2f, StartSound = SoundID.Item113, Art = VortexPortalArt, ArtSize = 200f });
		public static readonly ZoneSpec VortexSingularity = Zone(new ZoneSpec { Element = Element.Vortex, Look = ZoneLook.Swirl, Radius = 900f, HitCooldown = 10, HitRadius = 0.2f, Pull = 1.5f, Swirl = 0.8f, ZapInterval = 5, ZapCount = 2, SkyStrike = true, ZapRatio = 1.2f, Debuff = BuffID.Electrified, EndBlastRadius = 600f, EndBlastRatio = 5f, Brightness = -0.15f, StartSound = SoundID.Roar, Art = VortexPortalArt, ArtSize = 460f });

		public static readonly MinionSpec Hornet = Minion(new MinionSpec { Element = Element.Vortex, Mode = MinionMode.Dasher, Size = 16f, DashSpeed = 22f, DashInterval = 30, Debuff = BuffID.Electrified, Art = HornetArt });
		public static readonly MinionSpec VortexTurret = Minion(new MinionSpec { Element = Element.Vortex, Mode = MinionMode.Sentry, Size = 22f, Zap = true, FireInterval = 14, Range = 520f, Art = TurretPortalArt });
	}
}
