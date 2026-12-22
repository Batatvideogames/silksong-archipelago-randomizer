from __future__ import annotations
from ..display_names import FLEA_ITEM_NAMES, clean_item_display_name
from ..eva import EVA_REWARDS
from ..locations import INDIVIDUAL_RELIC_TURN_IN_ITEM_NAMES, LOCATION_NAMES_BY_CATEGORY, canonicalize_location_name
from ..sea_of_sorrow import SEAFARER_ITEM
from types import MappingProxyType
from typing import Mapping

CREST_ITEMS: frozenset[str] = frozenset(
    (
        'Crest: Hunter',
        'Crest: Reaper',
        'Crest: Shaman',
        'Crest: Architect',
        'Crest: Wanderer',
        'Crest: Beast',
        'Crest: Witch',
        SEAFARER_ITEM,
    )
)
NON_ARCHITECT_CREST_ITEMS: frozenset[str] = frozenset(
    crest for crest in CREST_ITEMS
    if crest != 'Crest: Architect'
)
NON_SHAMAN_CREST_ITEMS: frozenset[str] = frozenset(
    crest for crest in CREST_ITEMS
    if crest != 'Crest: Shaman'
)
USABLE_SHARPDART_REQUIREMENT = 'Usable Sharpdart'
USABLE_RUNE_RAGE_REQUIREMENT = 'Usable Rune Rage'
USABLE_THREAD_STORM_REQUIREMENT = 'Usable Thread Storm'
USABLE_NEEDLE_PHIAL_REQUIREMENT = 'Usable Needle Phial'
USABLE_FLEA_BREW_REQUIREMENT = 'Usable Flea Brew'
USABLE_MAGMA_BELL_REQUIREMENT = 'Usable Magma Bell'
USABLE_SCUTTLEBRACE_REQUIREMENT = 'Usable Scuttlebrace'
USABLE_CINDRIL_LOADOUT_REQUIREMENT = 'Usable Cindril Loadout'
BROODFEAST_SEARED_TOOL_ITEMS: tuple[str, ...] = (
    'Tool: Flintslate',
    'Tool: Pimpillo',
    'Tool: Wispfire Lantern',
    'Tool: Voltvessels',
)
BROODFEAST_SHREDDED_TOOL_ITEMS: tuple[str, ...] = (
    'Tool: Sawtooth Circlet',
    'Tool: Cogwork Wheel',
    "Tool: Delver's Drill",
    'Tool: Conchcutter',
    'Crest: Beast',
    'Crest: Architect',
)
BROODFEAST_SKEWERED_TOOL_ITEMS: tuple[str, ...] = (
    'Tool: Sting Shard',
    'Tool: Longpin',
    'Tool: Needle Phial',
)
SPOOL_FRAGMENT_ITEM_NAMES = ('Spool Fragment',)
RED_TOOL_SLOT = 'Red'
BLUE_TOOL_SLOT = 'Blue'
YELLOW_TOOL_SLOT = 'Yellow'
TOOL_SLOT_COLORS: frozenset[str] = frozenset((
    RED_TOOL_SLOT,
    BLUE_TOOL_SLOT,
    YELLOW_TOOL_SLOT,
))
NATIVE_TOOL_SLOT_COUNTS_BY_CREST: Mapping[
    str,
    Mapping[str, int],
] = MappingProxyType({
    'Crest: Hunter': MappingProxyType({
        RED_TOOL_SLOT: 1,
        BLUE_TOOL_SLOT: 1,
        YELLOW_TOOL_SLOT: 1,
    }),
    'Crest: Reaper': MappingProxyType({
        RED_TOOL_SLOT: 1,
        BLUE_TOOL_SLOT: 1,
        YELLOW_TOOL_SLOT: 1,
    }),
    'Crest: Shaman': MappingProxyType({}),
    'Crest: Architect': MappingProxyType({
        RED_TOOL_SLOT: 3,
    }),
    'Crest: Wanderer': MappingProxyType({
        RED_TOOL_SLOT: 1,
        YELLOW_TOOL_SLOT: 2,
    }),
    'Crest: Beast': MappingProxyType({
        RED_TOOL_SLOT: 2,
    }),
    'Crest: Witch': MappingProxyType({
        RED_TOOL_SLOT: 1,
        BLUE_TOOL_SLOT: 1,
    }),
    SEAFARER_ITEM: MappingProxyType({
        RED_TOOL_SLOT: 1,
        BLUE_TOOL_SLOT: 1,
        YELLOW_TOOL_SLOT: 1,
    }),
})
NATIVE_TOOL_SLOT_COLORS_BY_CREST: Mapping[str, frozenset[str]] = (
    MappingProxyType({
        crest_item: frozenset(slot_counts)
        for crest_item, slot_counts
        in NATIVE_TOOL_SLOT_COUNTS_BY_CREST.items()
    })
)
RANDOMIZED_TOOL_SLOT_ITEMS_BY_COLOR_AND_CREST: Mapping[
    str,
    Mapping[str, tuple[str, ...]],
] = MappingProxyType({
    RED_TOOL_SLOT: MappingProxyType({
        'Crest: Hunter': (
            'Crest Slot: Hunter (Red 1)',
        ),
        'Crest: Reaper': (
            'Crest Slot: Reaper (Red 1)',
        ),
        'Crest: Witch': (
            'Crest Slot: Witch (Red 1)',
        ),
    }),
    BLUE_TOOL_SLOT: MappingProxyType({
        'Crest: Wanderer': (
            'Crest Slot: Wanderer (Blue 1)',
            'Crest Slot: Wanderer (Blue 2)',
        ),
        'Crest: Architect': (
            'Crest Slot: Architect (Blue 1)',
            'Crest Slot: Architect (Blue 2)',
        ),
        'Crest: Shaman': (
            'Crest Slot: Shaman (Blue 1)',
            'Crest Slot: Shaman (Blue 2)',
        ),
        'Crest: Hunter': (
            'Crest Slot: Hunter (Blue 1)',
        ),
        'Crest: Reaper': (
            'Crest Slot: Reaper (Blue 1)',
        ),
        'Crest: Witch': (
            'Crest Slot: Witch (Blue 1)',
            'Crest Slot: Witch (Blue 2)',
        ),
    }),
    YELLOW_TOOL_SLOT: MappingProxyType({
        'Crest: Beast': (
            'Crest Slot: Beast (Yellow 1)',
            'Crest Slot: Beast (Yellow 2)',
        ),
        'Crest: Architect': (
            'Crest Slot: Architect (Yellow 1)',
            'Crest Slot: Architect (Yellow 2)',
        ),
        'Crest: Hunter': (
            'Crest Slot: Hunter (Yellow 1)',
        ),
        'Crest: Reaper': (
            'Crest Slot: Reaper (Yellow 1)',
        ),
        'Crest: Wanderer': (
            'Crest Slot: Wanderer (Yellow 1)',
        ),
    }),
})
NATIVE_BLUE_SLOT_CREST_ITEMS: frozenset[str] = frozenset(
    crest_item
    for crest_item, slot_colors in NATIVE_TOOL_SLOT_COLORS_BY_CREST.items()
    if BLUE_TOOL_SLOT in slot_colors
)
RANDOMIZED_BLUE_SLOT_ITEMS_BY_CREST: Mapping[str, tuple[str, ...]] = (
    MappingProxyType({
        crest_item: slot_items
        for crest_item, slot_items
        in RANDOMIZED_TOOL_SLOT_ITEMS_BY_COLOR_AND_CREST[
            BLUE_TOOL_SLOT
        ].items()
        if not NATIVE_TOOL_SLOT_COUNTS_BY_CREST[crest_item].get(
            BLUE_TOOL_SLOT,
            0,
        )
    })
)
RANDOMIZED_BLUE_SLOT_ITEM_NAMES: frozenset[str] = frozenset(
    slot_item
    for slot_items in RANDOMIZED_BLUE_SLOT_ITEMS_BY_CREST.values()
    for slot_item in slot_items
)
NATIVE_YELLOW_SLOT_CREST_ITEMS: frozenset[str] = frozenset(
    crest_item
    for crest_item, slot_colors in NATIVE_TOOL_SLOT_COLORS_BY_CREST.items()
    if YELLOW_TOOL_SLOT in slot_colors
)
RANDOMIZED_YELLOW_SLOT_ITEMS_BY_CREST: Mapping[
    str,
    tuple[str, ...],
] = MappingProxyType({
    crest_item: slot_items
    for crest_item, slot_items
    in RANDOMIZED_TOOL_SLOT_ITEMS_BY_COLOR_AND_CREST[
        YELLOW_TOOL_SLOT
    ].items()
    if not NATIVE_TOOL_SLOT_COUNTS_BY_CREST[crest_item].get(
        YELLOW_TOOL_SLOT,
        0,
    )
})
ALL_RANDOMIZED_TOOL_SLOT_ITEM_NAMES: frozenset[str] = frozenset(
    slot_item
    for slot_items_by_crest
    in RANDOMIZED_TOOL_SLOT_ITEMS_BY_COLOR_AND_CREST.values()
    for slot_items in slot_items_by_crest.values()
    for slot_item in slot_items
)

