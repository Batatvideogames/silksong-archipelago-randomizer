from __future__ import annotations
from ..locations import MASK_SHARD_LOCATION_NAMES, NEEDLE_UPGRADE_LOCATION_NAMES, PINMASTER_OIL_QUEST_LOCATION, QUEST_LOCATION_NAMES, SILK_HEART_LOCATION_NAMES, SPOOL_FRAGMENT_LOCATION_NAMES, canonicalize_location_name, location_data_table
from ..lore_tablets import LORE_TABLET_JUNK_ONLY_LOCATION_NAMES
from ..minor_caches import ACTIVE_MINOR_CACHE_LOCATION_NAMES
from ..minor_pickups import ACTIVE_MINOR_PICKUP_LOCATION_NAMES
from .graph import (
    BUGS_OF_PHARLOOM_REWARD_LOCATIONS,
    MAPPER_GRAPH_ENABLED,
    ROOM_GRAPH_CANONICAL_CHECK_NAMES,
    ROOM_GRAPH_QUARANTINED_CHECK_NAMES,
    SINNER_MISSING_BROTHER_COMMUNITY_EVENT_COMPILED,
    SINNER_MISSING_BROTHER_LOCATION,
    SINNER_ROAD_NON_COMMUNITY_FALLBACK_CHECK_NAMES,
    SINNER_ROAD_UNRESOLVED_COMMUNITY_CHECK_NAMES,
)
from .items import (
    CRAFTMETAL_PURCHASE_LOCATIONS,
    SHAKRA_MAP_LOCATIONS,
)

# Unmapped conditions keep these checks out of progression
_PLAYTEST_LOCATION_SOURCES: tuple[str, ...] = (
    'Pin Purchase: Bench',
    'Pin Purchase: Ventrica',
    'Pin Purchase: Bellway',
    'Pin Purchase: Vendor',
    'Relic Pickup: Weaver Totem Witch',
    'Relic Pickup: Psalm Cylinder Library Roof',
    'Relic Pickup: Bone Record Wisp Top',
    'Relic Pickup: Weaver Totem Bonetown_upper_room',
    'Relic Pickup: Librarian Melody Cylinder',
    'Relic Pickup: Seal Chit City Merchant',
    'Relic Pickup: Psalm Cylinder Ward',
    'Relic Pickup: Weaver Record Conductor',
    'Relic Pickup: Psalm Cylinder Librarian',
    'Relic Pickup: Psalm Cylinder Hang',
    'Relic Pickup: Seal Chit Ward Corpse',
    'Relic Pickup: Weaver Record Sprint_Challenge',
    'Relic Pickup: Psalm Cylinder Grindle',
    'Relic Pickup: Weaver Record Weave_08',
    'Relic Pickup: Bone Record Understore_Map_Room',
    'Relic Pickup: Bone Record Bone_East_14',
    'Relic Pickup: Seal Chit Aspid_01',
    'Relic Pickup: Seal Chit Silk Siphon',
    'Relic Pickup: Bone Record Greymoor_flooded_corridor',
    'Relic Pickup: Weaver Totem Slab_Bottom',
    'Relic Pickup: Ancient Egg Abyss Middle',
    'Bell Shrine Completion: bellShrineBoneForest',
    'Bell Shrine Completion: bellShrineWilds',
    'Bell Shrine Completion: bellShrineGreymoor',
    'Bell Shrine Completion: bellShrineShellwood',
    'Bell Shrine Completion: bellShrineBellhart',
    'Boss Completion: defeatedMossMother',
    'Boss Completion: skullKingKilled',
    'Boss Completion: defeatedBellBeast',
    'Boss Completion: defeatedAntQueen',
    'Boss Completion: defeatedSongGolem',
    'Boss Completion: defeatedDockForemen',
    'Boss Completion: defeatedVampireGnatBoss',
    'Boss Completion: defeatedCrowCourt',
    'Boss Completion: defeatedSplinterQueen',
    'Boss Completion: defeatedSeth',
    'Boss Completion: defeatedFlowerQueen',
    'Boss Completion: defeatedRoachkeeperChef',
    'Boss Completion: defeatedPhantom',
    'Boss Completion: DefeatedSwampShaman',
    'Boss Completion: defeatedCoralKing',
    'Boss Completion: defeatedLastJudge',
    'Boss Completion: defeatedGreyWarrior',
    'Boss Completion: defeatedFirstWeaver',
    'Boss Completion: defeatedBroodMother',
    'Boss Completion: defeatedTrobbio',
    'Boss Completion: defeatedTormentedTrobbio',
    'Boss Completion: defeatedCogworkDancers',
    'Boss Completion: defeatedLaceTower',
    'Boss Completion: defeatedSongChevalierBoss',
    'Boss Completion: defeatedWhiteCloverstag',
    'Boss Completion: defeatedCloverDancers',
    'Boss Completion: defeatedWispPyreEffigy',
    'Boss Completion: defeatedAntTrapper',
    'Boss Completion: defeatedCoralDrillerSolo',
    'Boss Completion: wardBossDefeated',
    'Boss Completion: defeatedZapCoreEnemy',
    'Boss Completion: spinnerDefeated',
    'Boss Completion: skullKingDefeated',
    'Crafting Kit Source: Forge Tool Kit',
    'Crafting Kit Source: Architect Tool Kit',
    'Crafting Kit Source: Grindle Tool Kit',
    'Crafting Kit Source: Crow Feathers',
)
PLAYTEST_LOCATIONS: tuple[str, ...] = tuple(
    canonicalize_location_name(location_name)
    for location_name in _PLAYTEST_LOCATION_SOURCES
)

