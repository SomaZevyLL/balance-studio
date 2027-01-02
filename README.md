# Balance Studio v1.4.0

**Requires LocalExile v0.10.0-beta or Source, main** · Verified on [`1040d0c95e`](https://github.com/LocalExile/LocalExile/commit/1040d0c95e018712c85301983a71c07d910dc4a4) · PoE 3.29.3c / 3.29.3d · [SomaZevyLL on GitHub](https://github.com/SomaZevyLL/balance-studio)

## What Is Balance Studio? (Read First)

Balance Studio is a web control panel for your LocalExile server. You can share a vanilla league's ladder with friends or change just one rule, like increasing campaign XP while keeping loot exactly as it is.

**Zero Changes Out of the Box (100% Vanilla Start)**

**Installing and enabling Balance Studio on a fresh server changes nothing about gameplay.** All gameplay switches start **OFF**, multipliers are **1×**, bonus chances are **0%** and the panel shows **0 active edits**. The game stays vanilla until you enable a feature and click **Save**. Opening the panel or viewing the ladder changes no rules.

Upgrading an existing installation keeps your saved settings in `data/mods/`. See [Safe Uninstall](#safe-uninstall--before-disabling) for the automatic Idol database migration.

**Everything Is Configurable Live in Your Browser**

- **Admin panel · [http://localhost:7075](http://localhost:7075/)** — Press `Ctrl+K` to find a setting. Most changes take effect as soon as you save. Use presets and league profiles to reuse settings, or roll back a change in revision history.
- **Optional player portal · [http://localhost:7076](http://localhost:7076/)** — Friends can read server rules, compare builds on the ladder, export to Path of Building (PoB), inspect trees and follow the drop feed. The portal is read-only.

**100% Server-Side (No LECE / No Client Mods Required)**

Everything runs on the LocalExile server. Players need no client DLLs or patches. Switch between **English / Russian** in the upper right and choose from **8 themes** with in-game sprites.

## Quick Start

1. **Install.** In Waypoint, open **Mods → Browse → Balance Studio**. For a manual install, extract `balance-studio-1.4.0-manual.zip` into an empty `Mods/Binaries/balance-studio/`. Check that `mod.json` and `Server/` sit directly inside that folder. Keep **Game** and **Cosmetics** enabled.
2. **Enable in your league (required!).** Stop server → Leagues → Refresh → enable Balance Studio in your league → Save → Start server. **[http://localhost:7075](http://localhost:7075/) will not open until you enable the mod in your league.**
3. **Choose your first change.** Open **[http://localhost:7075](http://localhost:7075/)** on the server computer, pick a section or press `Ctrl+K`, turn on only what you want and click **Save**.

## Short FAQ

**Does enabling the mod change my game right away?**

No. A fresh install stays 100% vanilla until you enable and save specific options.

**Why don't in-game passive and Atlas tooltips update when I edit trees?**

The server applies saved tree values immediately. The client still displays its original text. Check the exact live values for character, Atlas and Breach trees in the [editor](http://localhost:7075/#balance/trees) or the [player portal](http://localhost:7076/).

**Is it safe for co-op or LAN play?**

Yes. Both ports are local by default. Keep the admin panel (`:7075`) private. If you enable external listening, restrict `:7075` to the host and share only the server's LAN address on `:7076`. The portal serves public data only and blocks edits, admin tools and private data.

**Does it conflict with other mods?**

Open [Server → Mod Compatibility](http://localhost:7075/#server/compatibility). It checks for 30+ popular mods, automatically pauses overlapping features where supported and flags conflicts that need your attention. For example, Balance Studio steps aside when `fastcampaign` handles campaign speed.

## Feature Overview

These links open the **12 admin sections** on the server computer using the default port.

| Section | What you can do |
| --- | --- |
| [**Balance**](http://localhost:7075/#balance) | Compare gem stats before and after edits, set drop sources for 38 Awakened gems, tune uniques, Foulborn and Vestigial variants, and open the global T0–T5 unique pool (AnyUniqueAnywhere). Edit character, Atlas and Breach trees and preview Timeless Jewels. |
| [**Combat**](http://localhost:7075/#combat) | Adjust defences, critical strikes, ailments, curses, recovery, charges, flasks, AutoFlask, skills, minions and party scaling. Tune trigger and retaliation cooldowns or test server formulas with calculators. |
| [**Difficulty**](http://localhost:7075/#difficulty) | Scale monsters by area level, change league encounters and set separate rules for act bosses, Pinnacle bosses and their Uber versions. |
| [**Loot**](http://localhost:7075/#loot) | Compare weights with `world.db`, set boss pity rules and tune Blight chests, Legacy Boss Drops, 3.30-style Rarity & Roll Bias, Ascendant Jewels, Empowered Gems, Jackpot and Symbiotic Pairs. Simulate drops, build filters and target areas or divination cards. |
| [**Crafting**](http://localhost:7075/#crafting) | Adjust Vaal outcomes, Synthesis, sockets, currency rules, map orbs, affix pools and the bench. Restore Classic Harvest 3.11, reroll a compatible support with Skill Coins or try the simulator and 3.18 Recombinator preview. |
| [**Economy**](http://localhost:7075/#economy) | Set odds for Chance and Ancient Orbs, keys, Stacked Decks and Valdo's Puzzle Boxes. Configure Faustus and SSF recipes, track finds and trade listings, and publish exchange rates. |
| [**Leagues**](http://localhost:7075/#leagues) | Tune map mechanics, Kirac, Simulacrum, Sanctum, Deepwater and shrines. Set Settlers Shipping drops, the Mercenary exile duel and level gate, or use Sentinel Empower on a monster group. |
| [**Content**](http://localhost:7075/#content) | Enable Atlas Idols, Affliction charms and Wildwood classes, Cadiro and Fated uniques, Mirage, Labyrinth Orbs, tattoos and Paragon levels 101–120. |
| [**QoL**](http://localhost:7075/#qol) | Speed up or skip the campaign. Adjust Tree Point Multipliers with lockout protection. Set the 7-mod Headhunter filter, Character Size Cap, Full Map Reveal, Monster/Loot Radar, Gold Pickup Radius and Safe Auto-Open. Manage gem levelling, Namesmith, Stash Affinities and QoL commands. |
| [**Cosmetics**](http://localhost:7075/#cosmetics) | Set cosmetic drop sources, track your collection, manage pet auto-loot and save, preview or share looks with the Cosmetic Outfits Manager. |
| [**Players**](http://localhost:7075/#players) | Browse ladder snapshots, builds, PoB exports, challenges, milestones and character stats. Review the drop feed and Death Recap Pro, or compare estimated damage in the Spectre Library & DPS Inspector. |
| [**Server**](http://localhost:7075/#server) | Manage access, command permissions, chat, the portal, stash tabs, scheduled backups, revisions and mod compatibility. Use the console and Item Builder, preview and restore Offline Save States with anti-duplication checks or test in the Isolated Admin Sandbox with a separate account and league. |

Old bookmarks still work. For example, `#difficulty/guard` opens `#combat/guard`, `#idols/seeds` opens `#balance/trees/seeds` and `#access/backups` opens `#server/backups`. Copy patch notes for Discord or export them as Markdown or HTML.

**[Read-only player portal · :7076](http://localhost:7076/)** — Start in **Overview**, check **Finds** and the **Ladder**, read **Rules** and patch notes, or explore **Mirage** and **Uniques**. Open **More** for achievements, guides and build checks, cosmetics and pets, loot filters, the Labyrinth, trees and death recaps.

**Ports and access.** In Waypoint, the options defined in `settings.json` let you change **Web editor port** (default `7075`) or turn off **Web editor** to stop both interfaces. Use **Server → Access → Portal** to change or disable only the guest port. Offline Save States require local admin access on `:7075`.

## In-Game Chat Commands

Each command depends on its feature and your access permissions. Some status commands work while a feature is off. Angle brackets mark values you supply, square brackets mark optional arguments and `|` separates alternatives.

### Characters and rewards

- **Progress** — `/bs_stats [character]`, `/recap`, `/paragon`, `/bs_uniques` and `/challenges` show your stats, last death, levels, collection and goals.
- **Rewards** — `/claim` collects challenge and milestone rewards. `/bs_claim` collects one queued Item Builder item.
- **Campaign** — Check `/skipcampaign status` before using `/skipcampaign apply` or `/skipcampaign ascend <class>`.
- **Refunds** — `/bs_respec` and `/bs_respec_atlas` grant missing refund points for your character and active Atlas tree.
- **Equipment** — `/idols` checks the Atlas panel. `/idols rescue` handles legacy row `89` only. `/bs_unequip_ring3` removes the third ring.

### Inventory, crafting and automation

- **Stash and maps** — `/bs_deposit`, `/bs_sort`, `/bs_id`, `/bs_maps_upgrade` and `/bs_portal` handle deposits, sorting, identification, map upgrades and portals. Use `/bs_loot magnet|merge` for ground loot and `/killcounter on|off` for map kills.
- **Flasks and gems** — `/bs_autoflask [on|off]`, `/bs_autolevel [status|on|off|pause|resume]`, `/bs_gemcap list|pause|resume|reset` and `/bs_gemcap <name|#> <1-30|stop|off>`. `/bs_gemlock` is an alias for `/bs_gemcap`.
- **Cursor item** — `/bs_score` compares gear, `/synth_reroll` rerolls Synthesis implicits, `/bs_reroll_imbue [red|green|blue]` uses a Skill Coin on an active gem and `/rename <name>|clear|random` changes an item's name.
- **Harvest** — Start with `/harvest help` or `/harvest status`. Check `/harvest preview <recipe>` before crafting with `/harvest <recipe>`.

### Encounters and appearance

- **Affliction** — `/bs_affliction` (alias `/afflictionrelics`) and `/wildwood primalist|warden|warlock|remove`.
- **Mirage, Mercenaries and Sentinel** — `/bs_mirage status|wish <n>|enter|leave`, `/bs_merc status`, `/bs_merc exile [replace <0-6>]`, `/bs_merc confirm` and `/bs_sentinel`.
- **Spectres** — `/spectres list|search|favorites|import|info` and `/spectres favorite|remove|place <#>`.
- **Collection** — `/model <0-6|class|default|reset>`, `/pet help`, `/pet status`, `/cosmetics summary|sources|owned|missing` and `/cosmetics where <name>`.
- **Outfits** — `/outfit list|link`, `/outfit save|preview|wear|export|delete <name>` and `/outfit import <name> <code>`.

### Host and admin tools

- **Server info** — `/bs_url`, `/bs_admins`, `/bs_loot_info`, `/bs_gamba_info` and `/bs_cosmetics`.
- **Campaign and QoL** — `/bs_fast [status|on|off]`, `/bs_fast_xp <1-100>`, `/bs_fast_speed <0-300>`, `/recipes_unlock [all]`, `/auto_doors [on|off]`, `/shroud_walker [on|off]` and `/bs_hhfilter [<mod|all> on|off]`.
- **Test drops and encounters** — `/bs_gem <name> [level] [quality]`, `/bs_unique <name>`, `/bs_idol <name or size>`, `/bs_idol_rescale`, `/bs_lab_orb [1-9]`, `/bs_fated [name]`, `/bs_cadiro`, `/bs_exciting [next <effect>]` and `/bs_mirage spawn`.
- **Account changes** — `/bs_give_tab <account> <type> [count] [league]`, `/cosmetics give|unlock|lock <name or all>` and `/cosmetics reset [account]`.
- **Progress resets** — Back up saves before using `/waypoints_reset <1-10>` or `/quests_reset <0-10>`.

## Safe Uninstall / Before Disabling

**On startup with Balance Studio enabled, LocalExile automatically applies `sql/updates/world/2026_11_18_192952_idol_uniques.sql` to `data/world.db`, even when the Idol System is OFF.** It adds 41 unique Idols marked `encounter_only`, keeping them out of normal drops. **Removing the mod folder does not undo this migration.**

1. Stop the server and back up the entire `data/` directory. Restart with Balance Studio still enabled for the next steps.
2. Disable progression, Paragon and extra point bonuses in the panel. Save and check each affected character's point totals. Refund excess allocations if the lockout check blocks a change. Items already granted and quests completed via Skip Campaign may persist.
3. While the Idol System is available, check every character's Atlas panel with `/idols`. Move all Idols from inventory row `62` into the regular inventory or stash.
4. Make room in each inventory. Collect pending Item Builder items with `/bs_claim` and challenge rewards with `/claim`. Repeat until the queues are empty.
5. Stop the server, disable Balance Studio in every league that uses it, save and restart. Check your characters before removing the mod folder. Keep the backup.