SKILL_ITEMS: tuple[str, ...] = tuple(
    clean_item_display_name(name)
    for name in (
        'Ability: Faydown Cloak',
        'Ability: Needle Strike',
        'Ancestral Art: Silk Soar',
        'Ancestral Art: Cling Grip',
        "Ability: Drifter's Cloak",
        'Ancestral Art: Swift Step',
        'Ancestral Art: Clawline',
        'Item: Quill',
        'Ancestral Art: Needolin',
    )
)

CLOAK_REQUIRED_SKILL_ITEMS = frozenset({'Silk Soar', 'Clawline', 'Faydown Cloak', "Drifter's Cloak", 'Needolin', 'Needle Strike'})

SILK_HEART_ITEM = 'Progressive Silkheart'
SILK_RECOVERY_REQUIREMENT = 'Passive silk regeneration'
SWIFT_STEP_ITEM = 'Swift Step'
PROGRESSIVE_SWIFT_STEP_ITEM = 'Progressive Swift Step'
PROGRESSIVE_NEEDLE_UPGRADE_ITEM = 'Progressive Needle Upgrade'
PALE_OIL_ITEM = 'Pale Oil'
RUINED_TOOL_ITEM = 'Ruined Tool'
SIMPLE_KEY_WORMWAYS = 'Simple Key (Wormways)'
SIMPLE_KEY_DEEP_DOCKS = 'Simple Key (Deep Docks)'
SIMPLE_KEY_GREEN_PRINCE = 'Simple Key (Green Prince)'
SIMPLE_KEY_ROSARY_BANK = 'Simple Key (Rosary Bank)'
SIMPLE_KEY_ITEMS: tuple[str, ...] = (
    SIMPLE_KEY_WORMWAYS,
    SIMPLE_KEY_DEEP_DOCKS,
    SIMPLE_KEY_GREEN_PRINCE,
    SIMPLE_KEY_ROSARY_BANK,
)
MEMORY_LOCKET_ITEM = 'Memory Locket'
CREST_SLOT_LOCATION_NAMES: frozenset[str] = frozenset(
    name for name in LOCATION_NAMES_BY_CATEGORY['CrestSlot'] if name not in EVA_REWARDS
)
CRAFTMETAL_ITEM = 'Craftmetal'
MOSSBERRY_ITEM = 'Mossberry'
POLLIP_HEART_ITEM = 'Pollip Heart'
POLLIP_HEART_COUNT = 6
RITE_OF_REBIRTH_EVENT = 'Event: Rite of Rebirth Completed'
POLLIP_HEART_SOURCE_LOCATION_NAMES: tuple[str, ...] = tuple(
    LOCATION_NAMES_BY_CATEGORY['PollipHeart']
)
SILKEATER_ITEM = 'Silkeater'
KEY_OF_APOSTATE_ITEM = 'Key of Apostate'
WHITE_KEY_ITEM = 'White Key'
SURGEONS_KEY_ITEM = "Surgeon's Key"
ARCHITECTS_KEY_ITEM = "Architect's Key"
CRAW_SUMMONS_ITEM = 'Craw Summons'
CRAWFATHER_LOCATION = 'Boss: Crawfather'