# These routes are mapped well enough to hold progression
_LOGIC_PASS_A_LOCATION_SOURCES: tuple[str, ...] = (
    'Pin Purchase: Bench',
    'Pin Purchase: Ventrica',
    'Pin Purchase: Bellway',
    'Pin Purchase: Vendor',
    'Relic Pickup: Psalm Cylinder Library Roof',
    'Relic Pickup: Bone Record Wisp Top',
    'Relic Pickup: Weaver Totem Bonetown_upper_room',
    'Relic Pickup: Librarian Melody Cylinder',
    'Relic Pickup: Psalm Cylinder Ward',
    'Relic Pickup: Weaver Record Conductor',
    'Relic Pickup: Psalm Cylinder Librarian',
    'Relic Pickup: Psalm Cylinder Hang',
    'Relic Pickup: Weaver Record Sprint_Challenge',
    'Relic Pickup: Psalm Cylinder Grindle',
    'Relic Pickup: Weaver Record Weave_08',
    'Relic Pickup: Bone Record Understore_Map_Room',
    'Relic Pickup: Bone Record Bone_East_14',
    'Relic Pickup: Seal Chit Aspid_01',
    'Relic Pickup: Seal Chit Ward Corpse',
    'Relic Pickup: Seal Chit Silk Siphon',
    'Relic Pickup: Bone Record Greymoor_flooded_corridor',
    'Relic Pickup: Weaver Totem Slab_Bottom',
    'Relic Pickup: Ancient Egg Abyss Middle',
    'Bell Shrine Completion: bellShrineBoneForest',
    'Bell Shrine Completion: bellShrineWilds',
    'Bell Shrine Completion: bellShrineGreymoor',
    'Bell Shrine Completion: bellShrineShellwood',
    'Bell Shrine Completion: bellShrineBellhart',
    'Boss Completion: defeatedMossMother',
    'Boss Completion: defeatedBellBeast',
    'Boss Completion: defeatedSongGolem',
    'Boss Completion: defeatedDockForemen',
    'Boss Completion: defeatedVampireGnatBoss',
    'Boss Completion: defeatedSplinterQueen',
    'Boss Completion: defeatedSeth',
    'Boss Completion: defeatedAntQueen',
    'Boss Completion: defeatedCrowCourt',
    'Boss Completion: defeatedFlowerQueen',
    'Boss Completion: defeatedCoralKing',
    'Boss Completion: defeatedRoachkeeperChef',
    'Boss Completion: defeatedPhantom',
    'Boss Completion: DefeatedSwampShaman',
    'Boss Completion: defeatedLastJudge',
    'Boss Completion: defeatedGreyWarrior',
    'Boss Completion: defeatedFirstWeaver',
    'Boss Completion: defeatedTrobbio',
    'Boss Completion: defeatedTormentedTrobbio',
    'Boss Completion: defeatedCogworkDancers',
    'Boss Completion: defeatedLaceTower',
    'Boss Completion: defeatedWispPyreEffigy',
    'Boss Completion: wardBossDefeated',
    'Boss Completion: defeatedZapCoreEnemy',
    'Boss Completion: spinnerDefeated',
    'Boss Completion: skullKingDefeated',
    'Crafting Kit Source: Forge Tool Kit',
    'Crafting Kit Source: Architect Tool Kit',
    'Crafting Kit Source: Grindle Tool Kit',
)
LOGIC_PASS_A_LOCATIONS: tuple[str, ...] = tuple(
    canonicalize_location_name(location_name)
    for location_name in _LOGIC_PASS_A_LOCATION_SOURCES
)

