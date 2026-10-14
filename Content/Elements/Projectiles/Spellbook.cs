using Microsoft.Xna.Framework;
using Terraria.ID;
using Terraria.ModLoader;
using WeaknessBuff = LunaticMovset.Content.Buffs.LunarWeakness;

namespace LunaticMovset.Content.Elements.Projectiles
{
	// Every spec for the generic spells, grouped by mage. Bolts come first because the
	// zones, minions and sentries below fire them.
	public static partial class Spellbook
	{
		// Writing a static constructor makes the first touch of any member run the field
		// initialisers, so EnsureLoaded reliably registers everything.
		static Spellbook()
		{
		}

		public static void EnsureLoaded()
		{
		}

		private static BoltSpec Bolt(BoltSpec spec) => SpecRegistry<BoltSpec>.Register(spec);

		private static ZoneSpec Zone(ZoneSpec spec) => SpecRegistry<ZoneSpec>.Register(spec);

		private static BeamSpec Beam(BeamSpec spec) => SpecRegistry<BeamSpec>.Register(spec);

		private static PillarSpec Pillar(PillarSpec spec) => SpecRegistry<PillarSpec>.Register(spec);

		private static MinionSpec Minion(MinionSpec spec) => SpecRegistry<MinionSpec>.Register(spec);

		private static int Weakness => ModContent.BuffType<WeaknessBuff>();

		// An exclusive debuff (see ElementDebuffs).
		private static int Ex<T>() where T : ModBuff => ModContent.BuffType<T>();

		// ---------------------------------------------------------------- art (see Assets/Utils/CATALOG.md)

		// Water
		public static readonly SpriteArt BubbleArt = new("WaterMage/Proj_Bubble_410") { Facing = ArtFacing.Spin, Spin = 0.05f, Scale = 0.9f, Trail = 0.25f };
		public static readonly SpriteArt TyphoonArt = new("WaterMage/Proj_Typhoon_409") { Frames = 3, Facing = ArtFacing.None, Scale = 0.55f };
		public static readonly SpriteArt SharkronArt = new("Terraria/Images/NPC_372") { Frames = 4, FrameTicks = 6, Facing = ArtFacing.None, Lit = true, Scale = 0.7f };

		// Fire
		public static readonly SpriteArt FireballArt = new("FireMage/Proj_CultistBossFireBall_467") { Frames = 4, Facing = ArtFacing.None, Scale = 0.75f, Trail = 0f };
		public static readonly SpriteArt SmallFireballArt = new("FireMage/Proj_CultistBossFireBall_467") { Frames = 4, Facing = ArtFacing.None, Scale = 0.45f, Trail = 0f };
		public static readonly SpriteArt EmberArt = new("FireMage/Proj_Flamelash_34") { Frames = 6, Facing = ArtFacing.VelocityUp, RotationOffset = MathHelper.Pi, Scale = 0.6f };
		public static readonly SpriteArt SunfuryArt = new("FireMage/Proj_Sunfury_35") { Facing = ArtFacing.Spin, Spin = 0.25f, Scale = 0.9f };
		public static readonly SpriteArt BetsyFireballArt = new("Terraria/Images/Projectile_686") { Facing = ArtFacing.VelocityUp, Scale = 1f, Trail = 0.2f };
		public static readonly SpriteArt FireDragonArt = new("SolarSky/Proj_MonkStaffT2Ghast_700") { Frames = 4, Scale = 0.8f };

		// Earth
		public static readonly SpriteArt PebbleArt = new("EarthMage/Proj_BoulderStaffOfEarth_261") { Facing = ArtFacing.Spin, Spin = 0.15f, Scale = 0.45f, Lit = true, Trail = 0f };
		public static readonly SpriteArt DrillArt = new("EarthMage/Proj_BoulderStaffOfEarth_261") { Facing = ArtFacing.Spin, Spin = 0.3f, Scale = 1.1f, Lit = true, Trail = 0.2f };
		public static readonly SpriteArt GolemFistArt = new("EarthMage/NPC_GolemFistLeft_247") { FacesLeft = true, RotationOffset = MathHelper.Pi, Scale = 0.8f, Lit = true };
		public static readonly SpriteArt CrystalLeafArt = new("EarthMage/Proj_CrystalLeaf_226") { Facing = ArtFacing.None, Scale = 1.3f };
		public static readonly SpriteArt CrystalShotArt = new("EarthMage/Proj_CrystalLeafShot_227") { Scale = 1f };
		public static readonly SpriteArt GolemRockArt = new("Terraria/Images/Projectile_909") { Frames = 6, Variants = true, Facing = ArtFacing.Spin, Spin = 0.15f, Lit = true, Trail = 0f };
		public static readonly SpriteArt PlanteraSeedArt = new("Terraria/Images/Projectile_275") { Frames = 2, FrameTicks = 4, Facing = ArtFacing.VelocityUp, Scale = 1.1f };

		// Air
		public static readonly SpriteArt WindSlashArt = new("WindMage/Proj_NightsEdge_972") { Frames = 4, FrameTicks = 3, Glow = true, Tint = new Color(170, 255, 225), Scale = 0.35f };
		public static readonly SpriteArt SonicBoomArt = new("WindMage/Proj_DD2SquireSonicBoom_684") { Facing = ArtFacing.VelocityUp, Glow = true, Tint = new Color(200, 255, 235), Scale = 0.5f };
		public static readonly SpriteArt MiniTornadoArt = new("WindMage/Proj_WeatherPainShot_969") { Frames = 8, FrameTicks = 3, Facing = ArtFacing.None, Scale = 1.2f };
		public static readonly SpriteArt HarpyFeatherArt = new("Terraria/Images/Projectile_38") { Facing = ArtFacing.VelocityUp, Scale = 1f, Trail = 0.2f };

