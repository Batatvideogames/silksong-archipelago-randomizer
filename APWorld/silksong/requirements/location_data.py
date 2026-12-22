from __future__ import annotations
from ..locations import CARDINIUS_CYLINDER_ITEM_BY_TURN_IN_LOCATION, SCROUNGE_RELIC_ITEM_BY_TURN_IN_LOCATION, canonicalize_location_name
from ..lore_tablets import LORE_TABLET_SOURCES
from ..minor_caches import ACTIVE_MINOR_CACHE_LOCATION_NAMES, MINOR_CACHE_SOURCE
from ..minor_pickups import ACTIVE_MINOR_PICKUP_LOCATION_NAMES, MINOR_PICKUP_SOURCE
from ..room_graph_logic import room_node_name
from typing import Mapping
from .coverage import (
    LOGIC_PASS_A_LOCATIONS,
    PLAYTEST_LOCATIONS,
    PROGRESSION_SAFE_CENSUS_LOCATIONS,
    TEMPORARILY_UNVERIFIED_KEY_OR_QUEST_LOCATIONS,
    VERIFIED_MINOR_PICKUP_LOCATIONS,
)
from .items import (
    ARCHITECTS_KEY_ITEM,
    BROODFEAST_SEARED_TOOL_ITEMS,
    BROODFEAST_SHREDDED_TOOL_ITEMS,
    BROODFEAST_SKEWERED_TOOL_ITEMS,
    CRAFTMETAL_ITEM,
    CRAW_SUMMONS_ITEM,
    FLEA_ITEMS,
    KEY_OF_APOSTATE_ITEM,
    PALE_OIL_ITEM,
    PROGRESSIVE_NEEDLE_UPGRADE_ITEM,
    RITE_OF_REBIRTH_EVENT,
    SHELLWOOD_LONGPIN_MOVEMENT_ITEMS,
    SIMPLE_KEY_GREEN_PRINCE,
    SIMPLE_KEY_ROSARY_BANK,
    SURGEONS_KEY_ITEM,
    SWIFT_STEP_ITEM,
    SWIFT_STEP_OR_SPRINT_ITEMS,
    USABLE_CINDRIL_LOADOUT_REQUIREMENT,
    USABLE_MAGMA_BELL_REQUIREMENT,
    USABLE_NEEDLE_PHIAL_REQUIREMENT,
    USABLE_SCUTTLEBRACE_REQUIREMENT,
)
from .paths import (
    ACT_TWO_GOAL_EVENT,
    FINAL_GOAL_EVENT,
    MAX_FLEA_HUNT_GOAL_COUNT,
    _volatile_flintbeetle_act_one_requirement,
    grindle_access,
)
from .types import (
    LocationRequirement,
    area,
    item_count,
    req,
)

MINOR_PICKUP_AREA_BY_SCENE: Mapping[str, tuple[int, str]] = {
    'ant_04_left': (1, "Hunter's March - Trap"),
    'aqueduct_01': (2, 'Putrified Ducts - Bellway'),
    'aqueduct_05_festival': (2, 'Putrified Ducts - Fleatopia'),
    'arborium_11': (2, 'Outlying Citadel - Memorium'),
    'bone_10': (1, 'The Marrow - Toll'),
    'bone_east_04b': (1, 'Deep Docks - Toll'),
    'bone_east_14': (1, "Far Fields - Pilgrim's Rest"),
    'bone_east_24': (3, 'Far Fields - Sprintmaster'),
    'cog_07': (3, 'Outlying Citadel - Lower Cogwork Core'),
    'cog_10': (2, 'Outlying Citadel - Cogwork Core'),
    'coral_03': (1, 'Blasted Steps - Toll'),
    'coral_36': (1, 'Blasted Steps - Bellway'),
    'crawl_02': (1, 'Wormways Middle'),
    'dock_02': (1, 'Deep Docks - Toll'),
    'dock_11': (3, 'Deep Docks - Diving Bell'),
    'dust_01': (1, "Sinner's Road - Broken Toll"),
    'dust_06': (1, "Sinner's Road - Styx"),
    'greymoor_05': (1, 'Greymoor - Halfway House'),
    'greymoor_12': (1, 'Greymoor - Wisp Thicket'),
    'greymoor_15': (1, 'Greymoor - Halfway House'),
    'greymoor_15b': (1, 'Greymoor - Halfway House'),
    'hang_06_bank': (2, 'Outlying Citadel - High Halls Ventrica'),
    'hang_16': (2, 'Outlying Citadel - High Halls Ventrica'),
    'library_02': (2, 'Outlying Citadel - Library'),
    'library_09': (2, 'Choral Chambers - Songclave'),
    'library_12': (2, 'Outlying Citadel - Library'),
    'mosstown_02': (1, 'The Marrow - Mosshome Gate'),
    'room_forge': (1, 'Deep Docks - Forge'),
    'shadow_02': (1, 'Bilewater - Bellway'),
    'shellwood_01': (1, 'Shellwood - Overgrown West'),
    'shellwood_01b': (1, 'Shellwood - Overgrown West'),
    'shellwood_13': (1, 'Shellwood - Greyroot'),
    'shellwood_25': (1, 'Shellwood - Central Toll'),
    'slab_02': (2, 'The Slab - Capture Event'),
    'slab_04': (2, 'The Slab - Capture Event'),
    'slab_18': (2, 'The Slab - Bellway'),
    'song_04': (2, 'Choral Chambers - Grand Bellway'),
    'song_07': (2, 'Choral Chambers - Below Dining'),
    'song_09': (2, 'Choral Chambers - First Shrine'),
    'tut_01': (1, 'Mosslands - Moss Grotto'),
    'under_03': (2, 'Underworks - Broken Elevator'),
    'under_07c': (2, 'Underworks - Confession Toll'),
    'under_12': (2, 'Underworks - Twelfth Architect'),
    'under_17': (2, "Underworks - Architect's Shop"),
    'under_18': (2, 'Underworks - Whiteward'),
    'wisp_02': (1, 'Greymoor - Wisp Thicket'),
    'wisp_03': (1, 'Greymoor - Wisp Thicket'),
}


def _minor_pickup_requirement(location_name: str) -> LocationRequirement:
    _source_location_name, scene_name = next(
        (source_name, scene_name)
        for source_name, scene_name, _asset, _x, _y
        in MINOR_PICKUP_SOURCE
        if canonicalize_location_name(source_name) == location_name
    )
    if scene_name == 'tut_01':
        return area(1, 'Mosslands - Moss Grotto', crest=False)
    if scene_name == 'slab_22':
        return req(
            'Act: 2',
            room_node_name("the-slab/slab-chilly-top#left-mid"),
            'Ancestral Art: Cling Grip',
            'Swift Step',
            act='Act 2',
        )
    act_number, path_name = MINOR_PICKUP_AREA_BY_SCENE[scene_name]
    if scene_name == 'dock_11':
        return area(
            act_number,
            path_name,
            'Ancestral Art: Clawline',
        )
    if scene_name == 'cog_07':
        return area(
            act_number,
            path_name,
            'Ancestral Art: Silk Soar',
        )
    if scene_name == 'cog_10':
        return area(
            act_number,
            path_name,
            'Ability: Faydown Cloak',
        )
    if scene_name == 'hang_06_bank':
        return area(
            act_number,
            path_name,
            SIMPLE_KEY_ROSARY_BANK,
        )
    return area(act_number, path_name)


# Only area access is mapped here, so these caches stay filler/trap-only
MINOR_CACHE_AREA_BY_MAP_REGION: Mapping[str, tuple[int, str]] = {
    'Tut': (1, 'Mosslands - Moss Grotto'),
    'Moss_Cave': (1, 'Mosslands - Moss Grotto'),
    'Mosstown': (1, 'The Marrow - Mosshome Gate'),
    'Bonetown': (1, 'Mosslands - Bone Bottom'),
    'Bone': (1, 'The Marrow - Toll'),
    'Ant': (1, "Hunter's March - Trap"),
    'Dock': (1, 'Deep Docks - Toll'),
    'Wilds': (1, 'Far Fields - Bellway'),
    'Greymoor': (1, 'Greymoor - Halfway House'),
    'Shellwood': (1, 'Shellwood - Overgrown West'),
    'Wisp': (1, 'Greymoor - Wisp Thicket'),
    'Dust': (1, "Sinner's Road - Broken Toll"),
    'Blasted_Steps': (1, 'Blasted Steps - Bellway'),
    'Coral_Caves': (1, 'Sands of Karak - Sands of Karak'),
    'Swamp': (1, 'Bilewater - Bellway'),
    'Belltown': (1, 'Bellhart - Bellhart'),
    'Song_Gate': (2, 'Grand Gate'),
    'Under': (2, 'Underworks - Broken Elevator'),
    'Ward': (2, 'Underworks - Whiteward'),
    'Song': (2, 'Choral Chambers - Grand Bellway'),
    'Library': (2, 'Outlying Citadel - Library'),
    'Hang': (2, 'Outlying Citadel - High Halls Ventrica'),
    'Arborium': (2, 'Outlying Citadel - Memorium'),
    'Aqueduct': (2, 'Putrified Ducts - Bellway'),
    'Slab': (2, 'The Slab - Capture Event'),
    'Peak': (2, 'Mount Fay - Shakra'),
    'Cradle': (2, 'The Cradle - Terminus'),
    'Abyss': (3, 'Abyss - Void Tendrils'),
}


