# Installation, Controls & Core Rules

<WikiInfobox
  title="Yanyun Journal Mod"
  subtitle="v0.14.2 · DrunkenTwinForms"
  :rows="[
    { label: 'Internal ID', value: '<code>DrunkenTwinForms</code>' },
    { label: 'Baseline', value: 'Terraria 1.4.4.9 / tModLoader 2026.10.3.1' },
    { label: 'Author', slot: 'author' },
    { label: 'Scope', value: '12 Schools · 23 Weapons · 5 Wardens' },
    { label: 'Languages', value: 'English / 简体中文' }
  ]"
>
  <template #author><WikiAuthor /></template>
</WikiInfobox>

Welcome to **Yanyun Journal Mod (`v0.14.2`)**. This page covers installation, default keybinds, world progression tiers, and shared combat rules.

<div class="yy-clearfix"></div>

## Installation

### Steam Workshop (Recommended)
Subscribe on the [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3847858159), open **Workshop → Manage Mods** in tModLoader, enable **Yanyun Journal Mod**, and reload mods.

### Manual `.tmod` Install
1. Open tModLoader and go to **Workshop → Manage Mods → Open Mods Folder**.
2. Place `DrunkenTwinForms.tmod` into that folder.
3. Enable **Yanyun Journal Mod** and reload.

::: tip Multiplayer
The host and all joining players must run the exact same mod version.
:::

## Default Keybinds

All mod hotkeys can be rebound under **Settings → Controls → Mod Controls**.

