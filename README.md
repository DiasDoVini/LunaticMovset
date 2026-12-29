**English** | [Português (Brasil)](README.pt-BR.md)

# Lunatic Cultist Movset

A [tModLoader](https://github.com/tModLoader/tModLoader) (Terraria) mod that lets the player transform into the Lunatic Cultist and fight with a moveset inspired by the boss's attacks. The mod also brings elemental forms (mages and cultists) with their own spell kits.

- Author: DiasDoVini
- Version: 0.1 (`build.txt`)
- Side: client and server (`side = Both`)
- Languages: English (`en-US`, the default) and Brazilian Portuguese (`pt-BR`), following the game language (see [Language](#language))

## Features

### Lunatic Cultist form

With the Cultist Mask equipped (or left in the inventory), the F key assumes or leaves the form. According to the item tooltip:

- Free flight with the directional keys, teleport to the cursor (double tap sideways), high-speed dash with Shift.
- Attacks: energy sphere (chargeable), ghostly beam, green orb that raises a pillar of light.
- Variations with Ctrl (corrupted sphere, clones, dragon), Shift (energy rain, selected planet, stellar seal) and Alt (barrier, renewal, fury).
- G key: Time Control wheel (time, weather, events and summoning of vanilla bosses).
- R key: Supernova, the cultist's ultimate (60 s cooldown after the explosion), with variations such as star.

### Elemental forms

- Elemental form masks: Water, Fire, Earth, Air, Lightning, Void, Light, Darkness, Blood and Ice, plus the Solar, Nebula, Stardust, Vortex and Null forms (`Content/Elements`).
- Each element has a spell kit (`Content/Elements/Kits`) with its own procedural projectiles.
- Spell tomes (`SpellTome`) and glyphs; the Null form uses a grimoire (inventory interface) where one tome can be placed on each key.
- `OmniMaguus` item that gathers form cycles (F assumes the form, Q switches).
- Time stop effect (`TimeStop`).

### Utility items

- Sanctuary Seal: raises a sanctuary with one chest per form, containing the corresponding mask and tomes.
- Cosmic Dye (night sky look), Lunar Cult Box and Tome Box (test items), Stellar Hourglass (test item that removes the ultimates' cooldowns).

### Visual effects

Compiled shaders (`Assets/Effects/*.fxc`: `CosmicRobe`, `GravitationalLens`, `SpellDistortion`) and procedural generation of textures and effects (`Common/`). Spell sprites and the pillar skies are read from the game's own files at runtime (`Terraria/Images/...`); no Terraria textures are shipped with the mod.

## Stack

- C# / .NET 8 (`net8.0`)
- tModLoader (Terraria API and XNA/FNA)
- Localization in `.hjson` files

## Folder structure

```
LunaticMovset.cs        Mod class (network packets: time control and boss summoning)
LunaticMovset.csproj    .NET project (imports tMLMod.targets from tModLoader)
build.txt               Mod metadata
description.txt         Description shown in tModLoader (English; Portuguese in description.pt-BR.txt)
Common/                 Shared systems: time control, sanctuary, boss summoning,
                        black holes/lenses, procedural textures and effects, cosmic palette
Content/
  Buffs/                Lunatic form buffs
  Items/                Cultist Mask, seal, dye, boxes, hourglass
  Players/              Drawing layers and ModPlayer of the lunatic form
  Projectiles/          Cultist moveset projectiles
  Elements/             Elemental forms: kits, masks, projectiles, buffs, grimoire UI
Assets/Effects/         Compiled shaders (.fxc)
Localization/           en-US and pt-BR translations
BOSS-ART.md             Which vanilla bosses each form uses as an art reference
```

## Prerequisites

- tModLoader installed (Steam version) with the mod development tools.
- .NET 8 SDK.
- `LunaticMovset.csproj` imports `tMLMod.targets` from `<Program Files (x86)>\Steam\steamapps\common\tModLoader\`. If tModLoader is somewhere else, pass `-p:TModLoaderPath="<folder>"` (or set the `TModLoaderPath` environment variable).

## Build and installation

1. Clone the repository inside tModLoader's `ModSources` folder (or point it to the repository).
2. In tModLoader, open **Workshop > Develop Mods** and use **Build + Reload** on "Lunatic Cultist Movset".
3. Enable the mod in **Mods** and enter a world.

## Language

English (`en-US`) is the default and fallback language. Portuguese (`pt-BR`) is used automatically when the game language is set to Português (Brasil). To switch, change the language in the Terraria main menu (**Settings > Language**). All text, including chat messages and combat text, comes from `Localization/*.hjson`.

## Usage

1. Get the Cultist Mask (there is a provisional test recipe: Wooden Sword at a Work Bench) or use the Lunar Cult Box, which contains one of each item.
2. Press F to assume the form and check the mask's tooltip for the full list of controls.
3. Use the Sanctuary Seal on empty terrain to obtain the masks and tomes of the other forms. Warning: it razes whatever is at the location.

## License

The repository has no license file.