		// Lightning
		public static readonly SpriteArt LightningOrbArt = new("LightningMage/Proj_CultistBossLightningOrb_465") { Frames = 4, Facing = ArtFacing.None, Scale = 0.35f, Trail = 0.2f };
		public static readonly SpriteArt ThunderWispArt = new("LightningMage/Proj_CultistBossLightningOrb_465") { Frames = 4, Facing = ArtFacing.None, Scale = 0.28f };
		public static readonly SpriteArt NimbusArt = new("LightningMage/NPC_AngryNimbus_250") { Frames = 4, FrameTicks = 6, Facing = ArtFacing.None, FacesLeft = true, Scale = 1.3f };
		public static readonly SpriteArt ProbeArt = new("Terraria/Images/NPC_139") { Facing = ArtFacing.None, FacesLeft = true, Lit = true, Scale = 1f };
		public static readonly SpriteArt SaucerMissileArt = new("Terraria/Images/Projectile_448") { Frames = 3, FrameTicks = 4, Facing = ArtFacing.VelocityUp, Scale = 1f };

		// Void
		public static readonly SpriteArt EclipseArt = new("VoidMage/Misc_SunEclipse") { Facing = ArtFacing.Spin, Spin = 0.01f, Glow = true, Tint = new Color(200, 140, 255), Scale = 1.4f };
		public static readonly SpriteArt PhantasmalSphereArt = new("Terraria/Images/Projectile_454") { Frames = 2, Facing = ArtFacing.None, Scale = 0.32f, Trail = 0.3f };
		public static readonly SpriteArt PhantasmalEyeArt = new("Terraria/Images/Projectile_452") { Facing = ArtFacing.VelocityUp, Scale = 0.9f, Trail = 0.4f };
		public static readonly SpriteArt TrueEyeArt = new("Terraria/Images/NPC_400") { Frames = 4, FrameTicks = 7, Facing = ArtFacing.None, Scale = 0.45f };

		// Light
		public static readonly SpriteArt LightDartArt = new("LightMage/Proj_FairyQueenRangedItemShot_932") { Glow = true, Tint = new Color(255, 235, 170), Scale = 0.45f, Trail = 0.25f };
		public static readonly SpriteArt PrismLanceArt = new("LightMage/Proj_FairyQueenLance_919") { Glow = true, Scale = 0.6f, Trail = 0.3f };
		public static readonly SpriteArt JudgementLanceArt = new("LightMage/Proj_FairyQueenLance_919") { Glow = true, Tint = new Color(255, 230, 150), Scale = 2.2f, Trail = 0.5f };
		public static readonly SpriteArt TerraprismaArt = new("LightMage/Proj_FairyQueenLance_919") { Glow = true, Scale = 0.55f };
		public static readonly SpriteArt GoldCrescentArt = new("WindMage/Proj_DD2SquireSonicBoom_684") { Facing = ArtFacing.VelocityUp, Glow = true, Tint = new Color(255, 225, 120), Scale = 1.1f, Trail = 0.4f };
		public static readonly SpriteArt SacredSwordArt = new("Terraria/Images/Item_" + ItemID.TrueExcalibur) { Facing = ArtFacing.None, RotationOffset = MathHelper.PiOver4 * 3f, Scale = 1.8f };

		// Dark
		public static readonly SpriteArt ScytheArt = new("DarkMage/Proj_DemonSickle_44") { Facing = ArtFacing.Spin, Spin = 0.35f, Scale = 0.7f };
		public static readonly SpriteArt DarkFireballArt = new("DarkMage/Proj_CultistBossFireBallClone_468") { Frames = 4, Facing = ArtFacing.None, Scale = 0.9f, Trail = 0f };
		public static readonly SpriteArt ReaperArt = new("DarkMage/NPC_Reaper_253") { Frames = 3, FrameTicks = 8, Facing = ArtFacing.None, FacesLeft = true, Scale = 1f };
		public static readonly SpriteArt ShadowClawArt = new("VoidMage/Proj_InsanityShadowFriendly_964") { Tint = new Color(150, 25, 60), RotationOffset = MathHelper.PiOver2, Anchor = new Vector2(0.35f, 1f) };
		public static readonly SpriteArt SkeletronHeadArt = new("Terraria/Images/NPC_35") { Facing = ArtFacing.None, Lit = true, Scale = 0.6f };
		public static readonly SpriteArt SkullArt = new("Terraria/Images/Projectile_270") { Frames = 3, Variants = true, Facing = ArtFacing.Spin, Spin = 0.2f, Scale = 0.8f, Trail = 0.3f };