# These quest checks can hold progression
_LOGIC_PASS_A_QUEST_LOCATION_SOURCES: tuple[str, ...] = (
    'Quest Completion: A Pinsmiths Tools',
    'Quest Completion: Belltown House Mid',
    'Quest Completion: Building Materials',
    'Quest Completion: Building Materials (Bridge)',
    'Quest Completion: Building Materials (Statue)',
    'Quest Completion: Courier Delivery Bonebottom',
    'Quest Completion: Courier Delivery Dustpens Slave',
    'Quest Completion: Courier Delivery Fixer',
    'Quest Completion: Courier Delivery Fleatopia',
    'Quest Completion: Courier Delivery Mask Maker',
    'Quest Completion: Courier Delivery Pilgrims Rest',
    'Quest Completion: Courier Delivery Songclave',
    'Quest Completion: Extractor Blue Worms',
    'Quest Completion: Fine Pins',
    'Quest Completion: Garmond Black Threaded',
    'Quest Completion: Great Gourmand',
    'Quest Completion: Journal',
    'Quest Completion: Mr Mushroom',
    'Quest Completion: Pilgrim Rags',
    'Quest Completion: Rock Rollers',
    'Quest Completion: Save City Merchant',
    'Quest Completion: Save City Merchant Bridge',
    'Quest Completion: Save Courier Short',
    'Quest Completion: Save Courier Tall',
    'Quest Completion: Save Sherma',
    'Quest Completion: Shiny Bell Goomba',
    'Quest Completion: Skull King',
    'Quest Completion: Song Pilgrim Cloaks',
    'Quest Completion: Songclave Donation 1',
    'Quest Completion: Songclave Donation 2',
    'Quest Completion: Steel Sentinel Pt2',
)
LOGIC_PASS_A_QUEST_LOCATIONS: tuple[str, ...] = tuple(
    location_name
    for location_name in (
        *(
            canonicalize_location_name(source_name)
            for source_name in _LOGIC_PASS_A_QUEST_LOCATION_SOURCES
        ),
        'Wish: Restoration of Bellhart',
    )
    if location_name in QUEST_LOCATION_NAMES
)

PROGRESSION_SAFE_QUEST_LOCATIONS: frozenset[str] = frozenset(
    (
        'Wish: Final Audience',
        'Wish: Pain, Anguish and Misery',
        'Wish: Fatal Resolve',
        'Wish: Restoration of Bellhart',
        'Wish: Bone Bottom Repairs',
        'Wish: A Lifesaving Bridge',
        'Wish: My Missing Courier',
        'Wish: Volatile Flintbeetles',
        'Wish: Balm for the Wounded',
        # Needs its quest chain, but cannot be permanently missed
        'Wish: An Icon of Hope',
        # The capture route reaches the Slab combat Arena.
        'Wish: Passing of the Age',
        "Wish: Queen's Egg",
        *(
            (SINNER_MISSING_BROTHER_LOCATION,)
            if SINNER_MISSING_BROTHER_COMMUNITY_EVENT_COMPILED
            else ()
        ),
    )
)
JUNK_ONLY_QUEST_LOCATIONS: frozenset[str] = (
    frozenset(QUEST_LOCATION_NAMES) - PROGRESSION_SAFE_QUEST_LOCATIONS
)

# Crawbug Clearing has a complete source and prerequisite route.
PROGRESSION_SAFE_CENSUS_LOCATIONS: frozenset[str] = frozenset(
    (
        canonicalize_location_name('Crafting Kit Source: Crow Feathers'),
    )
)

# Permanently missable rewards only hold filler or traps
ALWAYS_JUNK_ONLY_MISSABLE_LOCATIONS: frozenset[str] = frozenset(
    (
        'Boss: Skull Tyrant (Bone Bottom)',
        # These delivery wishes explicitly require the pre-Act-3 world.
        'Wish: Bone Bottom Supplies',
        "Wish: Pilgrim's Rest Supplies",
        # Unfinished collection Wishes are removed by the Act 3 conversion.
        'Wish: Garb of the Pilgrims',
        'Wish: The Terrible Tyrant',
        # Handing in Pale Oil before accepting the Wish can skip its completion flag
        "Wish: Pinmaster's Oil",
    )
)