def _minor_cache_requirement(location_name: str) -> LocationRequirement:
    source = next(
        source
        for source in MINOR_CACHE_SOURCE
        if canonicalize_location_name(source[0]) == location_name
    )
    source_location_name = source[0]
    map_region = source[9]
    scene_name = source[2].casefold()
    if scene_name == 'bone_east_14':
        return area(1, "Far Fields - Pilgrim's Rest")
    if scene_name == 'bone_east_24':
        return area(3, 'Far Fields - Sprintmaster')
    if source_location_name in {
        'Deep Docks - ouch my feet shell shard',
        'Deep Docks - floor is lava shell shard',
        'Deep Docks - ever heard of Firewalking? shell shard',
    }:
        return area(
            1,
            'Deep Docks - Lower',
            USABLE_MAGMA_BELL_REQUIREMENT,
            crest=False,
        )
    if scene_name == 'dock_02b':
        return area(1, 'Deep Docks - Lower')
    act_number, path_name = MINOR_CACHE_AREA_BY_MAP_REGION[map_region]
    if scene_name == 'hang_06_bank':
        return area(
            act_number,
            path_name,
            SIMPLE_KEY_ROSARY_BANK,
        )
    if source_location_name == 'Blasted Steps - Rosary Cache':
        return area(
            act_number,
            path_name,
            SWIFT_STEP_ITEM,
        )
    if source_location_name == 'Moss Grotto - Rosary Cache':
        return area(
            act_number,
            path_name,
            SWIFT_STEP_ITEM,
        )
    if source_location_name in {
        'Shell shard Cache: Outside Longpin 1',
        'Shell shard Cache: Outside Longpin 2',
        'Shell shard Cache: Outside Longpin 3',
    }:
        return area(
            1,
            'Shellwood - Central Toll',
            any_of=SHELLWOOD_LONGPIN_MOVEMENT_ITEMS,
        )
    if source_location_name in {
        'Bone Bottom - Rosary Cache #6',
        'Bone Bottom - Rosary Cache #7',
    }:
        # These caches use Wormways access, not the mapped upper-right exit
        return area(1, 'Mosslands - Bonegrave')
    if source_location_name in {
        'Bonegrave - Rosary Cache #1',
        'Bonegrave - Rosary Cache #2',
        'Bonegrave - Rosary Cache #3',
        'Bonegrave - Rosary Cache #4',
    }:
        # The client keeps the chapel open for these four pre-combat caches
        return area(1, 'Mosslands - Bonegrave')
    if source_location_name in {
        'The Marrow - Rosary Cache #14',
        'The Marrow - Rosary Cache #15',
        'The Marrow - Rosary Cache #16',
        'The Marrow - Shell Shard Cache #4',
        'The Marrow - Shell Shard Cache #5',
        'The Marrow - Shell Shard Cache #6',
    }:
        # These caches are beyond the Shooting Gallery, not in the opening Toll section
        return area(1, 'The Marrow - Shooting Gallery')
    if source_location_name in {
        'Greymoor - flying rat stolen rosaries above the west tower entrance',
        'Greymoor - poor soul rosaries that were stolen by flying rats above the west tower entrance',
        'Greymoor - Rosary cache below a spike wheel',
        'Greymoor - hanging rosaries below scissor fucker',
        'Greymoor - the other hanging rosaries below scissor fucker',
        'Greymoor - that one rosary i hate in tiny platform to the right',
        'Greymoor - Secret dead bug rosaries near rat tunnel',
        'Greymoor - Shell Shard Cache next to the pit with with fat fuck',
        'Greymoor - The other Shell Shard Cache in the pit with the fat fuck',
    }:
        return area(
            act_number,
            path_name,
            SWIFT_STEP_ITEM,
        )
    return area(
        act_number,
        path_name,
        crest=map_region != 'Tut',
    )

LAST_AUDIENCE_REQUIREMENTS = tuple(
    area(
        2,
        'Outlying Citadel - High Halls Ventrica',
        room_node_name('cogwork-core/cogwork-core-second-sentinel#shard-bundle-check'),
        'Path: Choral Chambers - Songclave',
        *route,
    )
    for route in (
        (
            room_node_name('choral-chambers/memorium-entrance-tunnel#base'),
            room_node_name('choral-chambers/choral-chambers-east-to-west#left-side'),
            room_node_name('choral-chambers/choral-chambers-east-to-west#right-side'),
            "Conductor's Melody",
            'Event: Building Up Songclave Completed',
        ),
        (
            room_node_name('choral-chambers/memorium-entrance-tunnel#base'),
            'Event: Everbloom Obtained',
        ),
    )
)

PINSTRESS_BATTLE_REQUIREMENT = area(
    3,
    'Mount Fay - Workbench',
    'Path: Blasted Steps - Pinstress',
    'Ability: Needle Strike',
    'Ancestral Art: Silk Soar',
    'Ancestral Art: Needolin',
    "Ability: Drifter's Cloak",
)