		// Blood
		public static readonly SpriteArt VampireKnifeArt = new("BloodMage/Proj_VampireKnife_304") { Facing = ArtFacing.VelocityUp };
		public static readonly SpriteArt BloodDartArt = new("BloodMage/Proj_PoisonDartBlowgun_267") { Facing = ArtFacing.VelocityUp };
		public static readonly SpriteArt RubyArt = new("BloodMage/Proj_GemHookRuby_234") { Facing = ArtFacing.Spin, Spin = 0.15f, Scale = 1.2f };
		public static readonly SpriteArt BloodDropArt = new("BloodMage/Proj_BloodRain_245") { Facing = ArtFacing.VelocityUp, Trail = 0f };
		public static readonly SpriteArt BloodCloudArt = new("BloodMage/Proj_BloodCloudRaining_244") { Frames = 6, FrameTicks = 6, Facing = ArtFacing.None };
		public static readonly SpriteArt BloodletArt = new("BloodMage/Proj_BloodCloudMoving_243") { Frames = 4, FrameTicks = 6, Facing = ArtFacing.None, Scale = 1.3f };
		public static readonly SpriteArt BloodSpikeArt = new("BloodMage/Proj_SharpTears_756") { Frames = 6, Variants = true };
		public static readonly SpriteArt CreeperArt = new("Terraria/Images/NPC_267") { Facing = ArtFacing.None, Lit = true, Scale = 0.8f };
		public static readonly SpriteArt DreadnautilusArt = new("Terraria/Images/NPC_618") { Frames = 4, FrameTicks = 7, Facing = ArtFacing.None, FacesLeft = true, Lit = true, Scale = 0.5f };
		public static readonly SpriteArt NautilusTearArt = new("Terraria/Images/Projectile_813") { Facing = ArtFacing.VelocityUp, Scale = 0.55f, Trail = 0.2f };

		// Ice
		public static readonly SpriteArt FrostShardArt = new("IceMage/Proj_FrostShard_349") { Frames = 5, Variants = true, Facing = ArtFacing.VelocityUp, Scale = 1.3f };
		public static readonly SpriteArt IceSickleArt = new("IceMage/Proj_IceSickle_263") { Facing = ArtFacing.Spin, Spin = 0.3f };
		public static readonly SpriteArt FrostWaveArt = new("IceMage/Proj_FrostWave_348") { Facing = ArtFacing.VelocityUp, Scale = 1.4f, Trail = 0.3f };
		public static readonly SpriteArt IceSpearArt = new("IceMage/Proj_NorthPoleSpear_343") { Facing = ArtFacing.VelocityUp, Scale = 1.1f };
		public static readonly SpriteArt SnowflakeArt = new("IceMage/Proj_NorthPoleSnowflake_344") { Frames = 3, Variants = true, Facing = ArtFacing.Spin, Spin = 0.08f, Trail = 0f };
		public static readonly SpriteArt FrostSpriteArt = new("IceMage/Proj_CoolWhipProj_917") { Facing = ArtFacing.Spin, Spin = 0.04f, Scale = 0.75f };
		public static readonly SpriteArt IceStarArt = new("IceMage/Proj_CultistBossIceMist_464") { Facing = ArtFacing.Spin, Spin = 0.02f, Scale = 0.6f };
		public static readonly SpriteArt IceSpikeArt = new("IceMage/Proj_DeerclopsIceSpike_961") { Frames = 5, Variants = true };
		public static readonly SpriteArt IceQueenArt = new("Terraria/Images/NPC_345") { Frames = 6, FrameTicks = 7, Facing = ArtFacing.None, Scale = 0.28f };
		public static readonly SpriteArt EverscreamArt = new("Terraria/Images/NPC_344") { Frames = 10, FrameTicks = 7, Facing = ArtFacing.None, Lit = true, Scale = 0.42f };

		// ---------------------------------------------------------------- bolts

		// Water
		public static readonly BoltSpec IceShard = Bolt(new BoltSpec { Element = Element.Water, Look = BoltLook.Needle, Radius = 6f, Pierce = 2, Life = 90, Debuff = BuffID.Frostburn2, Slow = 0.5f, DeathSound = SoundID.Item27, Art = FrostShardArt });
		public static readonly BoltSpec Bubble = Bolt(new BoltSpec { Element = Element.Water, Radius = 7f, Debuff = Ex<Buffs.Soaked>(), DebuffTime = 300, Slow = 0.8f, DeathSound = SoundID.Item86, Art = BubbleArt });
		public static readonly BoltSpec RainDrop = Bolt(new BoltSpec { Element = Element.Water, Look = BoltLook.Drop, Radius = 5f, Life = 100, Debuff = Ex<Buffs.Soaked>(), DebuffTime = 300 });

		// Fire
		public static readonly BoltSpec Ember = Bolt(new BoltSpec { Element = Element.Fire, Radius = 5f, Gravity = 0.25f, Bounces = 2, Life = 150, Debuff = Ex<Buffs.Scorched>(), Art = EmberArt });
		public static readonly BoltSpec MagmaBore = Bolt(new BoltSpec { Element = Element.Fire, Radius = 11f, Pierce = -1, HitCooldown = 15, Life = 110, TileCollide = false, MineRadius = 26f, MineBudget = 80, Debuff = Ex<Buffs.Scorched>(), DeathSound = SoundID.Item74, Art = SunfuryArt });
		public static readonly BoltSpec SmallFireball = Bolt(new BoltSpec { Element = Element.Fire, Radius = 9f, BlastRadius = 70f, BlastRatio = 0.6f, Debuff = Ex<Buffs.Scorched>(), Art = SmallFireballArt });