TEMPORARILY_UNVERIFIED_SHARED_CHECK_LOCATIONS: frozenset[str] = frozenset()

# These checks still need key or quest rules before they can hold progression
TEMPORARILY_UNVERIFIED_KEY_OR_QUEST_LOCATIONS: frozenset[str] = frozenset(
    canonicalize_location_name(location_name)
    for location_name in (
        'Mask Shard: Dark Hearts',
        'Spider Strings',
        'Relic: Choral Commandment (Jubilana)',
        'Songclave Shop - Spool Fragment',
    )
)

# These pickups have complete access rules
HELD_MINOR_PICKUP_LOCATIONS: frozenset[str] = frozenset((
    'Underworks - Pristine Core',
))

VERIFIED_MINOR_PICKUP_LOCATIONS: frozenset[str] = (
    frozenset(
        canonicalize_location_name(location_name)
        for location_name in (
            'Deep Docks - Beast Shard',
            "Wormways Shaft - Unheard Prayer's Rosary String",
            'Shellwood - Shard Bundle',
        )
    )
    | (
        ROOM_GRAPH_CANONICAL_CHECK_NAMES
        & frozenset(
            canonicalize_location_name(name)
            for name in ACTIVE_MINOR_PICKUP_LOCATION_NAMES
        )
    )
) - HELD_MINOR_PICKUP_LOCATIONS

# These caches have mapped routes and can hold progression
MANUALLY_VERIFIED_MINOR_CACHE_LOCATIONS: frozenset[str] = frozenset(
    canonicalize_location_name(location_name)
    for location_name in (
        'Blasted Steps - Rosary Cache',
        'Moss Grotto - Rosary Cache',
        'Moss Grotto - Shell Shard Cache #1',
        'Moss Grotto - Shell Shard Cache #2',
        'Moss Grotto - Shell Shard Cache #5',
        'Moss Grotto - Shell Shard Cache #6',
        'Moss Grotto - Shell Shard Cache #7',
        'Shellwood - Shell Shard Cache #12',
        'Shell shard Cache: Outside Longpin 1',
        'Shell shard Cache: Outside Longpin 2',
        'Shell shard Cache: Outside Longpin 3',
        'The Marrow - Rosary Cache #1',
        'The Marrow - Rosary Cache #2',
        'The Marrow - Rosary Cache #3',
        'The Marrow - Rosary Cache #4',
        'The Marrow - Rosary Cache #5',
        'The Marrow - Rosary Cache #6',
        'The Marrow - Rosary Cache #7',
        'The Marrow - Rosary Cache #11',
        'The Marrow - Rosary Cache #12',
        'The Marrow - Rosary Cache #13',
        'The Marrow - Rosary Cache #14',
        'The Marrow - Rosary Cache #15',
        'The Marrow - Rosary Cache #16',
        'The Marrow - Shell Shard Cache #2',
        'The Marrow - Shell Shard Cache #3',
        'The Marrow - Shell Shard Cache #4',
        'The Marrow - Shell Shard Cache #5',
        'The Marrow - Shell Shard Cache #6',
        'The Marrow (Mosslands Passage) - Rosary Cache #1',
        'The Marrow (Mosslands Passage) - Rosary Cache #2',
        'Bone Bottom - Rosary Cache #4',
        'Bone Bottom - Rosary Cache #5',
        'Bone Bottom - Rosary Cache #8',
        'Bone Bottom - Rosary Cache #9',
        'Bonegrave - Rosary Cache #1',
        'Bonegrave - Rosary Cache #2',
        'Bonegrave - Rosary Cache #3',
        'Bonegrave - Rosary Cache #4',
        'Mosshome - Rosary Cache #1',
        'Mosshome - Rosary Cache #2',
        'Mosshome - Rosary Cache #3',
        'Mosshome - Rosary Cache #4',
        'Greymoor - flying rat stolen rosaries above the west tower entrance',
        'Greymoor - poor soul rosaries that were stolen by flying rats above the west tower entrance',
        'Greymoor - Rosary cache below a spike wheel',
        'Greymoor - hanging rosaries below scissor fucker',
        'Greymoor - the other hanging rosaries below scissor fucker',
        'Greymoor - that one rosary i hate in tiny platform to the right',
        'Greymoor - Secret dead bug rosaries near rat tunnel',
        'Greymoor - Shell Shard Cache next to the pit with with fat fuck',
        'Greymoor - The other Shell Shard Cache in the pit with the fat fuck',
        # Deep Docks #1-3 share Bone_East_13 and require Magma Bell.
        'Deep Docks - ouch my feet shell shard',
        'Deep Docks - floor is lava shell shard',
        'Deep Docks - ever heard of Firewalking? shell shard',
    )
) | (
    ROOM_GRAPH_CANONICAL_CHECK_NAMES
    & frozenset(
        canonicalize_location_name(name)
        for name in ACTIVE_MINOR_CACHE_LOCATION_NAMES
    )
)