# Relics become progression when their deposit checks are enabled
# Sacred Cylinder also counts for its melody
OPTION_DEPENDENT_PROGRESSION_ITEM_NAMES: frozenset[str] = frozenset(
    INDIVIDUAL_RELIC_TURN_IN_ITEM_NAMES
)

ROSARY_BANK_GATED_LOCATIONS: frozenset[str] = frozenset(
    canonicalize_location_name(location_name)
    for location_name in {
        'Rosary Cannon',
        'High Halls - Pale Rosary Necklace',
        *(f'High Halls - Rosary Cache #{index}' for index in range(1, 7)),
    }
)
RUINED_TOOL_REPAIR_LOCATIONS: tuple[str, ...] = tuple(canonicalize_location_name(name) for name in (
    'Silkshot (Forge Daughter)',
    'Silkshot (Twelfth Architect)',
    'Silkshot (Original)',
))

# Each purchase costs one Craftmetal
# Silkshot repairs refund ingredients until the last active repair, so together they cost one
# Loddie's free Bone_12 Tool Pouch is excluded
CRAFTMETAL_PURCHASE_LOCATIONS: frozenset[str] = frozenset(canonicalize_location_name(name) for name in {
    *RUINED_TOOL_REPAIR_LOCATIONS,
    'Pimpillo',
    'Cogwork Wheel',
    'Scuttlebrace',
    'Sawtooth Circlet',
    'Cogfly',
    'Sting Shard',
    'Magma Bell',
})
CRAFTMETAL_MAXIMUM_CONSUMPTION = (
    len(
        CRAFTMETAL_PURCHASE_LOCATIONS
        - frozenset(RUINED_TOOL_REPAIR_LOCATIONS)
    )
    + 1
)
# Running needs one progressive Swift Step, full dashing needs two
SWIFT_STEP_OR_SPRINT_ITEMS: tuple[str, ...] = ('Capability: Sprint',)
# Longpin and the three nearby shard caches share this movement rule
SHELLWOOD_LONGPIN_MOVEMENT_ITEMS: tuple[str, ...] = (
    'Ancestral Art: Swift Step',
    'Ability: Faydown Cloak',
    'Ancestral Art: Clawline',
)
SILK_HEART_TRAVERSAL_ITEMS: frozenset[str] = frozenset(
    (
        'Clawline',
        'Clawline (Left)',
        'Clawline (Right)',
        'Silk Soar',
        'Needolin',
    )
)
LOGIC_ITEM_DEPENDENCIES: Mapping[str, tuple[str, ...]] = {
    item_name: (SILK_RECOVERY_REQUIREMENT,)
    for item_name in SILK_HEART_TRAVERSAL_ITEMS
}