		// Earth
		public static readonly BoltSpec Pebble = Bolt(new BoltSpec { Element = Element.Earth, Look = BoltLook.Rock, Radius = 6f, Gravity = 0.3f, Life = 120, Debuff = Ex<Buffs.Petrified>(), DebuffTime = 120, DeathSound = SoundID.Dig, Art = GolemRockArt });
		public static readonly BoltSpec TunnelDrill = Bolt(new BoltSpec { Element = Element.Earth, Look = BoltLook.Rock, Radius = 16f, Pierce = -1, HitCooldown = 15, Life = 160, TileCollide = false, MineRadius = 40f, MineBudget = 240, DeathSound = SoundID.Item70, Art = DrillArt });
		public static readonly BoltSpec CrystalShard = Bolt(new BoltSpec { Element = Element.Earth, Look = BoltLook.Needle, Radius = 6f, Pierce = 2, Life = 90, DeathSound = SoundID.Item27, Art = PlanteraSeedArt });

		// Air
		public static readonly BoltSpec AirNeedle = Bolt(new BoltSpec { Element = Element.Air, Look = BoltLook.Needle, Radius = 5f, Pierce = 4, Life = 60, Debuff = Ex<Buffs.Windswept>(), DebuffTime = 90, Art = HarpyFeatherArt });
		public static readonly BoltSpec WindDrill = Bolt(new BoltSpec { Element = Element.Air, Look = BoltLook.Blade, Radius = 9f, Pierce = -1, Life = 80, TileCollide = false, MineRadius = 20f, MineBudget = 70 });
		public static readonly BoltSpec SmallBlade = Bolt(new BoltSpec { Element = Element.Air, Look = BoltLook.Blade, Radius = 7f, Pierce = 2, Life = 60, TileCollide = false, Art = SonicBoomArt });

		// Lightning
		public static readonly BoltSpec Spark = Bolt(new BoltSpec { Element = Element.Lightning, Look = BoltLook.Spark, Radius = 5f, Life = 50, Chain = 1, ChainRange = 240f, Debuff = Ex<Buffs.Paralyzed>(), DebuffTime = 120 });
		public static readonly BoltSpec BallLightning = Bolt(new BoltSpec { Element = Element.Lightning, Radius = 14f, Pierce = -1, HitCooldown = 20, Life = 300, TileCollide = false, ZapInterval = 18, ZapRange = 260f, ZapRatio = 0.6f, BlastRadius = 140f, Debuff = Ex<Buffs.Paralyzed>(), Art = LightningOrbArt });
		public static readonly BoltSpec PlasmaCharge = Bolt(new BoltSpec { Element = Element.Lightning, Radius = 10f, Life = 120, MineOnImpact = true, MineRadius = 56f, MineBudget = 70, BlastRadius = 100f, DeathSound = SoundID.Item94, Art = SaucerMissileArt });

		// Void
		public static readonly BoltSpec VoidOrb = Bolt(new BoltSpec { Element = Element.Void, Look = BoltLook.Hole, Radius = 7f, Pierce = 2, Life = 110, Pull = 0.35f, PullRange = 140f, Art = PhantasmalSphereArt });
		public static readonly BoltSpec NullNeedle = Bolt(new BoltSpec { Element = Element.Void, Look = BoltLook.Needle, Radius = 5f, Pierce = 6, Life = 70, TileCollide = false, ArmorPenetration = 40 });
		public static readonly BoltSpec MiniHole = Bolt(new BoltSpec { Element = Element.Void, Look = BoltLook.Hole, Radius = 16f, Pierce = -1, HitCooldown = 15, Life = 300, TileCollide = false, Pull = 1.1f, PullRange = 320f, BlastRadius = 220f, BlastRatio = 2.5f });
		public static readonly BoltSpec Erasure = Bolt(new BoltSpec { Element = Element.Void, Look = BoltLook.Hole, Radius = 12f, Pierce = -1, HitCooldown = 15, Life = 120, TileCollide = false, MineRadius = 48f, MineBudget = 280, Erase = true });
		public static readonly BoltSpec SmallVoid = Bolt(new BoltSpec { Element = Element.Void, Look = BoltLook.Hole, Radius = 6f, Life = 100, Pull = 0.2f, PullRange = 100f, Art = PhantasmalEyeArt });

		// Light
		public static readonly BoltSpec LightDart = Bolt(new BoltSpec { Element = Element.Light, Look = BoltLook.Needle, Radius = 5f, Life = 120, Homing = 0.1f, HomingRange = 600f, Debuff = Ex<Buffs.RadiantMark>(), DebuffTime = 120, Art = LightDartArt });
		public static readonly BoltSpec PrismShard = Bolt(new BoltSpec { Element = Element.Light, Look = BoltLook.Needle, Radius = 5f, Pierce = 2, Life = 80, Art = PrismLanceArt });

		public static readonly BoltSpec LightCrescent = Bolt(new BoltSpec { Element = Element.Light, Radius = 22f, Pierce = -1, HitCooldown = 20, Life = 45, TileCollide = false, Debuff = Ex<Buffs.RadiantMark>(), DebuffTime = 300, Art = GoldCrescentArt });

		// Falls 700 pixels at 35 per tick, so it bursts right on the spot it was aimed at.
		public static readonly BoltSpec JudgementLance = Bolt(new BoltSpec { Element = Element.Light, Look = BoltLook.Lance, Radius = 14f, Pierce = -1, Life = 20, TileCollide = false, BlastRadius = 180f, BlastRatio = 1.5f, DeathSound = SoundID.Item122, Art = JudgementLanceArt });