ROOM_GRAPH_PROMOTED_FALLBACK_LOCATIONS: frozenset[str] = frozenset(canonicalize_location_name(name) for name in {
    "Architect's Key",
    'Blasted Steps - Map Purchase',
    'Blasted Steps - Memory Locket',
    'Boss: Voltvyrm',
    'Choral Chambers - Memory Locket',
    'Cogwork Wheel',
    'Crest: Architect',
    'Ecstasy of the End - Pale Oil',
    'Egg of Flealia',
    'Fleatopia - Tool Pouch',
    'Greymoor - Bellshrine',
    'Longclaw',
    'Sawtooth Circlet',
    'Sands of Karak - Map Purchase',
    'Sands of Karak - Memory Locket',
    'Scuttlebrace',
    "Sinner's Road - Map Purchase",
    'Silkshot (Twelfth Architect)',
    'Twelfth Architect - Crafting Kit',
    'Underworks (East) - Spool Fragment',
    'Underworks - Pristine Core',
    'Underworks - Shell Shard Cache #1',
    'Underworks - Shell Shard Cache #2',
    'Underworks - Shell Shard Cache #7',
    'Underworks - Shell Shard Cache #8',
    'Underworks - Shell Shard Cache #9',
    'Underworks - Shell Shard Cache #10',
    'Underworks - Shell Shard Cache #11',
    'Underworks - Shell Shard Cache #16',
    'Volt Filament',
    'Whispering Vaults - Shard Bundle',
    'Wish: Passing of the Age',
})

_LOGIC_PASS_A_PROGRESSION_CANDIDATES: frozenset[str] = frozenset(
    (
        *SHAKRA_MAP_LOCATIONS,
        *LOGIC_PASS_A_LOCATIONS,
        *PROGRESSION_SAFE_CENSUS_LOCATIONS,
        *PROGRESSION_SAFE_QUEST_LOCATIONS,
        *NEEDLE_UPGRADE_LOCATION_NAMES,
        *MASK_SHARD_LOCATION_NAMES,
        *SPOOL_FRAGMENT_LOCATION_NAMES,
        *SILK_HEART_LOCATION_NAMES,
        *CRAFTMETAL_PURCHASE_LOCATIONS,
        *MANUALLY_VERIFIED_MINOR_CACHE_LOCATIONS,
        *ROOM_GRAPH_CANONICAL_CHECK_NAMES,
    )
) - (
    ALWAYS_JUNK_ONLY_MISSABLE_LOCATIONS
    | TEMPORARILY_UNVERIFIED_SHARED_CHECK_LOCATIONS
    | TEMPORARILY_UNVERIFIED_KEY_OR_QUEST_LOCATIONS
    | (
        ROOM_GRAPH_QUARANTINED_CHECK_NAMES
        - ROOM_GRAPH_PROMOTED_FALLBACK_LOCATIONS
    )
    | SINNER_ROAD_UNRESOLVED_COMMUNITY_CHECK_NAMES
)