FLEA_ITEMS: tuple[str, ...] = FLEA_ITEM_NAMES

SHAKRA_MAP_ITEMS: tuple[str, ...] = (
    'Map: Mosslands',
    'Map: The Marrow',
    'Map: Deep Docks',
    'Map: Far Fields',
    'Map: Wormways',
    "Map: Hunter's March",
    'Map: Greymoor',
    'Map: Bellhart',
    'Map: Shellwood',
    'Map: Blasted Steps',
    "Map: Sinner's Road",
    'Map: Mount Fay',
    'Map: Sands of Karak',
    'Map: Bilewater',
)

SHAKRA_MAP_LOCATIONS: tuple[str, ...] = tuple(
    canonicalize_location_name(
        item_name.replace('Map: ', 'Map Purchase: ', 1)
    )
    for item_name in SHAKRA_MAP_ITEMS
)

TRAILS_END_REQUIREMENT_SHAKRA_STOCK = 'shakra_stock'
TRAILS_END_REQUIREMENT_OWNED_MAPS = 'owned_maps'
SUPPORTED_TRAILS_END_REQUIREMENTS = frozenset((
    TRAILS_END_REQUIREMENT_SHAKRA_STOCK,
    TRAILS_END_REQUIREMENT_OWNED_MAPS,
))

STATIC_MAP_ITEMS: tuple[str, ...] = (
    'Map: Weavenest Atla',
    'Map: Grand Gate',
    'Map: Underworks',
    'Map: Choral Chambers',
    'Map: Whispering Vaults',
    'Map: Whiteward',
    'Map: Cogwork Core',
    'Map: Memorium',
    'Map: High Halls',
    'Map: The Slab',
    'Map: Putrified Ducts',
    'Map: The Cradle',
    'Map: Verdania',
    'Map: The Abyss',
)

THREEFOLD_MELODY_ITEMS: tuple[str, ...] = (
    "Architect's Melody",
    "Conductor's Melody",
    "Vaultkeeper's Melody",
)

JUDGE_BELL_ITEMS: tuple[str, ...] = (
    'Bell: The Marrow',
    'Bell: Deep Docks',
    'Bell: Greymoor',
    'Bell: Shellwood',
    'Bell: Bellhart',
)

ACT_ORDER: tuple[str, ...] = ('Act 1', 'Act 2', 'Act 3')