		// Dark
		public static readonly BoltSpec ShadowBolt = Bolt(new BoltSpec { Element = Element.Dark, Radius = 7f, LifeSteal = 0.05f, Debuff = BuffID.ShadowFlame, DebuffTime = 120, Art = SkullArt });
		public static readonly BoltSpec Dagger = Bolt(new BoltSpec { Element = Element.Dark, Look = BoltLook.Needle, Radius = 5f, Pierce = 3, Life = 60, Art = ScytheArt });
		public static readonly BoltSpec CurseOrb = Bolt(new BoltSpec { Element = Element.Dark, Radius = 11f, Life = 90, BlastRadius = 180f, Debuff = Ex<Buffs.Terrified>(), DebuffTime = 400, Art = DarkFireballArt });
		public static readonly BoltSpec Corrosion = Bolt(new BoltSpec { Element = Element.Dark, Radius = 9f, Life = 100, MineOnImpact = true, MineRadius = 44f, MineBudget = 80, BlastRadius = 70f, BlastRatio = 0.5f });

		// Iconic signatures
		public static readonly SpriteArt PsychicRockArt = new("NebulaSky/Misc_FloatingRock_1") { Facing = ArtFacing.Spin, Spin = 0.2f, Scale = 2f, Lit = true, Trail = 0.2f };
		public static readonly BoltSpec PsychicRock = Bolt(new BoltSpec { Element = Element.Nebula, Radius = 12f, Pierce = 2, Life = 90, BlastRadius = 60f, BlastRatio = 0.5f, Debuff = BuffID.Confused, DebuffTime = 120, DeathSound = SoundID.Dig, Art = PsychicRockArt });
		public static readonly BoltSpec HollowPurple = Bolt(new BoltSpec { Element = Element.Void, Radius = 44f, Pierce = -1, HitCooldown = 12, Life = 150, TileCollide = false, MineRadius = 72f, MineBudget = 1200, Erase = true, Debuff = Ex<Buffs.Crushed>(), DebuffTime = 240, DeathSound = SoundID.Item14 });

		// ---------------------------------------------------------------- beams

		public static readonly BeamSpec WaterJet = Beam(new BeamSpec { Element = Element.Water, Width = 30f, Debuff = Ex<Buffs.Soaked>() });
		public static readonly BeamSpec HydroCutter = Beam(new BeamSpec { Element = Element.Water, Width = 14f, MaxLength = 520f, Push = 0f, MineRadius = 20f, MineInterval = 4, MinePerStrike = 5 });
		public static readonly BeamSpec ArcBeam = Beam(new BeamSpec { Element = Element.Lightning, Width = 26f, Push = 1f, Jagged = true, Debuff = Ex<Buffs.Paralyzed>() });
		public static readonly BeamSpec PrismBeam = Beam(new BeamSpec { Element = Element.Light, Width = 40f, Push = 2f, Rainbow = true, Debuff = Ex<Buffs.RadiantMark>() });
		public static readonly BeamSpec LaserDrill = Beam(new BeamSpec { Element = Element.Light, Width = 12f, MaxLength = 620f, Push = 0f, MineRadius = 22f, MineInterval = 4, MinePerStrike = 6 });
		public static readonly BeamSpec SoulDrain = Beam(new BeamSpec { Element = Element.Dark, Width = 24f, MaxLength = 650f, Push = -1.5f, LifeSteal = 0.08f, Debuff = BuffID.ShadowFlame });

		// ---------------------------------------------------------------- zones

		public static readonly ZoneSpec TidalPrison = Zone(new ZoneSpec { Element = Element.Water, Look = ZoneLook.Fog, Radius = 180f, Slow = 0.85f, Swirl = 0.3f, Debuff = Ex<Buffs.Soaked>(), StartSound = SoundID.Item21 });
		public static readonly ZoneSpec RainCloud = Zone(new ZoneSpec { Element = Element.Water, Look = ZoneLook.Cloud, Radius = 220f, HitCooldown = 0, Rain = RainDrop, RainInterval = 3, RainSpeed = 14f, StartSound = SoundID.Item66 });
		public static readonly ZoneSpec HealingSpring = Zone(new ZoneSpec { Element = Element.Water, Look = ZoneLook.Spring, Radius = 200f, HitCooldown = 0, HealPerSecond = 0.02f, StartSound = SoundID.Item4 });

		public static readonly ZoneSpec Firestorm = Zone(new ZoneSpec { Element = Element.Fire, Look = ZoneLook.Field, Radius = 220f, HitCooldown = 12, Debuff = Ex<Buffs.Scorched>(), Rain = Ember, RainInterval = 5, RainHeight = 420f, RainSpeed = 10f, RainRatio = 0.6f, StartSound = SoundID.Item74 });

		public static readonly ZoneSpec Quicksand = Zone(new ZoneSpec { Element = Element.Earth, Look = ZoneLook.Fog, Radius = 200f, HitCooldown = 20, Slow = 0.8f, Debuff = Ex<Buffs.Petrified>(), Pull = 0.2f, StartSound = SoundID.Item69 });

		public static readonly ZoneSpec Vacuum = Zone(new ZoneSpec { Element = Element.Air, Look = ZoneLook.Swirl, Radius = 320f, HitCooldown = 12, HitRadius = 0.4f, Pull = 1.2f, Swirl = 0.6f, EndBlastRadius = 200f, EndBlastRatio = 4f, StartSound = SoundID.Item34 });