# Keep these checks out of progression until their missing conditions are mapped
UNVERIFIED_PROGRESSION_LOCATIONS: frozenset[str] = frozenset(
    canonicalize_location_name(location_name)
    for location_name in (
        # The area is mapped, but these checks still have unresolved access rules
        *(
            ROOM_GRAPH_QUARANTINED_CHECK_NAMES
            - ROOM_GRAPH_PROMOTED_FALLBACK_LOCATIONS
        ),
        # Can still lock its own required movement item during fill
        'Blasted Steps - Mask Shard',
        'Pimpillo',
        'Greymoor - Silkeater',
        'Boss: Skull Tyrant (Bone Bottom)',
        'Tool Unlock: Reserve Bind',
        'Relic: Bone Scroll (Wisp Thicket)',
        'Wisp Thicket - Mask Shard',
        'Map Purchase: The Cradle',
        'Map Pickup: Verdania',
        'Map Pickup: The Abyss',
        'Beastling Call',
        # Curvesickle still needs its local movement rules
        'Curvesickle',
        # Their minimum room traversal requirements are not represented.
        "Beast Shard: Pilgrim's Rest",
        'Beast Shard: Memorium',
        'Beast Shard: Sprintmaster',
        'Flea: Memorium - Huge Flea',
        *TEMPORARILY_UNVERIFIED_SHARED_CHECK_LOCATIONS,
        *TEMPORARILY_UNVERIFIED_KEY_OR_QUEST_LOCATIONS,
        *(
            location_name
            for location_name in PLAYTEST_LOCATIONS
            if (
                location_name not in LOGIC_PASS_A_LOCATIONS
                and canonicalize_location_name(location_name)
                not in PROGRESSION_SAFE_CENSUS_LOCATIONS
                and canonicalize_location_name(location_name)
                not in ROOM_GRAPH_CANONICAL_CHECK_NAMES
            )
        ),
        *(
            location_name
            for location_name in ACTIVE_MINOR_PICKUP_LOCATION_NAMES
            if location_name not in {
                'Moss Grotto - Frayed Rosary String',
                'The Marrow (Flea Caravan Passage) - Frayed Rosary String',
                *VERIFIED_MINOR_PICKUP_LOCATIONS,
            }
        ),
    )
)

# Quest checks with incomplete routes can only hold non-progression items
JUNK_ONLY_LOCATIONS: frozenset[str] = frozenset(
    canonicalize_location_name(location_name)
    for location_name in (
        *JUNK_ONLY_QUEST_LOCATIONS,
        *SINNER_ROAD_UNRESOLVED_COMMUNITY_CHECK_NAMES,
        *SINNER_ROAD_NON_COMMUNITY_FALLBACK_CHECK_NAMES,
        # These encounters still need access rules
        *HELD_MINOR_PICKUP_LOCATIONS,
        # These caches still need movement rules
        *(
            location_name
            for location_name in ACTIVE_MINOR_CACHE_LOCATION_NAMES
            if (
                canonicalize_location_name(location_name)
                not in MANUALLY_VERIFIED_MINOR_CACHE_LOCATIONS
            )
        ),
        *LORE_TABLET_JUNK_ONLY_LOCATION_NAMES,
    )
) | ALWAYS_JUNK_ONLY_MISSABLE_LOCATIONS

# These routes still need mapping, so their checks only hold filler or traps.
LOGIC_UNKNOWN_LOCATIONS: frozenset[str] = (
    UNVERIFIED_PROGRESSION_LOCATIONS | JUNK_ONLY_LOCATIONS
) - frozenset((PINMASTER_OIL_QUEST_LOCATION,))
if MAPPER_GRAPH_ENABLED:
    UNVERIFIED_PROGRESSION_LOCATIONS = ROOM_GRAPH_QUARANTINED_CHECK_NAMES
    JUNK_ONLY_LOCATIONS = frozenset(ALWAYS_JUNK_ONLY_MISSABLE_LOCATIONS & location_data_table.keys())
    LOGIC_UNKNOWN_LOCATIONS = UNVERIFIED_PROGRESSION_LOCATIONS

LOGIC_UNKNOWN_LOCATIONS -= BUGS_OF_PHARLOOM_REWARD_LOCATIONS

LOGIC_PASS_A_PROGRESSION_LOCATIONS: frozenset[str] = (
    _LOGIC_PASS_A_PROGRESSION_CANDIDATES - LOGIC_UNKNOWN_LOCATIONS - JUNK_ONLY_LOCATIONS
)


def is_logic_unknown_location(location_name: str) -> bool:
    """Return whether a check still has unresolved access logic."""

    return (
        canonicalize_location_name(location_name)
        in LOGIC_UNKNOWN_LOCATIONS
    )

# Map landmark with no checks or onward routes
ALLOWED_DEAD_PATHS: frozenset[str] = frozenset(
    ('Path: Shellwood - Chapel Exit',)
)