PATH_ORDER: tuple[str, ...] = (
    'Mosslands - Moss Grotto', # Start area
    'Weavenest - Atla',
    'Mosslands - Ruined Chapel',
    'Mosslands - Bone Bottom',
    'Mosslands - Bonegrave',
    'Mosslands - Snail Shamans',
    'The Marrow - Mosshome Gate',
    'The Marrow - Toll',
    'The Marrow - Shooting Gallery',
    "Hunter's March - Trap",
    'Deep Docks - Toll', # Can't go west (blocked by lever)
    'Deep Docks - Forge',
    'Deep Docks - Lower',
    'Deep Docks - Bellshrine',
    'Deep Docks - Abyss Exit', # Act 3
    'Deep Docks - Sauna',
    'Deep Docks - Diving Bell',
    'Far Fields - Gated Toll', # Discarded, only a checkpoint that leads nowhere unless open
    'Far Fields - Bellway',
    "Far Fields - Pilgrim's Rest", # Inside Far Fields
    'Far Fields - Seamstress', # Air balloon
    'Far Fields - Sprintmaster', # Top east
    'Far Fields - Karmelita',
    'Weavenest - Cindril',
    'Wormways - Entrance',
    'Wormways - Bottom',
    'Wormways Middle',
    'Wormways - Plasmium Lab',
    'Shellwood - Bellshrine',
    'Shellwood - Overgrown West',
    'Shellwood - Chapel Exit',
    'Shellwood - Greyroot',
    'Bellhart - Bellhart',
    'Bellhart - Widow',
    'Greymoor - Halfway House',
    'Greymoor - Bellshrine',
    'Greymoor - Wisp Thicket',
    'Blasted Steps - Toll',
    'Blasted Steps - Pinstress',
    'Blasted Steps - Bellway',
    "Sinner's Road - Broken Toll",
    "Sinner's Road - Styx",
    'Bilewater - Bellway',
    'Bilewater - Bilehaven',
    'Bilewater - Exhaust Organ',
    'Bilewater - Twisted Bud', # Not a bench
    'Grand Gate', # Not a bench, at the elevator before collapse
    'Underworks - Broken Elevator', # Below Grand Gate
    'Underworks - Confession Toll',
    'Underworks - Twelfth Architect',
    "Underworks - Architect's Shop", # Not a bench, just avobe Twelfth Architect
    'Underworks - Whiteward',
    'Choral Chambers - Outside Underworks',
    'Choral Chambers - Below Dining',
    'Choral Chambers - Spa',
    'Choral Chambers - High Halls Entrance',
    'Choral Chambers - First Shrine',
    'Choral Chambers - Songclave',
    'Choral Chambers - Grand Bellway',
    'Outlying Citadel - Lower Cogwork Core',
    'Outlying Citadel - Cogwork Core',
    'Outlying Citadel - High Halls Ventrica',
    'Outlying Citadel - Memorium',
    'Outlying Citadel - Library',
    'Outlying Citadel - Sacred Vault',
    'Putrified Ducts - Bellway',
    'Putrified Ducts - Huntress',
    'Putrified Ducts - Fleatopia',
    'The Slab - Capture Event', # Abstract
    'The Slab - Bellway',
    'The Slab - Window',
    'Mount Fay - Shakra',
    'Mount Fay - Toll',
    'Mount Fay - Final Climb',
    'Mount Fay - Workbench',
    'Sands of Karak - Sands of Karak',
    'Sands of Karak - Coral Tower',
    'The Cradle - Terminus',
    'The Cradle - Surface Ascent',
    'Abyss - Void Tendrils',
    'Abyss - Escape',
    'Wardenfly Capture',
    # Bellways
    'Bellways',
    'Bellway - Deep Docks',
    'Bellway - Far Fields',
    'Bellway - Greymoor',
    'Bellway - Bellhart',
    'Bellway - Blasted Steps',
    'Bellway - Grand Bellway',
    'Bellway - The Slab',
    'Bellway - Shellwood',
    'Bellway - Bilewater',
    'Bellway - Putrified Ducts',
    # Ventrica
    'Ventrica',
    'Ventrica - Choral Chambers',
    'Ventrica - Underworks',
    'Ventrica - Grand Bellway',
    'Ventrica - High Halls',
    'Ventrica - Songclave',
    'Ventrica - Memorium',
)