		public static readonly ZoneSpec StaticField = Zone(new ZoneSpec { Element = Element.Lightning, Look = ZoneLook.Field, Radius = 240f, HitCooldown = 0, ZapInterval = 12, ZapCount = 2, Slow = 0.95f, Debuff = Ex<Buffs.Paralyzed>(), StartSound = SoundID.Item93 });

		public static readonly ZoneSpec Rift = Zone(new ZoneSpec { PullItems = true, Element = Element.Void, Look = ZoneLook.Hole, Radius = 260f, HitCooldown = 10, HitRadius = 0.35f, Pull = 0.8f, Swirl = 0.3f, FollowCursor = true, HoleSize = 0.1f, StartSound = SoundID.Item103 });
		public static readonly ZoneSpec Collapse = Zone(new ZoneSpec { PullItems = true, Element = Element.Void, Look = ZoneLook.Hole, Radius = 280f, HitCooldown = 15, HitRadius = 0.3f, Pull = 1.6f, Debuff = Ex<Buffs.Crushed>(), Swirl = 0.4f, EndBlastRadius = 220f, EndBlastRatio = 3f, HoleSize = 0.14f, StartSound = SoundID.Item103 });
		public static readonly ZoneSpec Rend = Zone(new ZoneSpec { Element = Element.Void, Look = ZoneLook.Field, Radius = 260f, HitCooldown = 30, Debuff = Weakness, DebuffTime = 600, Debuff2 = Ex<Buffs.RadiantMark>(), Debuff2Time = 600, EndBlastRadius = 200f, StartSound = SoundID.Item104 });
		public static readonly ZoneSpec GravityCrush = Zone(new ZoneSpec { Element = Element.Void, Look = ZoneLook.Pressure, Radius = 320f, HitCooldown = 15, Pull = 0.3f, DownForce = 1.2f, PullItems = true, Debuff = Ex<Buffs.Crushed>(), DebuffTime = 300, EndBlastRadius = 260f, EndBlastRatio = 2f, StartSound = SoundID.Item113 });
		public static readonly ZoneSpec BigCrunch = Zone(new ZoneSpec { PullItems = true, Element = Element.Void, Look = ZoneLook.Hole, Radius = 1000f, HitCooldown = 10, HitRadius = 0.18f, Pull = 1.4f, Debuff = Ex<Buffs.Crushed>(), Swirl = 0.6f, EndBlastRadius = 650f, EndBlastRatio = 6f, HoleSize = 0.09f, Brightness = -0.2f, StartSound = SoundID.Roar });

		public static readonly ZoneSpec Flash = Zone(new ZoneSpec { Element = Element.Light, Look = ZoneLook.Field, Radius = 320f, HitCooldown = 30, Debuff = BuffID.Confused, DebuffTime = 240, Debuff2 = Ex<Buffs.RadiantMark>(), Debuff2Time = 300, Slow = 0.9f, Brightness = 0.5f, StartSound = SoundID.Item29 });

		public static readonly ZoneSpec Terror = Zone(new ZoneSpec { Element = Element.Dark, Look = ZoneLook.Fog, Radius = 260f, HitCooldown = 20, Debuff = Ex<Buffs.Terrified>(), Debuff2 = Weakness, Debuff2Time = 300, Slow = 0.92f, Brightness = -0.1f, StartSound = SoundID.Item104 });

		// ---------------------------------------------------------------- pillars

		public static readonly PillarSpec Geyser = Pillar(new PillarSpec { Element = Element.Water, Width = 70f, Height = 380f, Launch = 16f, Debuff = Ex<Buffs.Soaked>(), Sound = SoundID.Item21 });
		public static readonly PillarSpec FlamePillar = Pillar(new PillarSpec { Element = Element.Fire, Width = 80f, Height = 460f, Launch = 10f, Debuff = Ex<Buffs.Scorched>(), Sound = SoundID.Item74 });
		public static readonly PillarSpec Updraft = Pillar(new PillarSpec { Element = Element.Air, Width = 90f, Height = 520f, Launch = 22f, Debuff = Ex<Buffs.Windswept>(), Sound = SoundID.Item34 });
		public static readonly PillarSpec HolyPillar = Pillar(new PillarSpec { Element = Element.Light, FromSky = true, Width = 80f, Height = 900f, Launch = 8f, Debuff = Ex<Buffs.RadiantMark>(), Sound = SoundID.Item29 with { Volume = 0.5f } });
		public static readonly PillarSpec IceGlacier = Pillar(new PillarSpec { Element = Element.Ice, Width = 90f, Height = 380f, Launch = 12f, Debuff = Ex<Buffs.DeepFreeze>(), DebuffTime = 90, Art = IceSpikeArt, Sound = SoundID.Item28 });
		public static readonly PillarSpec UmbralHand = Pillar(new PillarSpec { Element = Element.Dark, Spike = true, Width = 60f, Height = 150f, Launch = 10f, Debuff = BuffID.ShadowFlame, Sound = SoundID.Item103 with { Volume = 0.6f }, Art = ShadowClawArt });

		// ---------------------------------------------------------------- summons and sentries

		public static readonly MinionSpec WaterSpirit = Minion(new MinionSpec { Element = Element.Water, Look = MinionLook.Wisp, Size = 14f, Shot = Bubble, ShotSpeed = 13f, FireInterval = 30, Art = SharkronArt });