| Default Key | Action |
| --- | --- |
| **Left Click** | Basic attack (hold to charge on [Nameless Sword](/en/weapons/classic-schools#nameless-sword) / [Nameless Spear](/en/weapons/classic-schools#nameless-spear)) |
| **X** | **Martial Skill** |
| **C** | **Special Skill** ([Zun](/en/weapons/classic-schools#zun) weapons drink automatically; Nameless Sword auto-charges a quick wave) |
| **V** | **Parry / Deflect** — briefly reduces the next incoming hit; tap against red [warden](/en/bosses/wardens) cues for a perfect parry |
| **Right Click** | Follow-up / stance switch ([Yu Fan](/en/weapons/classic-schools#yu-fan) pursuit, [Yi Fan](/en/weapons/classic-schools#yi-fan) / [Yi Drum](/en/weapons/classic-schools#yi-drum) follow-ups, [Mooncleaver Spear](/en/weapons/paired-schools#thunder) stance swap) |
| **G** | **[Wind Sense](/en/systems/inner-ways-and-wind-sense#wind-sense)** pulse |
| **U** | Cast active **[Combat Mystic](/en/systems/mystics-and-medicine#combat-mystics)** |
| **I** | Cycle **Combat Mystic** slot (**Shift + I** near a lit [Boundary Stone](/en/bosses/wardens#boundary-stones) swaps the skill in the current slot) |
| **Hold L** | Open **[Exploration Mystic](/en/systems/mystics-and-medicine#exploration-mystics) Wheel** (Wind Sense, Star Grasp, Taiji) |
| **K** | Cast selected **Exploration Mystic** |
| **Z** | **Swallow Step** air dash (requires [Swallowstep Pendant](/en/systems/accessories) or higher) |
| **F6** | Singleplayer only: spawns all 23 weapons, 1 [Jianghu Journal](/en/weapons/#jianghu-journal), and 1 [Thousand Jin Charm](/en/systems/accessories) at your feet |

## World Progression Tiers (Stages 0–8)

| Stage | Name | Unlock Condition | Key Unlocks |
| --- | --- | --- | --- |
| 0 | Starter | Initial world | [Jianghu Journal](/en/weapons/#jianghu-journal), starter weapons, [Wind Sense](/en/systems/inner-ways-and-wind-sense#wind-sense) Rank 1, 2 [Inner Way](/en/systems/inner-ways-and-wind-sense#inner-ways) slots (cap 1) |
| 1 | Evil Boss | <VanillaLink en page="Eater_of_Worlds">Eater of Worlds</VanillaLink> or <VanillaLink en page="Brain_of_Cthulhu">Brain of Cthulhu</VanillaLink> | Wind Sense Rank 2, Inner Way cap 2, [Juyuan Draught](/en/systems/mystics-and-medicine#jingyuan-permanent-draughts), [Taiji](/en/systems/mystics-and-medicine#exploration-mystics), [Toad Leap](/en/systems/mystics-and-medicine#combat-mystics) |
| 2 | **Dungeon** | <VanillaLink en page="Skeletron" /> | Dungeon weapon tier, 3 Inner Way slots (cap 3), **[Shaleblade](/en/bosses/wardens#_2-shaleblade-rampart-warden-dungeon-sandy-wasteland)**, [Star Grasp](/en/systems/mystics-and-medicine#exploration-mystics) |
| 3 | **Hardmode** | <VanillaLink en page="Wall_of_Flesh">Wall of Flesh</VanillaLink> (<VanillaLink en page="Hardmode" />) | [Tuning](/en/weapons/#weapon-tuning-nine-realms) Slot 1, Combat Mystic Slot 2, [Ningshen Draught](/en/systems/mystics-and-medicine#jingyuan-permanent-draughts), Wind Sense Rank 3 |
| 4 | First Mech | Any <VanillaLink en page="Mechanical_bosses">Mechanical Boss</VanillaLink> | <VanillaLink en page="Mythril_Anvil">Mythril/Orichalcum Anvil</VanillaLink> forging, **[Rime Arbiter](/en/bosses/wardens#_3-rime-arbiter-·-cen-bai-snow-night-forest)**, [Drunken Moon](/en/systems/mystics-and-medicine#combat-mystics) |
| 5 | Three Mechs | All three <VanillaLink en page="Mechanical_bosses">Mechanical Bosses</VanillaLink> | 4 Inner Way slots (cap 5) |
| 6 | **Plantera** | <VanillaLink en page="Plantera" /> | Plantera weapon tier, Tuning Slot 2, Wind Sense Rank 4, **[Shaleveil Warden](/en/bosses/wardens#_4-shaleveil-warden-desert-outside-jungle-temple)** |
| 7 | Golem | <VanillaLink en page="Golem" /> | Inner Way cap 6, [Lion's Roar](/en/systems/mystics-and-medicine#combat-mystics) / [Golden Body](/en/systems/mystics-and-medicine#combat-mystics) Rank 2 |
| 8 | Moon Lord | <VanillaLink en page="Moon_Lord">Moon Lord</VanillaLink> | **[Breakwater Helmsmith](/en/bosses/wardens#_5-breakwater-helmsmith-ocean-beach)**, Tidefire Tuning Cache, [Qiankun Golden Box](/en/systems/mystics-and-medicine#medicine-boxes) |

## Shared Combat Rules

- **Party Effects**: Heals, shields, and team buffs apply only to yourself and living players in the **same colored team**.
- **Zun Drinking Window**: Landing [Zun Knuckles'](/en/weapons/classic-schools#zun-knuckles) shoulder charge or [Zun Twin Blades'](/en/weapons/classic-schools#zun-twin-blades) X opens a ~3.8-second empowered C window that carries across Zun weapons.
- **Shared Umbrella Slot**: [Dust Umbrella](/en/weapons/classic-schools#dust-umbrella), [Lin Umbrella](/en/weapons/classic-schools#lin-umbrella), and [Yu Umbrella](/en/weapons/classic-schools#yu-umbrella) share 1 deployed umbrella slot per player.
- **Vulnerability**: Stagger and Airborne boost projectile damage by **15%**, and Combo Boost increases it by **20%** (including vanilla <VanillaLink en page="Bows">bows</VanillaLink>, <VanillaLink en page="Guns">guns</VanillaLink>, and magic projectiles). Plantera-tier Stagger boosts all damage by **15%**. Only the highest multiplier applies per hit.

<WikiNavbox lang="en" />