REQUIREMENT_ROW_SOURCE: tuple[tuple[str, LocationRequirement], ...] = (
    # STARTING LOCATIONS
    ('Crest Unlock: Hunter', req(crest=False)),  # No act/path gate: bootstrap row.

    # SIMPLE KEYS
    # Unbought Bone Bottom stock moves to Grindle in Act 3 and stays the same check
    ('Simple Key: Bone Bottom Shop', area(
        1,
        'Mosslands - Bone Bottom',
    )),
    *(
        ('Simple Key: Bone Bottom Shop', requirement)
        for requirement in grindle_access(3)
    ),
    ('Simple Key: Roachkeeper', area(
        1,
        "Sinner's Road - Styx",
        'Ability: Faydown Cloak',
    )),
    ('Simple Key: Songclave Shop', area(
        2,
        'Choral Chambers - Songclave',
        'Event: Wandering Merchant Rescued',
    )),
    ('Simple Key: Sands of Karak East Bench', area(
        1,
        'Sands of Karak - Sands of Karak',
        'Ability: Faydown Cloak',
    )),

    # ACT 1
    # Mosslands
    ('Tool Unlock: Rosary Magnet', area(1, 'Mosslands - Bone Bottom')),
    ('Crest Unlock: Wanderer', area(1, 'Mosslands - Bonegrave')),

    # Weavenest Atla
    ('Tool Unlock: Silk Snare', area(1, 'Weavenest - Atla', 'Ancestral Art: Cling Grip', 'Ability: Faydown Cloak')),
    ('Tool Unlock: White Ring', area(1, 'Weavenest - Atla')),

    # The Marrow
    ('Tool Unlock: Bone Necklace', area(1, 'The Marrow - Toll')),
    ('Tool Unlock: Compass', area(1, 'The Marrow - Toll')),
    ('Skill Unlock: Quill', area(1, 'The Marrow - Toll')),
    ('Spell Unlock: Silk Spear', area(1, 'The Marrow - Mosshome Gate')),
    ('Tool Unlock: Straight Pin', area(1, 'The Marrow - Shooting Gallery')),


    # Hunter's March
    ('Tool Unlock: Curve Claws', area(1, "Hunter's March - Trap", any_of=('Ancestral Art: Swift Step', 'Ability: Faydown Cloak', 'Ancestral Art: Clawline'))),
    # The second throwing reward upgrades Curveclaw
    # Its Bone_East_22 climb still needs mapping before it can hold progression
    ('Curvesickle', area(
        1,
        'Far Fields - Bellway',
        'Progressive Curveclaw',
    )),
    ('Tool Unlock: Fractured Mask', area(1, "Hunter's March - Trap", any_of=('Ancestral Art: Swift Step', 'Ability: Faydown Cloak', 'Ancestral Art: Clawline'))),
    ('Crest Unlock: Beast', area(1, "Hunter's March - Trap", "Ability: Drifter's Cloak")),

    ("Save Flea: Hunter's March (Yapper)", area(1, "Hunter's March - Trap")),

    # Deep Docks
    # Swift Step comes before the dash-gated Bellshrine/Lace route
    ('Skill Unlock: Dash', area(1, 'Deep Docks - Toll')),
    ('Tool Unlock: WebShot Forge', area(
        1,
        'Deep Docks - Forge',
        'Ruined Tool',
        CRAFTMETAL_ITEM,
    )),
    ('Tool Unlock: Sting Shard', area(
        1,
        'Deep Docks - Forge',
        CRAFTMETAL_ITEM,
    )),
    ('Tool Unlock: Lava Charm', area(
        1,
        'Deep Docks - Forge',
        CRAFTMETAL_ITEM,
    )),
    ('Tool Unlock: Flintstone', area(1, 'Deep Docks - Lower', any_of=("Ability: Drifter's Cloak", 'Ancestral Art: Swift Step', 'Ability: Faydown Cloak', 'Ancestral Art: Clawline'))),

    ('Save Flea: Deep Docks Bellway (Eepy)', area(1, 'Deep Docks - Bellshrine')),
    ('Save Flea: Deep Docks Weaver Burial Spire (Squeesh)', area(1, 'Deep Docks - Toll', 'Ancestral Art: Swift Step')),
    ('Save Flea: Deep Docks Mines (Le Bomba)', area(
        1,
        'Deep Docks - Lower',
        'Ancestral Art: Clawline',
        any_of=(
            'Ancestral Art: Cling Grip',
            USABLE_SCUTTLEBRACE_REQUIREMENT,
            'Ancestral Art: Silk Soar',
        ),
    )),

    # Far Fields
    ("Skill Unlock: Drifter's Cloak", area(1, 'Far Fields - Seamstress')),
    ('Tool Unlock: Weighted Anklet', area(1, "Far Fields - Pilgrim's Rest")),
    ('Tool Unlock: Sprintmaster', area(
        1,
        'Weavenest - Cindril',
        any_of=SWIFT_STEP_OR_SPRINT_ITEMS,
    )),
    ('Tool Unlock: Bell Bind', area(1, 'Far Fields - Bellway')),

    ("Save Flea: Pilgrim's Rest (Sleeby)", area(1, "Far Fields - Pilgrim's Rest", "Ability: Drifter's Cloak", 'Ancestral Art: Cling Grip')),
    ('Save Flea: Far Fields Captured (Thoughtless)', area(
        1,
        'Far Fields - Bellway',
    )),

    # Wormways
    ('Spell Unlock: Silk Charge', area(
        1,
        'Wormways - Bottom',
        'Ancestral Art: Needolin',
        'Ancestral Art: Clawline',
    )),
    ('Spell Unlock: Silk Charge', area(
        1,
        'Wormways - Bottom',
        'Ancestral Art: Needolin',
        'Ancestral Art: Swift Step',
        "Ability: Drifter's Cloak",
    )),
    ('Tool Unlock: Dead Mans Purse', area(1, 'Wormways - Bottom')),
    ('Tool Unlock: Extractor', area(1, 'Wormways - Plasmium Lab')),
    ('Tool Unlock: Lifeblood Syringe', area(
        1,
        'Wormways - Plasmium Lab',
        USABLE_NEEDLE_PHIAL_REQUIREMENT,
        crest=False,
    )),

    ('Save Flea: Wormways (Snacc)', area(1, 'Wormways - Bottom')), # Simple spike pogo

    # Shellwood
    ('Skill Unlock: Wall Jump', area(1, 'Shellwood - Central Toll')),
    ('Tool Unlock: Harpoon', area(
        1,
        'Shellwood - Central Toll',
        any_of=SHELLWOOD_LONGPIN_MOVEMENT_ITEMS,
    )),
    ('Tool Unlock: Poison Pouch', area(1, 'Shellwood - Greyroot')),

    ('Save Flea: Shellwood (Shelly)', area(1, 'Shellwood - Overgrown West')),

    # Bellhart
    ('Tool Unlock: Multibind', area(
        1,
        'Bellhart - Bellhart',
        'Event: Missing Courier Rescued',
    )),
    ('Skill Unlock: Needolin', area(1, 'Bellhart - Widow')),

    ('Save Flea: Bellhart (Bellphy)', area(
        1,
        'Shellwood - Central Toll',
        'Ancestral Art: Cling Grip',
    )),

    # Greymoor
    ('Tool Unlock: Flea Brew', area(
        1,
        'Greymoor - Halfway House',
        item_counts=(item_count(5, *FLEA_ITEMS),),
    )),
    ('Crest Unlock: Reaper', area(
        1,
        'Greymoor - Halfway House',
        SWIFT_STEP_ITEM,
    )),
    ('Spell Unlock: Thread Sphere', area(
        1,
        'Greymoor - Bellshrine',
        'Event: Craw Lake Cleared',
    )),
    ('Tool Unlock: Tri Pin', area(
        1,
        'Greymoor - Bellshrine',
        'Event: Craw Lake Cleared',
    )),
    ('Tool Unlock: Pimpilo', area(
        1,
        'Greymoor - Bellshrine',
        CRAFTMETAL_ITEM,
    )),
    ('Crest Unlock: Witch', area(
        2,
        'Greymoor - Halfway House',
        RITE_OF_REBIRTH_EVENT,
    )),
    ('Tool Unlock: Wisp Lantern', area(1, 'Greymoor - Wisp Thicket')),

    # Snoozles needs all the listed movement abilities for the final crossings
    ('Save Flea: Greymoor Tower (Snoozles)', area(
        1,
        'Greymoor - Halfway House',
        'Ancestral Art: Cling Grip',
        'Ability: Faydown Cloak',
        SWIFT_STEP_ITEM,
        'Ancestral Art: Clawline',
    )),
    ('Save Flea: Greymoor Craw Lake (Gwah)', area(
        1,
        'Greymoor - Bellshrine',
        'Event: Craw Lake Cleared',
    )),
    ('Flea: Greymoor - Kratt', area(
        1,
        'Greymoor - Halfway House',
        'Ancestral Art: Cling Grip',
    )),

    # Blasted Steps
    ('Skill Unlock: Charge Slash', area(1, 'Blasted Steps - Pinstress')),
    ('Tool Unlock: Magnetite Dice', area(1, 'Blasted Steps - Bellway')),  # Magnetite Dice Act 1 source: Lumble the Lucky.
    *(
        ('Tool Unlock: Magnetite Dice', requirement)
        for requirement in grindle_access(3)
    ),
    # Grindle needs Cling Grip plus Silk Soar or Faydown Cloak
    *(
        ('Tool Unlock: Thief Charm', requirement)
        for requirement in grindle_access(1)
    ),
    *(
        ('Tool Unlock: Thief Claw', requirement)
        for requirement in grindle_access(
            1,
            'Ancestral Art: Clawline',
        )
    ),

    ('Save Flea: Blasted Steps (Nini)', area(1, 'Blasted Steps - Bellway', 'Ancestral Art: Cling Grip')),

    # Sands of Karak
    ('Tool Unlock: Conch Drill', area(1, 'Sands of Karak - Coral Tower')),
    ('Tool Unlock: Zap Imbuement', area(1, 'Sands of Karak - Sands of Karak')),

    ('Save Flea: Sands of Karak (Crustly)', area(
        1,
        'Sands of Karak - Coral Tower',
    )),

    # Sinner's Road
    # Tacks comes from Roach Guts before Act 3, then from the corpse
    # Dust_Shack uses Dust_04's Broken Toll entrance, and Muckroach drops are farmable
    ('Tool Unlock: Tack', area(1, "Sinner's Road - Broken Toll")),
    ('Tool Unlock: Barbed Wire', area(1, "Sinner's Road - Broken Toll", "Ability: Drifter's Cloak")),

    ("Save Flea: Sinner's Road (Stelf)", area(1, "Sinner's Road - Styx")),


    #Bilewater
    ('Ruined Tool', area(1, 'Bilewater - Ruined Tool')),
    ('Spell Unlock: Parry', area(1, 'Bilewater - Exhaust Organ')),
    ('Tool Unlock: Quick Sling', area(
        1,
        'Bilewater - Bellway',
        'Ability: Faydown Cloak',
        'Ancestral Art: Cling Grip',
    )),
    # Shakra Ring comes from Trail's End before Act 3
    ('Tool Unlock: Shakra Ring', req("Event: Trail's End Completed")),

    ('Save Flea: Exhaust Organ (Rangle)', area(
        1,
        'Bilewater - Exhaust Organ',
    )),
    ('Save Flea: Bilehaven (Spangle)', area(
        1,
        'Bilewater - Corpse Sack Chamber',
        'Ancestral Art: Cling Grip',
    )),
    ('Save Flea: Bilewater Thieves (Cower)', area(
        1,
        'Bilewater - Twisted Bud',
    )),

    # ACT 2
    # Underworks
    ('Tool Unlock: WebShot Architect', area(
        2,
        "Underworks - Architect's Shop",
        'Ruined Tool',
        CRAFTMETAL_ITEM,
    )),  # Ruined Tool + Twelfth Architect repair.
    ('Tool Unlock: Screw Attack', area(2, 'Underworks - Broken Elevator')),
    ('Skill Unlock: Harpoon', area(
        2,
        'Underworks - Twelfth Architect',
        "Ability: Drifter's Cloak",
        'Ancestral Art: Cling Grip',
        'Ancestral Art: Swift Step',
    )),
    ('Skill Unlock: Harpoon', area(
        2,
        'Underworks - Twelfth Architect',
        "Ability: Drifter's Cloak",
        'Ancestral Art: Cling Grip',
        'Ability: Faydown Cloak',
    )),
    ('Tool Unlock: Quickbind', area(2, 'Underworks - Whiteward')),
    ('Crest Unlock: Architect', area(
        2,
        "Underworks - Architect's Shop",
        ARCHITECTS_KEY_ITEM,
    )),
    ('Tool Unlock: Cogwork Saw', area(
        2,
        "Underworks - Architect's Shop",
        CRAFTMETAL_ITEM,
    )),
    ('Tool Unlock: Scuttlebrace', area(
        2,
        "Underworks - Architect's Shop",
        CRAFTMETAL_ITEM,
    )),
    ('Tool Unlock: Brolly Spike', area(
        2,
        "Underworks - Architect's Shop",
        CRAFTMETAL_ITEM,
    )),

    ('Save Flea: Underworks (Boomy)', area(
        2,
        'Underworks - Twelfth Architect',
    )),
    ('Save Flea: Wisp Thicket (Fidget)', area(
        2,
        'Greymoor - Wisp Thicket',
        'Ancestral Art: Cling Grip',
        'Ability: Faydown Cloak',
    )),

    # Choral Chambers
    # Claw Mirror uses Trobbio's boss event
    ('Tool Unlock: Dazzle Bind', area(
        2,
        'Outlying Citadel - Library',
        'Event: Trobbio Defeated',
    )),
    # The second Claw Mirror uses Tormented Trobbio's boss route
    ('Dark Mirror', area(
        3,
        'Outlying Citadel - Library',
        'Progressive Claw Mirror',
        'Ancestral Art: Silk Soar',
    )),
    ('Tool Unlock: Musician Charm', area(
        2,
        'Choral Chambers - Songclave',
        'Path: Outlying Citadel - Memorium',
        'Event: Wandering Merchant Rescued',
        'Ability: Faydown Cloak',
    )),
    ('Tool Unlock: Wallcling', area(
        2,
        'Choral Chambers - Songclave',
        'Event: Wandering Merchant Rescued',
    )),
    ('Tool Unlock: Spool Extender', area(
        2,
        'Choral Chambers - Songclave',
        'Event: Wandering Merchant Rescued',
    )),
    ('Tool Unlock: Lightning Rod', area(2, 'Outlying Citadel - Memorium')),

    ('Save Flea: Choral Cambers Spa (Oowa)', area(
        2,
        'Choral Chambers - Spa',
    )),
    ('Save Flea: Choral Cambers Walled (Mimi)', area(
        2,
        'Choral Chambers - Below Dining',
    )),
    ('Save Flea: Songclave (Groggy)', area(
        2,
        'Outlying Citadel - Library',
        'Ancestral Art: Cling Grip',
        'Ancestral Art: Clawline',
    )),
    ('Save Flea: Whispering Vaults (Birdy)', area(
        2,
        'Outlying Citadel - Library',
        'Ancestral Art: Cling Grip',
    )),
    ('Flea: Memorium - Huge Flea', area(
        2,
        'Outlying Citadel - Memorium',
        'Ability: Faydown Cloak',
    )),

    # High Halls
    *(("Tool Unlock: Reserve Bind", rule) for rule in LAST_AUDIENCE_REQUIREMENTS),
    *(
        ('Tool Unlock: Reserve Bind', requirement)
        for requirement in grindle_access(1)
    ),
    ('Tool Unlock: Rosary Cannon', area(
        2,
        'Outlying Citadel - High Halls Ventrica',
        SIMPLE_KEY_ROSARY_BANK,
    )),
    ('Tool Unlock: Cogwork Flier', area(
        2,
        'Outlying Citadel - High Halls Ventrica',
        'Ancestral Art: Clawline',
        CRAFTMETAL_ITEM,
    )),

    # Putrified Ducts
    ('Tool Unlock: Longneedle', area(
        2,
        'Putrified Ducts - Huntress',
        item_counts=(
            item_count(1, *BROODFEAST_SEARED_TOOL_ITEMS),
            item_count(1, *BROODFEAST_SHREDDED_TOOL_ITEMS),
            item_count(1, *BROODFEAST_SKEWERED_TOOL_ITEMS),
        ),
    )),
    ('Tool Unlock: Maggot Charm', area(
        2,
        'Putrified Ducts - Bellway',
    )),
    ('Flea: Putrified Ducts - Vog', area(
        2,
        'Putrified Ducts - Bellway',
        'Ability: Faydown Cloak',
    )),
    ('Tool Unlock: Flea Charm', req(
        'Path: Putrified Ducts - Fleatopia',
        item_counts=(item_count(MAX_FLEA_HUNT_GOAL_COUNT, *FLEA_ITEMS),),
    )),

    # Mount Fay
    ('Tool Unlock: WebShot Weaver', area(
        2,
        'Mount Fay - Workbench',
        'Ruined Tool',
        CRAFTMETAL_ITEM,
    )),  # Needs Ruined Tool, Craftmetal, then Mount Fay repair.
    ('Skill Unlock: Double Jump', area(2, 'Mount Fay - Workbench', 'Ancestral Art: Needolin', "Ability: Drifter's Cloak")),  # Faydown Cloak summit requires Needolin. Harpoon and Drifter's Cloak are in Path: Mount Fay.
    ('Tool Unlock: Pinstress Tool', PINSTRESS_BATTLE_REQUIREMENT),
    ('Tool Unlock: Revenge Crystal', area(2, 'Mount Fay - Toll')),

    ('Save Flea: Mount Fay (Ice Cube)', area(
        2,
        'Mount Fay - Final Climb',
        'Ancestral Art: Cling Grip',
    )),

    # The Slab
    ('Spell Unlock: Silk Bomb', area(
        2,
        'The Slab - Bellway',
        'Path: Putrified Ducts - Huntress',
        'Ability: Faydown Cloak',
    )),

    ('Save Flea: The Slab Cell (Sway)', req(
        'Act: 2',
        room_node_name("the-slab/slab-flea-cell#room"),
        act='Act 2',
    )),
    ('Save Flea: The Slab Bellway (Honk Shoo)', area(
        2,
        'The Slab - Bellway',
        'Ability: Faydown Cloak',
    )),


    # ACT 3
    ('Crest Unlock: Shaman', area(3, 'Mosslands - Ruined Chapel')),
    ('Spell Unlock: Silk Boss Needle', area(3, 'Abyss - Void Tendrils')),  # Pale Nails requires Act 3 return using Silk Soar.
    ('Skill Unlock: Silk Soar', area(3, 'Abyss - Void Tendrils', 'Ancestral Art: Needolin')),

    # Rosary payments are checked by the currency rules.
    ('Pinmaster Plinney: Sharpened Needle', req(
        'Event: Widow Defeated',
    )),
    ('Pinmaster Plinney: Shining Needle', req(
        'Event: Widow Defeated',
        item_counts=(
            item_count(1, PROGRESSIVE_NEEDLE_UPGRADE_ITEM),
            item_count(1, PALE_OIL_ITEM),
        ),
    )),
    ('Pinmaster Plinney: Hivesteel Needle', req(
        'Event: Widow Defeated',
        item_counts=(
            item_count(2, PROGRESSIVE_NEEDLE_UPGRADE_ITEM),
            item_count(2, PALE_OIL_ITEM),
        ),
    )),
    ('Pinmaster Plinney: Pale Steel Needle', req(
        'Event: Widow Defeated',
        item_counts=(
            item_count(3, PROGRESSIVE_NEEDLE_UPGRADE_ITEM),
            item_count(3, PALE_OIL_ITEM),
        ),
    )),
    ('Pale Oil: Whispering Vaults', area(
        2,
        'Outlying Citadel - Library',
        'Ancestral Art: Cling Grip',
    )),
    ('Pale Oil: Ecstasy of the End', area(
        3,
        'Putrified Ducts - Fleatopia',
        'Tool: Egg of Flealia',
        item_counts=(item_count(MAX_FLEA_HUNT_GOAL_COUNT, *FLEA_ITEMS),),
    )),

    # SHAKRA PINS
    # Rosary payments are checked by the currency rules.
    ('Pin Purchase: Bench', area(1, 'The Marrow - Toll', crest=False)),
    ('Pin Purchase: Ventrica', area(
        2,
        'Bellhart - Bellhart',
        'Event: Widow Defeated',
        any_of=(
            'Ventrica: Choral Chambers',
            'Ventrica: Underworks',
            'Ventrica: Grand Bellway',
            'Ventrica: High Halls',
            'Ventrica: Songclave',
            'Ventrica: Memorium',
        ),
        crest=False,
    )),
    ('Pin Purchase: Bellway', req('Event: Bell Beast Defeated', crest=False)),
    ('Pin Purchase: Vendor', req(
        any_of=(
            'Path: Deep Docks - Toll',
            'Path: Wormways - Entrance',
            'Path: Greymoor - Halfway House',
        ),
        crest=False,
    )),

    # RELICS
    # Scene suffixes identify sources, with incomplete quest/key rules kept below
    ('Relic Pickup: Psalm Cylinder Library Roof', area(
        2,
        'Outlying Citadel - Library',
        'Ancestral Art: Clawline',
    )),
    ('Relic Pickup: Bone Record Wisp Top', area(
        1,
        'Greymoor - Wisp Thicket',
        'Ancestral Art: Clawline',
    )),
    ('Relic Pickup: Weaver Totem Bonetown_upper_room', area(
        1,
        'Mosslands - Bone Bottom',
        'Ancestral Art: Swift Step',
    )),
    ('Relic Pickup: Librarian Melody Cylinder', area(
        2,
        'Underworks - Twelfth Architect',
        'Event: Trobbio Defeated',
        'Ancestral Art: Clawline',
    )),
    ('Relic Pickup: Psalm Cylinder Ward', area(
        2,
        'Underworks - Whiteward',
        SURGEONS_KEY_ITEM,
    )),
    ('Relic Pickup: Weaver Record Conductor', area(
        3,
        'Outlying Citadel - High Halls Ventrica',
        'Ancestral Art: Clawline',
    )),
    ('Relic Pickup: Psalm Cylinder Librarian', area(2, 'Outlying Citadel - Library')),
    ('Relic Pickup: Psalm Cylinder Hang', area(
        2,
        'Outlying Citadel - High Halls Ventrica',
        'Ancestral Art: Clawline',
    )),
    ('Relic Pickup: Seal Chit Ward Corpse', area(
        2,
        'Underworks - Whiteward',
        'Path: Choral Chambers - Songclave',
    )),
    ('Relic Pickup: Weaver Record Sprint_Challenge', area(
        1,
        'Weavenest - Cindril',
        USABLE_CINDRIL_LOADOUT_REQUIREMENT,
        crest=False,
    )),
    *(
        ('Relic Pickup: Psalm Cylinder Grindle', requirement)
        for requirement in grindle_access(1)
    ),
    ('Relic Pickup: Weaver Record Weave_08', area(
        1,
        'Weavenest - Atla',
        'Ancestral Art: Cling Grip',
    )),
    ('Relic Pickup: Bone Record Understore_Map_Room', area(
        2,
        'Underworks - Broken Elevator',
    )),
    ('Relic Pickup: Bone Record Bone_East_14', area(
        1,
        'Far Fields - Seamstress',
        "Ability: Drifter's Cloak",
    )),
    # The Aspid_01 commandment is on the opening descent, before Bone Bottom
    ('Relic Pickup: Seal Chit Aspid_01', area(
        1,
        'Mosslands - Moss Grotto',
        crest=False,
    )),
    ('Relic Pickup: Seal Chit Silk Siphon', area(
        2,
        'Underworks - Whiteward',
        'Path: Choral Chambers - Songclave',
        any_of=('Ancestral Art: Silk Soar', 'Ability: Faydown Cloak'),
    )),
    ('Relic Pickup: Seal Chit City Merchant', area(
        2,
        'Choral Chambers - Songclave',
        'Path: Outlying Citadel - Memorium',
        'Event: Wandering Merchant Rescued',
        'Ability: Faydown Cloak',
    )),
    ('Relic Pickup: Bone Record Greymoor_flooded_corridor', area(
        1,
        'Greymoor - Halfway House',
    )),
    ('Relic Pickup: Weaver Totem Slab_Bottom', area(
        2,
        'The Slab - Bellway',
        'Path: The Slab - Capture Event',
        'Ancestral Art: Cling Grip',
    )),
    ('Relic Pickup: Ancient Egg Abyss Middle', area(3, 'Abyss - Void Tendrils')),

    # BELLSHRINES
    ('Bell Shrine Completion: bellShrineWilds', area(
        1,
        'Deep Docks - Bellshrine',
        'Ancestral Art: Swift Step',
    )),
    ('Bell Shrine Completion: bellShrineGreymoor', area(
        1,
        'Greymoor - Bellshrine',
        'Event: Craw Lake Cleared',
    )),
    ('Bell Shrine Completion: bellShrineShellwood', area(
        1,
        'Shellwood - Bellshrine',
        'Ancestral Art: Cling Grip',
    )),
    # Bellhart's post-Widow bell sequence needs no Needolin
    ('Bell Shrine Completion: bellShrineBellhart', req(
        'Event: Widow Defeated',
    )),

    # BOSSES
    # Combat execution is not a separate difficulty gate.
    ('Boss Completion: defeatedMossMother', area(1, 'Mosslands - Ruined Chapel')),
    ('Boss Completion: defeatedBellBeast', req('Event: Bell Beast Defeated')),
    ('Boss Completion: defeatedSongGolem', area(
        1,
        'Far Fields - Bellway',
        'Event: Flexile Spines Completed',
    )),
    # Act 3 sets this flag even if the fight was skipped
    ('Boss Completion: defeatedSongGolem', req(
        'Event: Act 3 Started',
        crest=False,
    )),
    ('Boss Completion: defeatedDockForemen', area(
        1,
        'Deep Docks - Forge',
        'Ancestral Art: Clawline',
    )),
    ('Boss Completion: defeatedVampireGnatBoss', area(
        1,
        'Greymoor - Bellshrine',
    )),
    ('Boss Completion: defeatedAntQueen', area(
        3,
        'Far Fields - Karmelita',
        'Event: Elegy of the Deep Learned',
    )),
    ('Boss Completion: defeatedCrowCourt', req(
        'Path: Greymoor - Halfway House',
        CRAW_SUMMONS_ITEM,
        any_of=(
            "Ability: Drifter's Cloak",
            'Ancestral Art: Silk Soar',
        ),
    )),
    ('Boss Completion: defeatedSplinterQueen', area(
        1,
        'Shellwood - Central Toll',
    )),
    ('Boss Completion: defeatedSeth', area(
        3,
        'Grand Gate',
        'Ancestral Art: Silk Soar',
    )),
    ('Boss Completion: defeatedFlowerQueen', area(
        3,
        'Grand Gate',
        'Event: Shrine Guardian Seth Defeated',
        'Event: Elegy of the Deep Learned',
    )),
    ('Boss Completion: defeatedRoachkeeperChef', area(
        1,
        "Sinner's Road - Styx",
        'Ability: Faydown Cloak',
    )),
    ('Boss Completion: defeatedPhantom', area(
        1,
        'Bilewater - Exhaust Organ',
        'Ancestral Art: Needolin',
    )),
    ('Boss Completion: DefeatedSwampShaman', area(
        1,
        'Bilewater - Bilehaven',
        'Ability: Faydown Cloak',
    )),
    ('Boss Completion: defeatedCoralKing', area(
        3,
        'Sands of Karak - Coral Tower',
        'Event: Elegy of the Deep Learned',
        'Ancestral Art: Silk Soar',
    )),
    ('Boss: Grand Mother Silk', req(ACT_TWO_GOAL_EVENT, act='Act 2')),
    ('Boss: Bell Eater', req(
        'Event: Act 3 Started', 'Event: Bell Beast Defeated', act='Act 3',
    )),
    ('Boss: Plasmified Zango', req(
        'Event: Act 3 Started',
        room_node_name('wormways/wormways-zango-arena#room'),
        act='Act 3',
    )),
    ('Boss: Lost Garmond', area(
        3, 'Blasted Steps - Bellway',
        'Event: Widow Defeated', 'Event: Everbloom Obtained',
    )),
    ('Boss: Pinstress', PINSTRESS_BATTLE_REQUIREMENT),
    ('Wish: Fatal Resolve', PINSTRESS_BATTLE_REQUIREMENT),
    ('Wish: Pain, Anguish and Misery', area(
        3, 'Outlying Citadel - Library',
        'Path: Choral Chambers - Songclave',
        'Progressive Claw Mirror', 'Ancestral Art: Silk Soar',
    )),
    *(("Wish: Final Audience", rule) for rule in LAST_AUDIENCE_REQUIREMENTS),
    ('Boss: Great Conchflies', area(1, 'Blasted Steps - Toll')),
    ('Boss Completion: defeatedLastJudge', req('Event: Last Judge Defeated')),
    ('Boss Completion: defeatedGreyWarrior', area(
        3,
        'Sands of Karak - Sands of Karak',
        'Ancestral Art: Silk Soar',
        'Ancestral Art: Needolin',
    )),
    ('Boss Completion: defeatedFirstWeaver', req(
        'Act: 2',
        room_node_name(
            "the-slab/slab-first-sinner-antechamber#room"
        ),
        'Ability: Faydown Cloak',
        act='Act 2',
    )),
    ('Boss Completion: defeatedTrobbio', area(
        2,
        'Outlying Citadel - Library',
    )),
    # Act 3 also sets defeatedTrobbio, which the client reports as completion
    ('Boss Completion: defeatedTrobbio', req(
        'Event: Act 3 Started',
        crest=False,
    )),
    ('Boss Completion: defeatedTormentedTrobbio', area(
        3,
        'Outlying Citadel - Library',
        'Progressive Claw Mirror',
        'Ancestral Art: Silk Soar',
    )),
    ('Boss Completion: defeatedCogworkDancers', area(
        2,
        'Choral Chambers - High Halls Entrance',
    )),
    ('Boss Completion: defeatedLaceTower', area(
        2,
        'The Cradle - Terminus',
        'Event: Cradle Opened',
    )),
    # These encounters use their reward routes
    # Gurr and Raging Conchfly still need local access rules
    ('Boss Completion: defeatedWispPyreEffigy', area(
        1,
        'Greymoor - Wisp Thicket',
    )),
    ('Boss Completion: wardBossDefeated', area(
        2,
        'Underworks - Whiteward',
        'Ancestral Art: Clawline',
        SURGEONS_KEY_ITEM,
    )),
    ('Boss Completion: defeatedZapCoreEnemy', area(
        1,
        'Sands of Karak - Sands of Karak',
    )),
    ('Boss Completion: spinnerDefeated', area(
        1,
        'Bellhart - Widow',
    )),

    # CRAFTING KITS
    ('Crafting Kit Source: Forge Tool Kit', area(1, 'Deep Docks - Forge')),
    ('Crafting Kit Source: Architect Tool Kit', area(
        2,
        'Underworks - Twelfth Architect',
        'Ancestral Art: Clawline',
    )),
    *(
        ('Crafting Kit Source: Grindle Tool Kit', requirement)
        for requirement in grindle_access(1)
    ),
    ('Crafting Kit Source: Crow Feathers', area(
        1,
        'Greymoor - Halfway House',
        'Event: Widow Defeated',
    )),

    # WISHES
    # The story needs these even when there's no item to send.
    ('Quest Completion: A Pinsmiths Tools', area(
        2,
        'Bellhart - Bellhart',
        'Event: Widow Defeated',
        'Path: Outlying Citadel - Library',
        'Ancestral Art: Cling Grip',
    )),
    ('Quest Completion: A Pinsmiths Tools', area(
        3,
        'Bellhart - Bellhart',
        'Event: Widow Defeated',
        'Path: Putrified Ducts - Fleatopia',
        'Tool: Egg of Flealia',
        item_counts=(item_count(MAX_FLEA_HUNT_GOAL_COUNT, *FLEA_ITEMS),),
    )),
    # Restoration of Bellhart uses rules.py for randomized Needle Upgrade and Relic gates
    ('Quest Completion: Belltown House Start', area(
        1,
        'Bellhart - Bellhart',
        'Event: Widow Defeated',
    )),
    ('Quest Completion: Belltown House Mid', area(
        2,
        'Bellhart - Bellhart',
        'Event: Widow Defeated',
        'Event: Cogwork Dancers Defeated',
        required_locations=('Quest Completion: Belltown House Start',),
    )),
    ('Quest Completion: Belltown House Mid', area(
        2,
        'Bellhart - Bellhart',
        'Event: Widow Defeated',
        'Ancestral Art: Clawline',
        required_locations=('Quest Completion: Belltown House Start',),
    )),
    ('Quest Completion: Belltown House Mid', area(
        2,
        'Bellhart - Bellhart',
        'Event: Widow Defeated',
        'Path: Choral Chambers - Songclave',
        required_locations=('Quest Completion: Belltown House Start',),
    )),
    ('Quest Completion: Building Materials', req(
        'Event: Bone Bottom Repairs Completed',
    )),
    ('Quest Completion: Building Materials (Bridge)', req(
        'Event: Lifesaving Bridge Completed',
    )),
    ('Quest Completion: Building Materials (Statue)', area(
        2,
        'Mosslands - Bone Bottom',
        'Event: Lifesaving Bridge Completed',
    )),
    ('Quest Completion: Courier Delivery Bonebottom', area(
        1,
        'Mosslands - Bone Bottom',
        'Path: Bellhart - Bellhart',
        'Event: Bell Beast Defeated',
        'Event: Missing Brother Rescued',
    )),
    ('Quest Completion: Courier Delivery Dustpens Slave', req(
        'Event: Queen\'s Egg Delivered',
    )),
    ('Quest Completion: Courier Delivery Fixer', area(
        3,
        'Mosslands - Bone Bottom',
        'Path: Bellhart - Bellhart',
    )),
    ('Quest Completion: Courier Delivery Fleatopia', area(
        2,
        'Putrified Ducts - Fleatopia',
        'Path: Bellhart - Bellhart',
        'Event: Missing Brother Rescued',
        item_counts=(item_count(22, *FLEA_ITEMS),),
    )),
    ('Quest Completion: Courier Delivery Mask Maker', area(
        2,
        'Mount Fay - Workbench',
        'Path: Bellhart - Bellhart',
        'Event: Queen\'s Egg Delivered',
        'Event: Threefold Melody Learned',
        'Ability: Faydown Cloak',
    )),
    ('Quest Completion: Courier Delivery Pilgrims Rest', area(
        1,
        "Far Fields - Pilgrim's Rest",
        'Path: Bellhart - Bellhart',
        'Event: Missing Brother Rescued',
    )),
    ('Quest Completion: Courier Delivery Songclave', area(
        2,
        'Choral Chambers - Songclave',
        'Path: Bellhart - Bellhart',
        'Event: Missing Brother Rescued',
    )),
    # Act 3 reopens this Songclave delivery after Soul Snare
    ('Quest Completion: Courier Delivery Songclave', area(
        3,
        'Choral Chambers - Songclave',
        'Path: Bellhart - Bellhart',
    )),
    ('Quest Completion: Extractor Blue Worms', area(
        3,
        'Wormways - Plasmium Lab',
        USABLE_NEEDLE_PHIAL_REQUIREMENT,
        crest=False,
    )),
    ('Quest Completion: Fine Pins', req(
        'Event: Fine Pins Completed',
    )),
    ('Quest Completion: Garmond Black Threaded', area(
        3,
        'Blasted Steps - Bellway',
        'Event: Widow Defeated',
        'Event: Everbloom Obtained',
    )),
    ('Quest Completion: Journal', area(
        1,
        'Greymoor - Halfway House',
    )),
    ('Quest Completion: Mr Mushroom', area(
        3,
        'The Cradle - Surface Ascent',
        'Path: Mosslands - Ruined Chapel',
        'Path: Mosslands - Bone Bottom',
        'Path: Far Fields - Seamstress',
        'Path: Greymoor - Wisp Thicket',
        'Path: Putrified Ducts - Bellway',
        room_node_name("the-slab/slab-arena#arena"),
        'Path: Mount Fay - Workbench',
        'Ancestral Art: Silk Soar',
        'Ancestral Art: Needolin',
    )),
    ('Quest Completion: Pilgrim Rags', area(
        1,
        'Mosslands - Bone Bottom',
        'Path: The Marrow - Mosshome Gate',
        'Event: Bell Beast Defeated',
    )),
    (
        'Quest Completion: Rock Rollers',
        _volatile_flintbeetle_act_one_requirement(
            crest=True,
            path_name='The Marrow - Toll',
        ),
    ),
    # In Act 3, unfinished Rock Rollers leaves its Memory Locket in Bone_10
    ('Quest Completion: Rock Rollers', area(
        3,
        'Mosslands - Bone Bottom',
    )),
    ('Quest Completion: Save City Merchant', req(
        'Event: Wandering Merchant Rescued',
    )),
    ('Quest Completion: Save City Merchant Bridge', area(
        2,
        'Outlying Citadel - Memorium',
        'Event: Wandering Merchant Rescued',
        'Event: Strengthening Songclave Completed',
        'Ability: Faydown Cloak',
    )),
    ('Quest Completion: Save Courier Short', req(
        'Event: Missing Courier Rescued',
    )),
    ('Quest Completion: Save Courier Tall', req(
        'Event: Missing Brother Rescued',
    )),
    ('Quest Completion: Save Sherma', req(
        'Event: Balm for the Wounded Completed',
    )),
    ('Quest Completion: Shiny Bell Goomba', area(
        1,
        'Bellhart - Bellhart',
        'Event: Widow Defeated',
    )),
    ('Quest Completion: Skull King', area(
        1,
        'Mosslands - Bone Bottom',
        'Ancestral Art: Cling Grip',
    )),
    ('Quest Completion: Song Pilgrim Cloaks', req(
        'Event: Cloaks of the Choir Completed',
    )),
    ('Quest Completion: Songclave Donation 1', req(
        'Event: Building Up Songclave Completed',
    )),
    ('Quest Completion: Songclave Donation 2', req(
        'Event: Strengthening Songclave Completed',
    )),
    ('Quest Completion: Steel Sentinel Pt2', req(
        'Room Event: event:mapper/da476bc2-0b8d-4b9c-b040-2e0f75c197b8', crest=False,
    )),

    # Shakra carries missed stock forward, but the shop must still be reachable
    ('Map Purchase: Mosslands', area(1, 'The Marrow - Toll')),
    ('Map Purchase: The Marrow', area(1, 'The Marrow - Toll')),
    ('Map Purchase: The Marrow', req('Event: Bell Beast Defeated')),
    ('Map Purchase: Deep Docks', area(1, 'Deep Docks - Toll')),
    ('Map Purchase: Deep Docks', area(1, 'Deep Docks - Bellshrine')),
    ('Map Purchase: Deep Docks', req('Event: Widow Defeated')),
    ('Map Purchase: Far Fields', area(1, 'Far Fields - Bellway')),
    ('Map Purchase: Far Fields', req('Event: Widow Defeated')),
    ('Map Purchase: Far Fields', req('Event: Act 2 Started')),
    ('Map Purchase: Wormways', area(1, 'Wormways - Bottom')),
    ('Map Purchase: Wormways', req('Event: Act 2 Started')),
    ("Map Purchase: Hunter's March", area(1, "Hunter's March - Trap")),
    ("Map Purchase: Hunter's March", req('Event: Act 2 Started')),
    ('Map Purchase: Greymoor', area(1, 'Greymoor - Halfway House')),
    ('Map Purchase: Greymoor', area(
        1,
        'Greymoor - Bellshrine',
        'Event: Craw Lake Cleared',
    )),
    ('Map Purchase: Bellhart', area(
        1,
        'Bellhart - Bellhart',
        'Event: Widow Defeated',
    )),
    ('Map Purchase: Shellwood', area(1, 'Shellwood - Overgrown West')),
    ('Map Purchase: Shellwood', req('Event: Widow Defeated')),
    ('Map Purchase: Blasted Steps', area(1, 'Blasted Steps - Bellway')),
    ('Map Purchase: Blasted Steps', req('Event: Last Judge Defeated')),
    ("Map Purchase: Sinner's Road", area(1, "Sinner's Road - Broken Toll")),
    ('Map Purchase: Mount Fay', area(2, 'Mount Fay - Shakra')),
    ('Map Purchase: Sands of Karak', area(1, 'Sands of Karak - Sands of Karak')),
    ('Map Purchase: Bilewater', area(
        1,
        'Bilewater - Bellway',
        'Ability: Faydown Cloak',
    )),
    ('Map Purchase: Bilewater', area(
        1,
        'Bilewater - Bilehaven',
        'Ability: Faydown Cloak',
    )),

    # Map pickups with unresolved movement or quest rules stay out of progression
    ('Map Pickup: Weavenest Atla', area(1, 'Weavenest - Atla')),
    ('Map Purchase: Grand Gate', area(2, 'Grand Gate')),
    ('Map Pickup: Underworks', area(2, 'Underworks - Broken Elevator')),
    ('Map Purchase: Choral Chambers', area(
        2,
        'Choral Chambers - Grand Bellway',
    )),
    ('Map Purchase: Whispering Vaults', area(
        2,
        'Outlying Citadel - Library',
    )),
    ('Map Purchase: Whiteward', area(2, 'Underworks - Whiteward')),
    ('Map Pickup: Cogwork Core', area(
        2,
        'Outlying Citadel - Cogwork Core',
    )),
    ('Map Purchase: Memorium', area(
        2,
        'Outlying Citadel - Memorium',
    )),
    ('Map Purchase: High Halls', area(
        2,
        'Outlying Citadel - High Halls Ventrica',
    )),
    ('Map Pickup: The Slab', req(
        'Act: 2',
        room_node_name("the-slab/slab-grindle#room"),
        act='Act 2',
    )),
    ('Map Pickup: Putrified Ducts', area(
        2,
        'Putrified Ducts - Bellway',
    )),
    ('Map Purchase: The Cradle', area(2, 'The Cradle - Terminus')),
    ('Map Pickup: Verdania', area(
        3,
        'Greymoor - Bellshrine',
        SIMPLE_KEY_GREEN_PRINCE,
        'Event: Cogwork Dancers Defeated',
        'Event: Craw Lake Cleared',
        'Event: Elegy of the Deep Learned',
        crest=False,
    )),
    ('Map Pickup: The Abyss', area(
        3,
        'Abyss - Void Tendrils',
        'Ancestral Art: Cling Grip',
    )),

    # Learned-song sources.
    ("Architect's Melody", area(
        2,
        'Outlying Citadel - Cogwork Core',
        'Ancestral Art: Clawline',
    )),
    ("Conductor's Melody", area(
        2,
        'Outlying Citadel - High Halls Ventrica',
        'Ancestral Art: Clawline',
    )),
    ("Vaultkeeper's Melody", area(
        2,
        'Outlying Citadel - Library',
        'Relic: Sacred Cylinder',
    )),
    ('Elegy of the Deep', area(
        3,
        'Mosslands - Ruined Chapel',
        'Path: Abyss - Escape',
        'Ancestral Art: Needolin',
        crest=False,
    )),
    ('Beastling Call', req(
        'Event: Act 3 Started',
        'Event: Bell Beast Defeated',
        crest=False,
    )),

    # Bellways
    ('Bellway Unlock: Deep Docks', area(1, 'Deep Docks - Toll')),
    ('Bellway Unlock: Far Fields', area(1, 'Far Fields - Bellway')),
    ('Bellway Unlock: Greymoor', area(1, 'Greymoor - Halfway House')),
    ('Bellway Unlock: Bellhart', area(1, 'Bellhart - Bellhart')),
    ('Bellway Unlock: Blasted Steps', area(1, 'Blasted Steps - Bellway')),
    ('Bellway Unlock: Grand Bellway', area(2, 'Choral Chambers - Grand Bellway')),
    ('Bellway Unlock: The Slab', area(2, 'The Slab - Bellway')),
    ('Bellway Unlock: Shellwood', area(1, 'Shellwood - Bellshrine')),
    ('Bellway Unlock: Bilewater', area(1, 'Bilewater - Bellway')),
    ('Bellway Unlock: Putrified Ducts', area(2, 'Putrified Ducts - Bellway')),

    # Ventrica
    ('Ventrica Unlock: Choral Chambers', area(2, 'Choral Chambers - Spa')),
    ('Ventrica Unlock: Underworks', area(2, 'Underworks - Confession Toll')),
    ('Ventrica Unlock: Grand Bellway', area(2, 'Choral Chambers - Grand Bellway')),
    ('Ventrica Unlock: High Halls', area(2, 'Outlying Citadel - High Halls Ventrica')),
    ('Ventrica Unlock: Songclave', area(2, 'Choral Chambers - First Shrine')),
    ('Ventrica Unlock: Memorium', area(2, 'Outlying Citadel - Memorium')),

    # CREST SLOT UNLOCKS
    # Needs the matching crest, with randomized Lockets counted separately
    ('Hunter Slot Unlock: Red 0 -2', req('Crest: Hunter', crest=False)),
    ('Hunter Slot Unlock: Blue -2 0', req('Crest: Hunter', crest=False)),
    ('Hunter Slot Unlock: Yellow 2 0', req('Crest: Hunter', crest=False)),
    ('Beast Slot Unlock: Yellow -1 0', req('Crest: Beast', crest=False)),
    ('Beast Slot Unlock: Yellow 1 0', req('Crest: Beast', crest=False)),
    ('Witch Slot Unlock: Red 0 -2', req('Crest: Witch', crest=False)),
    ('Witch Slot Unlock: Blue -1 0', req('Crest: Witch', crest=False)),
    ('Witch Slot Unlock: Blue 1 0', req('Crest: Witch', crest=False)),
    ('Reaper Slot Unlock: Red 0 -1', req('Crest: Reaper', crest=False)),
    ('Reaper Slot Unlock: Blue -1 1', req('Crest: Reaper', crest=False)),
    ('Reaper Slot Unlock: Yellow 1 1', req('Crest: Reaper', crest=False)),
    ('Architect Slot Unlock: Blue -1 2', req('Crest: Architect', crest=False)),
    ('Architect Slot Unlock: Yellow 1 2', req('Crest: Architect', crest=False)),
    ('Architect Slot Unlock: Yellow 2 0', req('Crest: Architect', crest=False)),
    ('Architect Slot Unlock: Blue -2 0', req('Crest: Architect', crest=False)),
    ('Shaman Slot Unlock: Blue -1 0', req('Crest: Shaman', crest=False)),
    ('Shaman Slot Unlock: Blue 1 0', req('Crest: Shaman', crest=False)),
    ('Wanderer Slot Unlock: Blue -2 1', req('Crest: Wanderer', crest=False)),
    ('Wanderer Slot Unlock: Blue 2 1', req('Crest: Wanderer', crest=False)),
    ('Wanderer Slot Unlock: Yellow 0 -2', req('Crest: Wanderer', crest=False)),

    # MASK SHARDS
    # Tracks each source separately
    # Pebb and Grindle sell the same shard before and after the Act 3 move
    ('Bone Bottom Shop - Mask Shard (Grindle in Act 3)', area(
        1,
        'Mosslands - Bone Bottom',
    )),
    *(
        (
            'Bone Bottom Shop - Mask Shard (Grindle in Act 3)',
            requirement,
        )
        for requirement in grindle_access(3)
    ),
    ('Mask Shard: Wormways', area(1, 'Wormways - Bottom')),
    ('Mask Shard: Far Fields (Above the Seamstress)', area(
        1,
        'Far Fields - Seamstress',
        "Ability: Drifter's Cloak",
    )),
    ('Mask Shard: Shellwood', area(
        1,
        'Shellwood - Overgrown West',
    )),
    ('Mask Shard: The Marrow - Deep Docks Passage', area(
        1,
        'The Marrow - Shooting Gallery',
        any_of=(
            'Ancestral Art: Cling Grip',
            'Ancestral Art: Swift Step',
        ),
    )),
    ('Mask Shard: Weavenest Atla', area(
        1,
        'Weavenest - Atla',
        'Ancestral Art: Cling Grip',
    )),
    ('Mask Shard: Savage Beastfly', area(
        2,
        'Choral Chambers - Songclave',
        'Path: Far Fields - Bellway',
        "Path: Hunter's March - Trap",
        'Event: Fourth Chorus Defeated',
        "Ability: Drifter's Cloak",
    )),
    ('Mask Shard: Savage Beastfly', area(
        3,
        'Choral Chambers - Songclave',
        'Path: Far Fields - Bellway',
        "Path: Hunter's March - Trap",
        "Ability: Drifter's Cloak",
    )),
    ('Mask Shard: Cogwork Core', area(
        2,
        'Outlying Citadel - Lower Cogwork Core',
        'Event: Cogwork Dancers Defeated',
    )),
    ('Mask Shard: Whispering Vaults', area(
        2,
        'Outlying Citadel - Library',
    )),
    ('Mask Shard: Bilewater', area(
        2,
        'Bilewater - Bilehaven',
        'Ability: Faydown Cloak',
    )),
    ('Mask Shard: Far Fields (Skull Cave)', area(
        2,
        'Far Fields - Bellway',
        'Ancestral Art: Clawline',
        "Ability: Drifter's Cloak",
    )),
    ('Mask Shard: The Slab (Key of the Apostate)', area(
        2,
        'The Slab - Capture Event',
        KEY_OF_APOSTATE_ITEM,
        any_of=('Ability: Faydown Cloak', 'Ancestral Art: Silk Soar'),
    )),
    ('Mask Shard: Mount Fay', area(
        2,
        'Mount Fay - Shakra',
        'Ability: Faydown Cloak',
    )),
    ('Mask Shard: Wisp Thicket', area(
        2,
        'Greymoor - Wisp Thicket',
        'Ability: Faydown Cloak',
    )),
    ('Songclave Shop - Mask Shard', area(
        2,
        'Choral Chambers - Songclave',
        'Event: Wandering Merchant Rescued',
    )),
    ('Mask Shard: Blasted Steps', area(
        2,
        'Blasted Steps - Bellway',
        'Ancestral Art: Clawline',
        'Ability: Faydown Cloak',
    )),
    ('Mask Shard: Blasted Steps', area(
        3,
        'Blasted Steps - Bellway',
        'Ancestral Art: Silk Soar',
    )),
    ('Mask Shard: Fastest in Pharloom', area(
        3,
        'Far Fields - Sprintmaster',
        "Path: Hunter's March - Trap",
        'Ancestral Art: Silk Soar',
    )),
    ('Mask Shard: The Hidden Hunter', area(
        3,
        'Far Fields - Karmelita',
        'Ancestral Art: Silk Soar',
    )),
    ('Mask Shard: Dark Hearts', area(
        3,
        'Bellhart - Bellhart',
    )),
    ('Mask Shard: Brightvein', area(
        3,
        'Mount Fay - Shakra',
        'Ancestral Art: Silk Soar',
    )),

    # SPOOL FRAGMENTS
    ('Spool Fragment: Bone Bottom', area(
        1,
        'The Marrow - Toll',
    )),
    ('Spool Fragment: Deep Docks (Central)', area(
        1,
        'Deep Docks - Toll',
    )),
    ('Spool Fragment: Greymoor', area(
        1,
        'Greymoor - Halfway House',
        'Event: Craw Lake Cleared',
        'Ancestral Art: Cling Grip',
    )),
    ('Spool Fragment: The Slab', area(
        1,
        'The Slab - Window',
        'Ancestral Art: Cling Grip',
    )),
    ('Spool Fragment: Weavenest Atla', area(
        1,
        'Weavenest - Atla',
        'Ancestral Art: Needolin',
        'Ancestral Art: Cling Grip',
    )),
    ('Spool Fragment: Frey (Bellhart)', area(
        1,
        'Bellhart - Bellhart',
        'Event: Missing Courier Rescued',
    )),
    ('Spool Fragment: Flea Caravan', area(
        2,
        'Blasted Steps - Bellway',
        'Event: Last Judge Defeated',
        item_counts=(item_count(12, *FLEA_ITEMS),),
    )),
    ('Spool Fragment: Cogwork Core', area(
        2,
        'Outlying Citadel - Lower Cogwork Core',
    )),
    ('Spool Fragment: Underworks (East)', area(
        2,
        'Underworks - Whiteward',
    )),
    ('Spool Fragment: Grand Gate', area(
        2,
        'Grand Gate',
    )),
    ('Spool Fragment: Underworks (Gauntlet)', area(
        2,
        'Underworks - Confession Toll',
    )),
    ('Spool Fragment: Whiteward', area(
        2,
        'Underworks - Whiteward',
    )),
    ('Spool Fragment: Balm for the Wounded', area(
        2,
        'Underworks - Whiteward',
        'Path: Choral Chambers - Songclave',
    )),
    ('Spool Fragment: Deep Docks (Southeast)', area(
        2,
        'Deep Docks - Lower',
        'Ancestral Art: Clawline',
        'Ancestral Art: Cling Grip',
    )),
    ('Spool Fragment: High Halls', area(
        2,
        'Outlying Citadel - High Halls Ventrica',
        'Ability: Faydown Cloak',
        'Ancestral Art: Clawline',
    )),
    ('Spool Fragment: High Halls', area(
        3,
        'Outlying Citadel - High Halls Ventrica',
        'Ancestral Art: Silk Soar',
    )),
    ('Spool Fragment: Memorium', area(
        2,
        'Outlying Citadel - Memorium',
        'Ability: Faydown Cloak',
        'Ancestral Art: Clawline',
        any_of=(
            'Ancestral Art: Cling Grip',
            USABLE_SCUTTLEBRACE_REQUIREMENT,
        ),
    )),
    *(
        ('Spool Fragment: Grindle (Blasted Steps)', requirement)
        for requirement in grindle_access(1)
    ),
    ('Songclave Shop - Spool Fragment', area(
        2,
        'Choral Chambers - Songclave',
        'Path: Outlying Citadel - Memorium',
        'Event: Wandering Merchant Rescued',
        'Ability: Faydown Cloak',
    )),

    (
        'Silk Heart: Bell Beast',
        area(
            1,
            'The Marrow - Mosshome Gate',
            'Event: Bell Beast Defeated',
            silk_spear=True,
        ),
    ),
    (
        'Silk Heart: The Unravelled',
        area(
            2,
            'Underworks - Whiteward',
            'Ancestral Art: Clawline',
            SURGEONS_KEY_ITEM,
        ),
    ),
    (
        'Silk Heart: Lace (Cradle)',
        area(
            2,
            'The Cradle - Terminus',
            'Event: Cradle Opened',
        ),
    ),

    # Uses area access for each collectible source
    ("Memory Locket: Pilgrim's Rest Shop", area(
        1,
        "Far Fields - Pilgrim's Rest",
    )),
    *(
        ("Memory Locket: Pilgrim's Rest Shop", requirement)
        for requirement in grindle_access(3)
    ),
    # Pilgrim's Rest and Grindle share one Tool Pouch check across the Act 3 move
    ("Tool Pouch: Pilgrim's Rest", area(
        1,
        "Far Fields - Pilgrim's Rest",
    )),
    *(
        ("Tool Pouch: Pilgrim's Rest", requirement)
        for requirement in grindle_access(3)
    ),
    ('Tool Pouch: Loddie', area(
        1,
        'The Marrow - Shooting Gallery',
    )),
    ('Tool Pouch: Bugs of Pharloom', area(
        1,
        'Greymoor - Halfway House',
    )),
    ('Tool Pouch: Fleatopia', area(
        2,
        'Putrified Ducts - Fleatopia',
    )),
    # Scripted Beast Shards use their reward actors
    # Unmapped fallback routes stay out of progression
    ('Beast Shard: Marrowmaw', area(
        1,
        'Mosslands - Moss Grotto',
    )),
    ('Beast Shard: Craggler', area(
        1,
        'Wormways - Bottom',
    )),
    ("Beast Shard: Pilgrim's Rest", area(
        1,
        "Far Fields - Pilgrim's Rest",
    )),
    ('Beast Shard: Memorium', area(
        2,
        'Outlying Citadel - Memorium',
    )),
    ('Beast Shard: Sprintmaster', area(
        3,
        'Far Fields - Sprintmaster',
    )),
    ("Memory Locket: Hunter's March", area(
        1,
        "Hunter's March - Trap",
        "Ability: Drifter's Cloak",
    )),
    ('Memory Locket: Greymoor', area(
        1,
        'Greymoor - Halfway House',
    )),
    ('Memory Locket: Halfway Home', area(
        2,
        'Greymoor - Halfway House',
        'Ability: Faydown Cloak',
    )),
    ('Memory Locket: Bellhart Shop', area(
        1,
        'Bellhart - Bellhart',
        'Event: Widow Defeated',
    )),
    ('Memory Locket: Bellhart Roof', area(
        1,
        'Bellhart - Bellhart',
        'Ancestral Art: Silk Soar',
    )),
    (
        'Memory Locket: Volatile Flintbeetles',
        _volatile_flintbeetle_act_one_requirement(
            crest=True,
            path_name='The Marrow - Toll',
        ),
    ),
    ('Memory Locket: Volatile Flintbeetles', area(
        3,
        'Mosslands - Bone Bottom',
    )),
    ('Memory Locket: The Marrow', area(
        1,
        'The Marrow - Toll',
        'Ancestral Art: Cling Grip',
    )),
    ('Memory Locket: Choral Chambers', area(
        2,
        'Choral Chambers - Grand Bellway',
    )),
    ('Memory Locket: Wormways', area(1, 'Wormways - Bottom')),
    ('Memory Locket: Blasted Steps', area(
        1,
        'Blasted Steps - Bellway',
        'Ancestral Art: Cling Grip',
    )),
    ('Memory Locket: Underworks', area(
        2,
        'Underworks - Confession Toll',
    )),
    ('Memory Locket: Whispering Vaults', area(
        2,
        'Outlying Citadel - Library',
        'Ancestral Art: Cling Grip',
    )),
    ('Memory Locket: Bilewater West', area(
        1,
        'Bilewater - Bellway',
        'Ancestral Art: Cling Grip',
        'Ancestral Art: Swift Step',
    )),
    ('Memory Locket: Deep Docks', area(
        2,
        'Deep Docks - Lower',
        'Ancestral Art: Cling Grip',
    )),
    ('Memory Locket: Bilewater East', area(
        2,
        'Bilewater - Corpse Sack Chamber',
    )),
    ('Memory Locket: The Slab', area(
        2,
        'The Slab - Bellway',
        'Ancestral Art: Cling Grip',
    )),
    ('Memory Locket: Memorium', area(
        2,
        'Outlying Citadel - Memorium',
        'Ability: Faydown Cloak',
    )),
    ('Memory Locket: Far Fields (Act 3)', area(
        3,
        'Far Fields - Karmelita',
        'Ancestral Art: Silk Soar',
    )),
    ('Memory Locket: Sands of Karak', area(
        2,
        'Sands of Karak - Sands of Karak',
        'Ancestral Art: Clawline',
    )),

    ('Craftmetal: Bone Bottom Shop', area(1, 'Mosslands - Bone Bottom')),
    # This Bone_07 source is in Lower Pogo, beyond the Shooting Gallery
    ('Craftmetal: The Marrow', area(
        1,
        'The Marrow - Shooting Gallery',
    )),
    ('Craftmetal: Deep Docks', area(1, 'Deep Docks - Toll')),
    ('Craftmetal: Blasted Steps', area(
        1,
        'Blasted Steps - Bellway',
        'Ancestral Art: Cling Grip',
    )),
    ('Craftmetal: Underworks', area(2, 'Underworks - Whiteward')),
    ('Craftmetal: Putrified Ducts', area(
        2,
        'Putrified Ducts - Huntress',
        'Ability: Faydown Cloak',
    )),
    ('Craftmetal: Wisp Thicket', area(
        2,
        'Greymoor - Wisp Thicket',
        'Ancestral Art: Cling Grip',
        'Ability: Faydown Cloak',
    )),
    ('Craftmetal: Songclave Shop', area(
        2,
        'Choral Chambers - Songclave',
        'Event: Wandering Merchant Rescued',
    )),

    ('Mossberry: Moss Grotto #1', area(
        1,
        'Mosslands - Moss Grotto',
        crest=False,
    )),
    ('Mossberry: Moss Grotto #2', area(
        1,
        'Mosslands - Moss Grotto',
        crest=False,
    )),
    ('Mossberry: Bone Bottom', area(1, 'Mosslands - Bone Bottom')),
    ('Mossberry: Bonegrave', area(1, 'Mosslands - Bonegrave')),
    ('Mossberry: Weavenest Atla', area(1, 'Weavenest - Atla')),
    ('Mossberry: Memorium', area(
        2,
        'Outlying Citadel - Memorium',
    )),

    # The first three Shell Flowers need Drifter's Cloak, the last three need Cling Grip
    # Swift Step is still needed when entering Shellwood by Bellway
    ('Pollip Heart: Shellwood #1', area(
        1,
        'Shellwood - Overgrown West',
        SWIFT_STEP_ITEM,
        "Ability: Drifter's Cloak",
    )),
    ('Pollip Heart: Shellwood #2', area(
        1,
        'Shellwood - Overgrown West',
        SWIFT_STEP_ITEM,
        "Ability: Drifter's Cloak",
    )),
    ('Pollip Heart: Shellwood #3', area(
        1,
        'Shellwood - Central Toll',
        SWIFT_STEP_ITEM,
        "Ability: Drifter's Cloak",
    )),
    ('Pollip Heart: Shellwood #4', area(
        1,
        'Shellwood - Greyroot',
        SWIFT_STEP_ITEM,
        "Ability: Drifter's Cloak",
        'Ancestral Art: Cling Grip',
    )),
    ('Pollip Heart: Shellwood #5', area(
        1,
        'Shellwood - Greyroot',
        SWIFT_STEP_ITEM,
        "Ability: Drifter's Cloak",
        'Ancestral Art: Cling Grip',
    )),
    ('Pollip Heart: Shellwood #6', area(
        1,
        'Shellwood - Overgrown West',
        SWIFT_STEP_ITEM,
        "Ability: Drifter's Cloak",
        'Ancestral Art: Cling Grip',
    )),

    ('Silkeater: Deep Docks', area(2, 'Deep Docks - Lower')),
    # The cocoon west of Halfway Home needs the Cling Grip tower climb
    ('Silkeater: Greymoor', area(
        1,
        'Greymoor - Halfway House',
        'Ancestral Art: Cling Grip',
    )),
    ('Silkeater: Blasted Steps', area(
        1,
        'Blasted Steps - Bellway',
    )),
    ('Silkeater: Exhaust Organ', area(1, 'Bilewater - Exhaust Organ')),
    ('Silkeater: Choral Chambers West', area(
        2,
        'Choral Chambers - Grand Bellway',
        'Ancestral Art: Cling Grip',
    )),
    ('Silkeater: Choral Chambers East', area(
        2,
        'Choral Chambers - Below Dining',
        'Ancestral Art: Cling Grip',
    )),
    ('Silkeater: Whispering Vaults', area(
        2,
        'Outlying Citadel - Library',
        'Ancestral Art: Cling Grip',
    )),
    ('Silkeater: Whiteward', area(2, 'Underworks - Whiteward')),
    ('Silkeater: The Cradle', area(2, 'The Cradle - Terminus')),

    # Named, non-fungible keys and Craw Summons.
    ('Key of Apostate', area(2, 'Putrified Ducts - Huntress')),
    ('White Key', area(2, 'Choral Chambers - Songclave')),
    ("Surgeon's Key", area(
        2,
        'Underworks - Whiteward',
        'Ancestral Art: Clawline',
    )),
    ("Architect's Key", area(
        2,
        "Underworks - Architect's Shop",
    )),
    ('Craw Summons', req('Event: Craw Summons Obtained')),

    # Scrounge opens after Widow and tracks each relic deposit separately
    *(
        (
            location_name,
            area(
                1,
                'Bellhart - Bellhart',
                'Event: Widow Defeated',
                relic_item_name,
            ),
        )
        for location_name, relic_item_name
        in SCROUNGE_RELIC_ITEM_BY_TURN_IN_LOCATION.items()
    ),

    # Cardinius tracks each cylinder deposit separately, using the Library access rule
    *(
        (
            location_name,
            area(
                2,
                'Outlying Citadel - Library',
                cylinder_item_name,
            ),
        )
        for location_name, cylinder_item_name
        in CARDINIUS_CYLINDER_ITEM_BY_TURN_IN_LOCATION.items()
    ),

    # GOAL
    ('Goal', req(FINAL_GOAL_EVENT)),
    (
        'Deep Docks - Beast Shard',
        area(
            3,
            'Deep Docks - Diving Bell',
            'Ancestral Art: Clawline',
        ),
    ),
    (
        'Shellwood - Shard Bundle',
        area(
            1,
            'Shellwood - Greyroot',
            'Ancestral Art: Cling Grip',
        ),
    ),
    (
        "Wormways Shaft - Unheard Prayer's Rosary String",
        area(
            1,
            'Wormways Middle',
            'Ancestral Art: Cling Grip',
        ),
    ),
    *(
        (location_name, req(crest=False))
        for location_name in PLAYTEST_LOCATIONS
        if (
            location_name not in LOGIC_PASS_A_LOCATIONS
            and canonicalize_location_name(location_name)
            not in PROGRESSION_SAFE_CENSUS_LOCATIONS
            and canonicalize_location_name(location_name)
            not in TEMPORARILY_UNVERIFIED_KEY_OR_QUEST_LOCATIONS
        )
    ),
    *(
        (location_name, _minor_pickup_requirement(location_name))
        for location_name in ACTIVE_MINOR_PICKUP_LOCATION_NAMES
        if canonicalize_location_name(location_name)
        not in VERIFIED_MINOR_PICKUP_LOCATIONS
    ),
    *(
        (location_name, _minor_cache_requirement(location_name))
        for location_name in ACTIVE_MINOR_CACHE_LOCATION_NAMES
    ),
    *(
        (
            source.location_name,
            area(
                source.act_number,
                source.path_name,
                *(
                    ('Ancestral Art: Needolin',)
                    if source.requires_needolin
                    else ()
                ),
                crest=(
                    source.location_name
                    != "Moss Grotto - Shaman Storeroom Record"
                ),
            ),
        )
        for source in LORE_TABLET_SOURCES
    ),
    (
        'Moss Grotto - Rosary Cache',
        req(
            'Act: 1',
            'Path: Mosslands - Moss Grotto',
            any_of=SWIFT_STEP_OR_SPRINT_ITEMS,
            skip_tier=1,
            act='Act 1',
            path_name='Mosslands - Moss Grotto',
        ),
    ),
)