		public static readonly MinionSpec Phoenix = Minion(new MinionSpec { Element = Element.Fire, Mode = MinionMode.Dasher, Look = MinionLook.Flame, Size = 16f, DashSpeed = 20f, Debuff = Ex<Buffs.Scorched>(), Art = FireDragonArt });
		public static readonly MinionSpec Brazier = Minion(new MinionSpec { Element = Element.Fire, Mode = MinionMode.Sentry, Look = MinionLook.Totem, Size = 18f, Shot = SmallFireball, ShotSpeed = 12f, FireInterval = 40, Range = 750f });

		public static readonly MinionSpec Golem = Minion(new MinionSpec { Element = Element.Earth, Mode = MinionMode.Dasher, Look = MinionLook.Golem, Size = 18f, DashSpeed = 16f, DashInterval = 40, Art = GolemFistArt });
		public static readonly MinionSpec CrystalTurret = Minion(new MinionSpec { Element = Element.Earth, Mode = MinionMode.Sentry, Look = MinionLook.Totem, Size = 18f, Shot = CrystalShard, ShotSpeed = 18f, FireInterval = 20, Art = CrystalLeafArt });

		public static readonly MinionSpec Sylph = Minion(new MinionSpec { Element = Element.Air, Mode = MinionMode.Dasher, Look = MinionLook.Fairy, Size = 12f, DashSpeed = 24f, DashInterval = 28 });
		public static readonly MinionSpec WindChime = Minion(new MinionSpec { Element = Element.Air, Mode = MinionMode.Sentry, Look = MinionLook.Wisp, Size = 18f, Shot = AirNeedle, ShotSpeed = 16f, FireInterval = 24, ShotCount = 3, Spread = 0.4f, Art = MiniTornadoArt });

		public static readonly MinionSpec ThunderWisp = Minion(new MinionSpec { Element = Element.Lightning, Look = MinionLook.Wisp, Size = 12f, Shot = Spark, ShotSpeed = 20f, FireInterval = 25, Art = ProbeArt });
		public static readonly MinionSpec TeslaCoil = Minion(new MinionSpec { Element = Element.Lightning, Mode = MinionMode.Sentry, Look = MinionLook.Coil, Size = 16f, Zap = true, FireInterval = 18, Range = 450f, Art = NimbusArt });

		public static readonly MinionSpec VoidEye = Minion(new MinionSpec { Element = Element.Void, Look = MinionLook.Eye, Size = 14f, Shot = SmallVoid, ShotSpeed = 12f, FireInterval = 35, Art = TrueEyeArt });
		public static readonly MinionSpec VoidAnchor = Minion(new MinionSpec { Element = Element.Void, Mode = MinionMode.Sentry, Look = MinionLook.Eye, Size = 22f, Shot = SmallVoid, ShotSpeed = 12f, FireInterval = 30, Pull = 0.7f, PullRange = 380f, Art = EclipseArt });

		public static readonly MinionSpec Fairy = Minion(new MinionSpec { Element = Element.Light, Mode = MinionMode.Dasher, Look = MinionLook.Fairy, Size = 14f, DashSpeed = 26f, DashInterval = 24, Debuff = Ex<Buffs.RadiantMark>(), Art = TerraprismaArt, RainbowArt = true });
		public static readonly MinionSpec Beacon = Minion(new MinionSpec { Element = Element.Light, Mode = MinionMode.Sentry, Look = MinionLook.Coil, Size = 18f, Shot = LightDart, ShotSpeed = 14f, FireInterval = 36, ShotCount = 3, Spread = 0.5f, HealShare = 0.02f, HealInterval = 90, Art = SacredSwordArt });

		public static readonly MinionSpec Wraith = Minion(new MinionSpec { Element = Element.Dark, Mode = MinionMode.Dasher, Look = MinionLook.Eye, Size = 14f, DashSpeed = 19f, LifeSteal = 0.04f, Debuff = BuffID.ShadowFlame, Art = ReaperArt });
		public static readonly MinionSpec DarkTotem = Minion(new MinionSpec { Element = Element.Dark, Mode = MinionMode.Sentry, Look = MinionLook.Totem, Size = 18f, Shot = ShadowBolt, ShotSpeed = 14f, FireInterval = 26, Art = SkeletronHeadArt });

		// ---------------------------------------------------------------- blood

		private static int Bleed => ModContent.BuffType<Buffs.Hemorrhage>();

		public static readonly BoltSpec VampireKnife = Bolt(new BoltSpec { Element = Element.Blood, Look = BoltLook.Needle, Radius = 5f, Pierce = 2, Life = 70, LifeSteal = 0.04f, Debuff = Bleed, DebuffTime = 240, Art = VampireKnifeArt });
		public static readonly BoltSpec BloodDart = Bolt(new BoltSpec { Element = Element.Blood, Look = BoltLook.Needle, Radius = 5f, Life = 60, ArmorPenetration = 15, Debuff = Bleed, DebuffTime = 300, Art = BloodDartArt });
		public static readonly BoltSpec RubySeeker = Bolt(new BoltSpec { Element = Element.Blood, Radius = 8f, Life = 180, Homing = 0.12f, HomingRange = 700f, LifeSteal = 0.08f, BlastRadius = 60f, BlastRatio = 0.5f, Art = RubyArt });
		public static readonly BoltSpec BloodDrop = Bolt(new BoltSpec { Element = Element.Blood, Look = BoltLook.Drop, Radius = 4f, Life = 100, Debuff = Bleed, Art = NautilusTearArt });
		public static readonly BoltSpec BloodBore = Bolt(new BoltSpec { Element = Element.Blood, Radius = 10f, Pierce = -1, HitCooldown = 15, Life = 110, TileCollide = false, MineRadius = 30f, MineBudget = 100, LifeSteal = 0.02f, Debuff = Bleed });

		public static readonly ZoneSpec CrimsonRain = Zone(new ZoneSpec { Element = Element.Blood, Look = ZoneLook.Cloud, Radius = 200f, HitCooldown = 0, Rain = BloodDrop, RainInterval = 3, RainSpeed = 13f, Art = BloodCloudArt, StartSound = SoundID.Item66 });
		public static readonly ZoneSpec Exsanguinate = Zone(new ZoneSpec { Element = Element.Blood, Look = ZoneLook.Fog, Radius = 280f, HitCooldown = 20, Pull = 0.3f, LifeSteal = 0.1f, Debuff = Bleed, DebuffTime = 300, EndBlastRadius = 200f, StartSound = SoundID.NPCDeath19 });

		public static readonly PillarSpec BloodSpike = Pillar(new PillarSpec { Element = Element.Blood, Width = 50f, Height = 260f, Launch = 12f, Debuff = Bleed, Art = BloodSpikeArt, Sound = SoundID.Item17 });

		public static readonly MinionSpec Bloodlet = Minion(new MinionSpec { Element = Element.Blood, Look = MinionLook.Wisp, Size = 16f, Shot = BloodDrop, ShotSpeed = 14f, FireInterval = 20, Art = CreeperArt });
		public static readonly MinionSpec BloodAltar = Minion(new MinionSpec { Element = Element.Blood, Mode = MinionMode.Sentry, Look = MinionLook.Totem, Size = 18f, Shot = VampireKnife, ShotSpeed = 15f, FireInterval = 22, ShotCount = 3, Spread = 0.3f, Art = DreadnautilusArt });

		// ---------------------------------------------------------------- ice

		public static readonly BoltSpec IceShardBolt = Bolt(new BoltSpec { Element = Element.Ice, Look = BoltLook.Needle, Radius = 5f, Life = 80, Debuff = BuffID.Frostburn2, Slow = 0.7f, DeathSound = SoundID.Item27, Art = FrostShardArt });
		public static readonly BoltSpec IceSickle = Bolt(new BoltSpec { Element = Element.Ice, Radius = 12f, Pierce = 4, Life = 90, Drag = 0.985f, Debuff = BuffID.Frostburn2, Art = IceSickleArt });
		public static readonly BoltSpec FrostWave = Bolt(new BoltSpec { Element = Element.Ice, Radius = 20f, Pierce = -1, HitCooldown = 20, Life = 70, TileCollide = false, Debuff = BuffID.Frostburn2, Slow = 0.4f, Art = FrostWaveArt });
		public static readonly BoltSpec IceSpear = Bolt(new BoltSpec { Element = Element.Ice, Radius = 8f, Pierce = -1, HitCooldown = 15, Life = 100, TileCollide = false, MineRadius = 24f, MineBudget = 90, Debuff = BuffID.Frostburn2, Art = IceSpearArt });
		public static readonly BoltSpec Snowflake = Bolt(new BoltSpec { Element = Element.Ice, Radius = 5f, Life = 100, Debuff = BuffID.Frostburn2, DebuffTime = 120, Slow = 0.8f, Art = SnowflakeArt });

		public static readonly BeamSpec FrostBeam = Beam(new BeamSpec { Element = Element.Ice, Width = 24f, Push = 0.5f, Debuff = BuffID.Frostburn2 });

		public static readonly ZoneSpec Blizzard = Zone(new ZoneSpec { Element = Element.Ice, Look = ZoneLook.Fog, Radius = 240f, HitCooldown = 20, Slow = 0.88f, Debuff = BuffID.Frostburn2, Rain = Snowflake, RainInterval = 3, RainHeight = 380f, RainSpeed = 9f, RainRatio = 0.6f, StartSound = SoundID.Item66 });
		public static readonly ZoneSpec FlashFreeze = Zone(new ZoneSpec { Element = Element.Ice, Look = ZoneLook.Field, Radius = 220f, HitCooldown = 30, Debuff = ModContent.BuffType<Buffs.DeepFreeze>(), DebuffTime = 150, Debuff2 = BuffID.Frostburn2, Debuff2Time = 300, Brightness = 0.2f, StartSound = SoundID.Item30 });

		public static readonly PillarSpec IceSpikePillar = Pillar(new PillarSpec { Element = Element.Ice, Width = 60f, Height = 230f, Launch = 10f, Debuff = BuffID.Frostburn2, Art = IceSpikeArt, Sound = SoundID.Item28 });

		public static readonly MinionSpec FrostSprite = Minion(new MinionSpec { Element = Element.Ice, Look = MinionLook.Wisp, Size = 14f, Shot = IceShardBolt, ShotSpeed = 16f, FireInterval = 28, Art = IceQueenArt });
		public static readonly MinionSpec IceTower = Minion(new MinionSpec { Element = Element.Ice, Mode = MinionMode.Sentry, Look = MinionLook.Coil, Size = 20f, Shot = IceSickle, ShotSpeed = 12f, FireInterval = 40, ShotCount = 2, Spread = 0.4f, Art = EverscreamArt });
	}
}
