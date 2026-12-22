from __future__ import annotations
from .. import enemy_souls
from ..combat import build_requirements as build_combat_requirements
from ..directional_abilities import requirements as directional_requirements, split_requirement_counts
from ..eva import EVA_CREST_SLOTS, EVA_POINT, EVA_POINT_SOURCES
from ..room_graph import load_room_graph
from ..room_graph_logic import room_event_name, room_node_name
from ..wish_events import SILK_AND_SOUL_LACE_DEFEATED_ITEM, SILK_AND_SOUL_MANDATORY_EVENTS, SILK_AND_SOUL_MANDATORY_WISH_ITEM, SILK_AND_SOUL_WISH_HALF_POINT_ITEM, SILK_AND_SOUL_WISH_POINT_ITEM, SONGCLAVE_BOARD_COMPLETION_ITEM
from dataclasses import replace
from functools import lru_cache
from itertools import combinations
from types import MappingProxyType
from typing import Dict, Mapping
from .graph import (
    MAPPER_GRAPH_ENABLED,
    POLLIP_RITE_ROOM_NODE,
    ROOM_CHECK_REQUIREMENTS,
    ROOM_EVENT_REQUIREMENTS,
    ROOM_NODE_REQUIREMENTS,
    _get_pollip_rite_room_requirements,
)
from .items import (
    BROODFEAST_SEARED_TOOL_ITEMS,
    BROODFEAST_SHREDDED_TOOL_ITEMS,
    BROODFEAST_SKEWERED_TOOL_ITEMS,
    CREST_ITEMS,
    FLEA_ITEMS,
    JUDGE_BELL_ITEMS,
    MEMORY_LOCKET_ITEM,
    NON_SHAMAN_CREST_ITEMS,
    POLLIP_HEART_COUNT,
    PROGRESSIVE_NEEDLE_UPGRADE_ITEM,
    RITE_OF_REBIRTH_EVENT,
    SHAKRA_MAP_ITEMS,
    SHAKRA_MAP_LOCATIONS,
    SILK_HEART_ITEM,
    SILK_RECOVERY_REQUIREMENT,
    SIMPLE_KEY_DEEP_DOCKS,
    SIMPLE_KEY_WORMWAYS,
    SUPPORTED_TRAILS_END_REQUIREMENTS,
    SWIFT_STEP_OR_SPRINT_ITEMS,
    THREEFOLD_MELODY_ITEMS,
    TRAILS_END_REQUIREMENT_OWNED_MAPS,
    TRAILS_END_REQUIREMENT_SHAKRA_STOCK,
    USABLE_SHARPDART_REQUIREMENT,
    WHITE_KEY_ITEM,
)
from .loadouts import (
    EQUIPPED_COLORED_TOOL_REQUIREMENTS,
    EQUIPPED_SILK_SKILL_REQUIREMENTS,
    VANILLA_CREST_SLOT_COLORED_TOOL_REQUIREMENTS,
)
from .types import (
    LocationRequirement,
    area,
    item_count,
    req,
)

def _volatile_flintbeetle_act_one_requirement(
    *,
    crest: bool,
    path_name: str = '',
) -> LocationRequirement:
    """Reach every quest target before the Act 3 ground fallback."""

    return req(
        'Act: 1',
        room_event_name('event:mapper/559e7c1d-8a73-4246-956c-2b92014d6a6a'),
        crest=crest,
        act='Act 1',
        path_name=path_name,
    )


_BLASTED_STEPS_ACCESS_PATHS: tuple[str, ...] = (
    'Blasted Steps - Toll',
    'Blasted Steps - Pinstress',
    'Blasted Steps - Bellway',
)


def grindle_access(
    act_number: int,
    *additional_requirements: str,
) -> tuple[LocationRequirement, ...]:
    """Reach Grindle with Cling Grip and one of the two verified climbs."""

    return tuple(
        requirement
        for path_name in _BLASTED_STEPS_ACCESS_PATHS
        for requirement in (
            area(
                act_number,
                path_name,
                *additional_requirements,
                'Ancestral Art: Cling Grip',
                'Ancestral Art: Silk Soar',
                crest=False,
            ),
            area(
                act_number,
                path_name,
                *additional_requirements,
                'Ancestral Art: Cling Grip',
                'Ability: Faydown Cloak',
                crest=False,
            ),
        )
    )


def _void_mass_requirements() -> dict[str, tuple[LocationRequirement, ...]]:
    events = sorted('Room Event: ' + event.id
                    for room in load_room_graph().rooms for event in room.events
                    if event.id.startswith('event:mapper/reviewed:void-mass:'))
    return {'Void Masses: 12': (req(any_of=events, minimum_any_of=12, crest=False),)}


def _verdania_shard_requirements() -> dict[str, tuple[LocationRequirement, ...]]:
    events = {
        int(event.label.rsplit(' ', 1)[1]): 'Room Event: ' + event.id
        for room in load_room_graph().rooms if room.area_id == 'verdania'
        for event in room.events
        if event.label.casefold().startswith('verdania essence ')
    }
    if set(events) != set(range(1, 18)):
        raise ValueError('Verdania essence events are incomplete.')
    return {f"Verdania Shards: {minimum}":
            (req(any_of=tuple(events[index] for index in range(1, 18)), minimum_any_of=minimum, crest=False),)
            for minimum in range(1, 18)}


ACT_REQUIREMENTS: Dict[str, tuple[LocationRequirement, ...]] = {
    'Act: 1': (
        req(crest=False, silk_spear=False),
    ),
    'Act: 2': (
        req('Event: Act 2 Started', crest=False),
    ),
    'Act: 3': (
        req('Event: Act 3 Started', crest=False),
    ),
}

PATH_REQUIREMENTS: Dict[str, tuple[LocationRequirement, ...]] = {
    'Path: Mosslands - Moss Grotto': (
        req(crest=False),  # Starting area (only one not requiring crest)
        req('Path: Mosslands - Ruined Chapel'), # Route back
        req('Path: Mosslands - Bone Bottom'), # Route back
        req('Path: Weavenest - Atla', 'Ancestral Art: Needolin'), # Route back
    ),
    'Path: Weavenest - Atla': (
        req('Path: Mosslands - Moss Grotto', 'Ancestral Art: Needolin'),
    ),
    'Path: Mosslands - Ruined Chapel': (
        req('Path: Mosslands - Moss Grotto'),
    ),
    'Path: Mosslands - Bone Bottom': (
        req('Path: Mosslands - Moss Grotto'),
        req('Path: The Marrow - Toll'),
        req('Path: The Marrow - Mosshome Gate'),
        req('Path: Wormways - Bottom'),
        req('Path: Wormways - Plasmium Lab'),
        req('Path: Shellwood - Bellshrine'),
        req('Path: Blasted Steps - Toll'),
        req('Path: Blasted Steps - Bellway'),
    ),
    'Path: The Marrow - Mosshome Gate': (
        req('Path: Mosslands - Bone Bottom'),
        req('Path: Wormways - Entrance'),
    ),
    'Path: Mosslands - Bonegrave': (
        req('Path: Wormways - Bottom'),
        req(
            'Path: Mosslands - Bone Bottom',
            'Ancestral Art: Cling Grip',
        ),
    ),
    'Path: Mosslands - Snail Shamans': ( # Start of Act 3
        req('Path: Mosslands - Ruined Chapel', 'Path: Putrified Ducts - Fleatopia'),
    ),
    'Path: The Marrow - Toll': (
        req('Path: Mosslands - Bone Bottom'),
        req('Path: Deep Docks - Toll'), # One way
        req('Path: Deep Docks - Forge'), # One way
    ),
    'Path: The Marrow - Shooting Gallery': (
        req(
            'Path: The Marrow - Mosshome Gate',
            'Event: Bell Beast Defeated',
            silk_spear=True,
        ),
        req('Path: Bellhart - Bellhart', 'Ancestral Art: Cling Grip'),
    ),
    "Path: Hunter's March - Trap": (
        req('Path: The Marrow - Shooting Gallery'),
        # Can't be reached from Deep Docks - Toll (blocked by lever)
        # Can't be reached from Far Fields - Gated Toll (blocked by one way lever)
    ),
    'Path: Deep Docks - Toll': (
        req('Path: The Marrow - Shooting Gallery'),
        req("Path: Hunter's March - Trap"), # One way lever
        req('Path: Far Fields - Gated Toll'), # One way lever
        req('Path: Bellway - Deep Docks'), # Bellway
    ),
    'Path: Deep Docks - Forge': (
        req('Path: Deep Docks - Toll'),
        req('Path: Deep Docks - Abyss Exit'),
        # Path from Deep Docks - Bellshrine is blocked (one way lever)
    ),
    'Path: Deep Docks - Lower': (
        # Enter through the Simple Key door south of Forge Daughter
        # Clawline also reaches lower Deep Docks from Far Fields
        req('Path: Deep Docks - Forge', SIMPLE_KEY_DEEP_DOCKS),
        req('Path: Far Fields - Bellway', 'Ancestral Art: Clawline'),
    ),
    'Path: Deep Docks - Bellshrine': (
        req('Path: Deep Docks - Forge', any_of=('Ancestral Art: Swift Step', 'Ability: Faydown Cloak', 'Ancestral Art: Clawline')),
        # Path from the East is blocked by one way door that unlocks from the West
    ),
    'Path: Deep Docks - Abyss Exit': ( # ACT 3
        req('Path: Abyss - Escape', 'Ancestral Art: Silk Soar'), # Act 3
    ),
    'Path: Deep Docks - Diving Bell': ( # ACT 3
        req('Path: Deep Docks - Sauna', 'Act: 3'),
    ),
    'Path: Deep Docks - Sauna': ( # ACT 3
        req('Path: Mosslands - Snail Shamans'), # Logic requirement
        req('Path: Deep Docks - Diving Bell'),
    ),
    'Path: Far Fields - Gated Toll': (
        req('Path: Deep Docks - Toll'), # One way
        req('Path: Far Fields - Bellway', "Ability: Drifter's Cloak"),
        req('Path: Deep Docks - Bellshrine', 'Ancestral Art: Cling Grip', any_of=('Ancestral Art: Swift Step', 'Ability: Faydown Cloak', 'Ancestral Art: Clawline')),
        # Can't be reached from Far Fields - Pilgrim's Rest (one way lever)
    ),
    'Path: Far Fields - Bellway': (
        req("Path: Far Fields - Pilgrim's Rest"),
        req('Path: Far Fields - Seamstress', "Ability: Drifter's Cloak"),
        req('Path: Bellway - Far Fields'), # Bellway
    ),
    "Path: Far Fields - Pilgrim's Rest": (
        # Pilgrim's Rest and its Bellway are reachable before Drifter's Cloak
        req(
            'Path: Deep Docks - Bellshrine',
            'Ancestral Art: Swift Step',
        ),
        req('Path: Deep Docks - Bellshrine', 'Ancestral Art: Cling Grip', "Ability: Drifter's Cloak", any_of=('Ancestral Art: Swift Step', 'Ability: Faydown Cloak', 'Ancestral Art: Clawline')),
        req('Path: Far Fields - Seamstress', "Ability: Drifter's Cloak"),
        # Can't reach from Far Fields - Bellway (one way explosive)
        # Route from Greymoor - Bellshrine is blocked (one direction only)
        req('Path: Far Fields - Sprintmaster', 'Ability: Faydown Cloak', 'Ancestral Art: Clawline'),
    ),
    'Path: Far Fields - Sprintmaster': ( # Act 3 frontier
        req('Path: Far Fields - Karmelita'),
    ),
    'Path: Far Fields - Seamstress': (
        req('Path: Deep Docks - Bellshrine', any_of=('Ancestral Art: Swift Step', 'Ability: Faydown Cloak', 'Ancestral Art: Clawline')),
        req('Path: Weavenest - Cindril', 'Ancestral Art: Needolin'),
        req('Path: Far Fields - Bellway', 'Ancestral Art: Swift Step'),
    ),
    'Path: Far Fields - Karmelita': (
        # The hidden route starts at Karmelita's statue in Hunter's March.
        req(
            'Act: 3',
            "Path: Hunter's March - Trap",
            'Ancestral Art: Silk Soar',
        ),
    ),
    'Path: Weavenest - Cindril': ( # Requires Needolin
        req('Path: Far Fields - Seamstress', 'Ancestral Art: Needolin', any_of=('Ancestral Art: Swift Step', 'Ability: Faydown Cloak', 'Ancestral Art: Clawline')),
    ),
    # Vendor Pins only need the vestibule
    # The Wormways Map and Flea need Pebb's Simple Key, with its price handled by currency rules
    'Path: Wormways - Entrance': (
        req(
            'Path: The Marrow - Mosshome Gate',
            any_of=(
                'Crest: Beast',
                *SWIFT_STEP_OR_SPRINT_ITEMS,
                "Ability: Drifter's Cloak",
                'Ability: Faydown Cloak',
            ),
        ),
        req('Path: Wormways - Bottom', SIMPLE_KEY_WORMWAYS),
    ),
    'Path: Wormways - Bottom': (
        req(
            'Path: Wormways - Entrance',
            SIMPLE_KEY_WORMWAYS,
            any_of=SWIFT_STEP_OR_SPRINT_ITEMS,
        ),
        req('Path: Mosslands - Bone Bottom', 'Ancestral Art: Silk Soar'),
        req(
            'Path: Wormways Middle',
            any_of=(
                *SWIFT_STEP_OR_SPRINT_ITEMS,
                'Ability: Faydown Cloak',
                'Ancestral Art: Clawline',
            ),
        ),
    ),
    'Path: Wormways Middle': (
        req(
            'Path: Wormways - Bottom',
            any_of=(
                *SWIFT_STEP_OR_SPRINT_ITEMS,
                'Ability: Faydown Cloak',
                'Ancestral Art: Clawline',
            ),
        ),
    ),
    'Path: Wormways - Plasmium Lab': (
        req('Path: Wormways Middle', 'Ancestral Art: Cling Grip'),
    ),
    'Path: Shellwood - Overgrown West': (
        req('Room Node: shellwood/shellwood-03#top', crest=False),
    ),
    'Path: Shellwood - Bellshrine': (
        req('Room Node: shellwood/bellshrine-03#room', crest=False),
    ),
    'Path: Shellwood - Chapel Exit': (
        req('Room Node: shellwood/shellwood-25#right-corridor', crest=False),
    ),
    'Path: Shellwood - Greyroot': (
        req('Room Node: shellwood/room-witch#room', crest=False),
    ),
    'Path: Bellhart - Bellhart': (
        req('Room Node: bellhart/belltown#ground-level', crest=False),
    ),
    'Path: Bellhart - Widow': (
        req('Room Node: bellhart/belltown-shrine#arena', crest=False),
    ),
    'Path: Greymoor - Halfway House': (
        req('Path: Bellhart - Bellhart'),
        req('Path: Greymoor - Bellshrine', any_of=('Ancestral Art: Cling Grip', 'Ancestral Art: Swift Step', 'Ability: Faydown Cloak')),
        req('Room Node: greymoor/greymoor-03#bottom', crest=False),
        req(
            'Room Node: the-marrow/the-marrow-flea-caravan#main-area',
            crest=False,
            item_counts=(item_count(5, *FLEA_ITEMS),),
        ),
        # Path from Greymoor - Bellshrine blocked (one way door)
    ),
    'Path: Greymoor - Bellshrine': (
        req('Path: Greymoor - Halfway House', any_of=('Ancestral Art: Cling Grip', "Ability: Drifter's Cloak")),
        # Far Fields uses Drifter's Cloak wind, without Cling Grip
        req("Path: Far Fields - Pilgrim's Rest", "Ability: Drifter's Cloak"),
        # Path from Sinner's Road - Styx blocked (one way wall)
    ),
    'Path: Greymoor - Wisp Thicket': (
        req('Room Node: wisp-thicket/wisp-thicket-bench#bottom', crest=False),
    ),
    'Path: Blasted Steps - Toll': (
        req('Path: Blasted Steps - Bellway', 'Ancestral Art: Cling Grip', any_of=('Ancestral Art: Swift Step', 'Ability: Faydown Cloak', 'Ancestral Art: Clawline')),
        req(
            'Path: Blasted Steps - Pinstress',
            'Ancestral Art: Cling Grip',
            'Ancestral Art: Swift Step',
            any_of=(
                "Ability: Drifter's Cloak",
                'Ability: Faydown Cloak',
                'Ancestral Art: Clawline',
            ),
        ),
        req('Path: Shellwood - Overgrown West', 'Ancestral Art: Cling Grip'),
    ),
    'Path: Blasted Steps - Pinstress': (
        req('Path: Blasted Steps - Bellway', 'Ancestral Art: Cling Grip', any_of=('Ancestral Art: Swift Step', 'Ability: Faydown Cloak', 'Ancestral Art: Clawline')),
        req('Path: Blasted Steps - Toll', 'Ancestral Art: Cling Grip', any_of=('Ancestral Art: Swift Step', 'Ability: Faydown Cloak', 'Ancestral Art: Clawline')),
    ),
    'Path: Blasted Steps - Bellway': (
        req('Path: Blasted Steps - Toll', 'Ancestral Art: Cling Grip', any_of=('Ancestral Art: Swift Step', 'Ability: Faydown Cloak', 'Ancestral Art: Clawline')),
        req('Path: Blasted Steps - Pinstress', 'Ancestral Art: Cling Grip', any_of=('Ancestral Art: Swift Step', 'Ability: Faydown Cloak', 'Ancestral Art: Clawline')),
        req('Path: Sands of Karak - Sands of Karak', 'Ancestral Art: Clawline'),
        req('Path: Bellway - Blasted Steps'), # Bellway
    ),
    "Path: Sinner's Road - Broken Toll": (
        req(
            room_node_name("sinner-s-road/sinner-s-road-entrance#room"),
            crest=False,
        ),
        req('Path: Bilewater - Exhaust Organ', 'Ancestral Art: Cling Grip', 'Ancestral Art: Swift Step', 'Ancestral Art: Needolin'),
    ),
    "Path: Sinner's Road - Styx": (
        req("Path: Sinner's Road - Broken Toll", 'Ancestral Art: Cling Grip'),
        req('Path: Bilewater - Bellway', 'Ancestral Art: Cling Grip', 'Ancestral Art: Swift Step'),
    ),
    'Path: Bilewater - Bellway': (
        req("Path: Sinner's Road - Styx", 'Ancestral Art: Cling Grip', 'Ancestral Art: Swift Step'),
        req('Path: Bilewater - Bilehaven', 'Ability: Faydown Cloak'),
        # The Vaults entrance drops into Twisted Bud, whose gate opens into Bilewater
        req('Path: Bilewater - Twisted Bud'),
        req('Path: Bellway - Bilewater'), # Bellway
    ),
    'Path: Bilewater - Bilehaven': (
        req('Path: Bilewater - Bellway', 'Ability: Faydown Cloak', 'Ancestral Art: Cling Grip'),
    ),
    'Path: Bilewater - Exhaust Organ': ( # Require Needolin for Mist
        req("Path: Sinner's Road - Broken Toll", 'Ancestral Art: Cling Grip', 'Ancestral Art: Swift Step', 'Ancestral Art: Needolin'),
        req('Path: Bilewater - Bellway', 'Ancestral Art: Cling Grip', 'Ancestral Art: Swift Step', 'Ancestral Art: Needolin'),
    ),
    'Path: Bilewater - Twisted Bud': (
        req(
            'Path: Outlying Citadel - Library',
            'Ancestral Art: Clawline',
            'Ancestral Art: Swift Step',
            'Ancestral Art: Cling Grip',
        ),
    ),
    'Path: Grand Gate': (
        req('Event: Act 2 Started', 'Event: Last Judge Defeated'),
        req('Path: Choral Chambers - Below Dining'),
        req('Path: Underworks - Broken Elevator', 'Ancestral Art: Silk Soar'),
    ),
    'Path: Underworks - Broken Elevator': (
        req('Path: Grand Gate'),
        req('Event: Act 2 Started', 'Path: Greymoor - Wisp Thicket', 'Ancestral Art: Cling Grip', 'Ancestral Art: Swift Step', 'Ability: Faydown Cloak'),
        req('Path: Underworks - Confession Toll'),
    ),
    'Path: Underworks - Confession Toll': (
        req('Path: Underworks - Broken Elevator', 'Ancestral Art: Cling Grip'),
        # The bridge opens from eastern Underworks via Whiteward or the post-Trobbio lift
        req('Path: Underworks - Twelfth Architect', 'Ancestral Art: Cling Grip'),
        req('Path: Choral Chambers - Outside Underworks', 'Ancestral Art: Cling Grip'),
        req('Path: Ventrica', 'Path: Ventrica - Underworks'), # Ventrica
    ),
    'Path: Underworks - Twelfth Architect': (
        req("Path: Underworks - Architect's Shop"),
        # The Cauldron must be reachable before its Clawline reward
        # Whiteward needs Cling Grip, or the Vaults lift works after Trobbio
        req('Path: Underworks - Whiteward', 'Ancestral Art: Cling Grip'),
        req('Event: Act 2 Started', 'Event: Trobbio Defeated'),
    ),
    "Path: Underworks - Architect's Shop": (
        req('Path: Underworks - Twelfth Architect', any_of=('Ancestral Art: Clawline', 'Ability: Faydown Cloak')),
    ),
    # Whiteward's lower Choral Chambers lift consumes the named White Key.
    'Path: Underworks - Whiteward': (
        req('Event: Whiteward Elevator Unlocked'),
    ),
    'Path: Choral Chambers - Outside Underworks': (
        req('Path: Underworks - Confession Toll', 'Ancestral Art: Cling Grip'),
        req('Path: Grand Gate', 'Ancestral Art: Cling Grip'),
        req('Path: Choral Chambers - Below Dining'),
    ),
    'Path: Choral Chambers - Below Dining': (
        req('Path: Choral Chambers - Outside Underworks'),
        req('Path: Choral Chambers - Grand Bellway'),
        req('Path: Grand Gate'),
        req('Path: Choral Chambers - First Shrine'),
        req('Path: Choral Chambers - High Halls Entrance', 'Ancestral Art: Clawline'),
    ),
    'Path: Choral Chambers - Spa': (
        req('Path: Choral Chambers - Below Dining'),
        # The Choral-side Slab route begins at the bridge's right node.
        req(room_node_name("the-slab/slab-bridge#right")),
        req('Path: Ventrica', 'Path: Ventrica - Choral Chambers'), # Ventrica
    ),
    'Path: Choral Chambers - High Halls Entrance': (
        req('Path: Choral Chambers - Below Dining', 'Ancestral Art: Clawline'),
        # The Choral approach reaches Dancers before the Clawline-gated High Halls
        req('Path: Choral Chambers - First Shrine', 'Ancestral Art: Cling Grip'),
        req('Path: Outlying Citadel - High Halls Ventrica', 'Ancestral Art: Clawline'),
    ),
    'Path: Choral Chambers - First Shrine': (
        req('Path: Choral Chambers - Below Dining'),
        req('Path: Choral Chambers - Grand Bellway'),
        req('Path: Choral Chambers - Songclave'),
        req('Path: Choral Chambers - High Halls Entrance', 'Ancestral Art: Clawline'),
    ),
    'Path: Choral Chambers - Songclave': (
        req('Path: Choral Chambers - First Shrine'),
        # The shortcut opens from inside the Vaults after its arena
        # Songclave cannot open it from the other side
        req(
            'Path: Outlying Citadel - Library',
            'Ancestral Art: Cling Grip',
        ),
        req('Path: Outlying Citadel - Memorium', 'Ability: Faydown Cloak'),
        req('Path: Outlying Citadel - Sacred Vault', 'Ancestral Art: Cling Grip', 'Ancestral Art: Clawline'),
        req('Path: Ventrica', 'Path: Ventrica - Songclave'), # Ventrica
    ),
    'Path: Choral Chambers - Grand Bellway': (
        req('Event: Act 2 Started'),
        req('Path: Choral Chambers - First Shrine'),
        req('Path: Choral Chambers - Below Dining'),
        req('Path: Bellway - Grand Bellway'), # Bellway
        req('Path: Ventrica', 'Path: Ventrica - Grand Bellway'), # Ventrica
    ),
    'Path: Outlying Citadel - Lower Cogwork Core': (
        req('Event: Cogwork Dancers Defeated'),
    ),
    # Keep the lower Core -> Vaults -> Trobbio route open before Clawline
    'Path: Outlying Citadel - Cogwork Core': (
        req('Path: Outlying Citadel - Lower Cogwork Core', 'Ancestral Art: Clawline'),
        req('Path: Outlying Citadel - High Halls Ventrica', 'Ancestral Art: Clawline'),
        req('Path: Outlying Citadel - Sacred Vault', 'Ancestral Art: Cling Grip', 'Ancestral Art: Clawline'),
    ),
    'Path: Outlying Citadel - High Halls Ventrica': (
        req('Path: Choral Chambers - High Halls Entrance', 'Ancestral Art: Clawline'),
        req('Path: Outlying Citadel - Cogwork Core', 'Ancestral Art: Clawline'),
        req('Path: Ventrica', 'Path: Ventrica - High Halls'), # Ventrica
    ),
    'Path: Outlying Citadel - Memorium': (
        req('Path: Choral Chambers - Songclave', 'Ability: Faydown Cloak'),
        req(room_node_name("putrified-ducts/putrified-ducts-entrance#entrance")),
        req('Path: Ventrica', 'Path: Ventrica - Memorium'), # Ventrica
    ),
    'Path: Outlying Citadel - Library': (
        req('Path: Outlying Citadel - Lower Cogwork Core', 'Ancestral Art: Cling Grip'),
        req('Path: Outlying Citadel - Sacred Vault', 'Ancestral Art: Cling Grip', 'Ancestral Art: Clawline'),
    ),
    'Path: Outlying Citadel - Sacred Vault': (
        req('Path: Outlying Citadel - Cogwork Core', 'Ancestral Art: Cling Grip', 'Ancestral Art: Clawline'),
        req('Path: Outlying Citadel - Library', 'Ancestral Art: Cling Grip', 'Ancestral Art: Clawline'),
        req('Path: Choral Chambers - Songclave', 'Ancestral Art: Cling Grip', 'Ancestral Art: Clawline'),
    ),
    'Path: Putrified Ducts - Bellway': (
        req(room_node_name("putrified-ducts/putrified-ducts-bellway#bellway")),
    ),
    'Path: Putrified Ducts - Huntress': (
        req(room_node_name("putrified-ducts/huntress#room")),
    ),
    'Path: Putrified Ducts - Fleatopia': (
        req(
            room_node_name("putrified-ducts/fleatopia#fleatopia"),
            'Event: Last Judge Defeated',
            item_counts=(item_count(22, *FLEA_ITEMS),),
        ),
    ),
    'Path: The Slab - Capture Event': (
        # Uses access to the Key of Apostate pickup, without requiring capture
        req('Path: Putrified Ducts - Huntress'),
    ),
    'Path: The Slab - Bellway': (
        req(room_node_name("the-slab/slab-bellway#bellway")),
    ),
    'Path: The Slab - Window': (
        req(room_node_name("the-slab/slab-window#left")),
    ),
    'Path: Mount Fay - Shakra': (
        # Clawline reaches Shakra's camp, but climbing farther needs Drifter's Cloak
        req('Path: The Slab - Bellway', 'Ancestral Art: Clawline'),
        req('Path: Mount Fay - Toll', 'Ancestral Art: Clawline', "Ability: Drifter's Cloak"),
        req('Path: Mount Fay - Workbench'),
        req('Path: Mount Fay - Final Climb'),
    ),
    'Path: Mount Fay - Toll': (
        req(
            'Path: Mount Fay - Shakra',
            'Ancestral Art: Clawline',
            "Ability: Drifter's Cloak",
        ),
    ),
    'Path: Mount Fay - Final Climb': (
        req('Path: Mount Fay - Toll', 'Ancestral Art: Clawline', "Ability: Drifter's Cloak"),
        req('Path: Mount Fay - Workbench'),
    ),
    'Path: Mount Fay - Workbench': (
        req('Path: Mount Fay - Final Climb', 'Ancestral Art: Clawline', "Ability: Drifter's Cloak"),
    ),
    'Path: Sands of Karak - Sands of Karak': (
        req('Path: Blasted Steps - Pinstress', 'Ancestral Art: Clawline'),
    ),
    'Path: Sands of Karak - Coral Tower': (
        req('Path: Sands of Karak - Sands of Karak', 'Ancestral Art: Clawline'),
        req('Path: Sands of Karak - Sands of Karak', 'Ancestral Art: Silk Soar', 'Ancestral Art: Needolin'),
    ),
    'Path: The Cradle - Terminus': (
        req('Event: Cradle Opened'),
        req('Path: The Cradle - Surface Ascent', 'Ancestral Art: Silk Soar', 'Ancestral Art: Clawline'),
        req('Path: Ventrica'),
    ),
    'Path: The Cradle - Surface Ascent': (
        req('Path: The Cradle - Terminus', 'Ancestral Art: Silk Soar', 'Ancestral Art: Clawline'),
        req('Path: Outlying Citadel - Cogwork Core', 'Ancestral Art: Silk Soar', 'Ancestral Art: Clawline'),
    ),
    'Path: Abyss - Void Tendrils': (
        req('Path: Deep Docks - Diving Bell'),
    ),
    'Path: Abyss - Escape': (
        # Every Abyss escape route passes through this one-way gauntlet
        req(
            "Option: Proficient Movement",
            'Path: Abyss - Void Tendrils',
            'Ancestral Art: Silk Soar',
            "Ability: Drifter's Cloak",
            'Ancestral Art: Cling Grip',
            'Ability: Faydown Cloak',
        ),
        req(
            'Path: Abyss - Void Tendrils',
            'Ancestral Art: Silk Soar',
            "Ability: Drifter's Cloak",
            'Ancestral Art: Cling Grip',
            'Ability: Faydown Cloak',
            'Ancestral Art: Clawline',
        ),
    ),
    'Path: Wardenfly Capture': (
        req('Ancestral Art: Cling Grip', 'Event: Bell Beast Defeated', crest=False),
    ),
    # Bellways
    'Path: Bellways': (
        # Bellways need Bell Beast freed, even if the booths were bought earlier
        req('Event: Bell Beast Defeated', crest=False),
    ),
    'Path: Bellway - Deep Docks': (
        req('Path: Bellways', 'Bellway: Deep Docks'),
    ),
    'Path: Bellway - Far Fields': (
        req('Path: Bellways', 'Bellway: Far Fields'),
    ),
    'Path: Bellway - Greymoor': (
        req('Path: Bellways', 'Bellway: Greymoor'),
    ),
    'Path: Bellway - Bellhart': (
        req('Path: Bellways', 'Bellway: Bellhart'),
    ),
    'Path: Bellway - Blasted Steps': (
        req('Path: Bellways', 'Bellway: Blasted Steps'),
    ),
    'Path: Bellway - Grand Bellway': (
        req('Path: Bellways', 'Bellway: Grand Bellway'),
    ),
    'Path: Bellway - The Slab': (
        req('Path: Bellways', 'Bellway: The Slab'),
    ),
    'Path: Bellway - Shellwood': (
        req('Path: Bellways', 'Bellway: Shellwood'),
    ),
    'Path: Bellway - Bilewater': (
        req('Path: Bellways', 'Bellway: Bilewater'),
    ),
    'Path: Bellway - Putrified Ducts': (
        req('Path: Bellways', 'Bellway: Putrified Ducts'),
    ),
    # Ventrica
    'Path: Ventrica': (
        req('Path: Choral Chambers - Spa'),
        req('Path: Underworks - Confession Toll'),
        req('Path: Choral Chambers - Grand Bellway'),
        req('Path: Outlying Citadel - High Halls Ventrica'),
        # The station is the First Shrine, one floor above Songclave.
        req('Path: Choral Chambers - First Shrine'),
        req('Path: Outlying Citadel - Memorium'),
    ),
    'Path: Ventrica - Choral Chambers': (
        req('Path: Ventrica', 'Ventrica: Choral Chambers'),
    ),
    'Path: Ventrica - Underworks': (
        req('Path: Ventrica', 'Ventrica: Underworks'),
    ),
    'Path: Ventrica - Grand Bellway': (
        req('Path: Ventrica', 'Ventrica: Grand Bellway'),
    ),
    'Path: Ventrica - High Halls': (
        req('Path: Ventrica', 'Ventrica: High Halls'),
    ),
    'Path: Ventrica - Songclave': (
        req('Path: Ventrica', 'Ventrica: Songclave'),
    ),
    'Path: Ventrica - Memorium': (
        req('Path: Ventrica', 'Ventrica: Memorium'),
    ),
}

ACT_ONE_GOAL_EVENT = 'Event: Act 2 Started'
ACT_TWO_GOAL_EVENT = 'Event: Grand Mother Silk Defeated'
CURSED_ENDING_GOAL_EVENT = 'Event: Cursed Ending'
FINAL_GOAL_EVENT = 'Event: Lost Lace Defeated'
FLEA_HUNT_GOAL_KEY = 'flea_hunt'
DEFAULT_FLEA_HUNT_GOAL_COUNT = 30
MIN_FLEA_HUNT_GOAL_COUNT = 1
MAX_FLEA_HUNT_GOAL_COUNT = 30
GOAL_EVENT_BY_KEY: Mapping[str, str] = {
    'act_1': ACT_ONE_GOAL_EVENT,
    'act_2': ACT_TWO_GOAL_EVENT,
    'act_3': FINAL_GOAL_EVENT,
    'cursed_ending': CURSED_ENDING_GOAL_EVENT,
}


def normalize_trails_end_requirement(mode: str) -> str:
    """Check that the chosen Trail's End requirement is supported."""

    normalized = str(mode or '').strip().lower()
    if normalized not in SUPPORTED_TRAILS_END_REQUIREMENTS:
        raise ValueError(
            f"Unknown Trail's End requirement: {mode!r}"
        )
    return normalized


@lru_cache(maxsize=2)
def get_trails_end_map_requirements(mode: str = TRAILS_END_REQUIREMENT_SHAKRA_STOCK):
    mode = normalize_trails_end_requirement(mode)
    if mode == TRAILS_END_REQUIREMENT_OWNED_MAPS:
        return (req(*SHAKRA_MAP_ITEMS, crest=False),)
    return (req(crest=False, required_locations=SHAKRA_MAP_LOCATIONS),)


@lru_cache(maxsize=2)
def get_trails_end_requirements(
    mode: str = TRAILS_END_REQUIREMENT_SHAKRA_STOCK,
) -> tuple[LocationRequirement, ...]:
    normalize_trails_end_requirement(mode)
    return (
        req(
            'Room Event: event:mapper/12bb5519-6e56-48c3-b0e1-5e937bcbd48a',
            crest=False,
        ),
    )

# Story actions become available once their prerequisites are reachable
LAST_JUDGE_ROOM_EVENT = room_event_name(
    'event:blasted-steps/last-judge-arena/last-judge-defeated'
)


EVENT_REQUIREMENTS: Dict[str, tuple[LocationRequirement, ...]] = {
    "Event: Ordinary Silk Blockades Cleared": (
        req("Room Event: event:mapper/95f1f75b-e452-4709-9fbc-ad8785ac520a", crest=False),
    ),
    'Event: Rite of the Pollip Completed': (
        req(POLLIP_RITE_ROOM_NODE, crest=False),
    ),
    RITE_OF_REBIRTH_EVENT: (
        req(
            POLLIP_RITE_ROOM_NODE,
            'Event: Widow Defeated',
            crest=False,
        ),
    ),
    # The tools and Flea share the Craw Lake gauntlet route
    'Event: Craw Lake Cleared': (
        req(
            'Path: Greymoor - Bellshrine',
            "Ability: Drifter's Cloak",
            crest=False,
        ),
    ),
    'Event: Fourth Chorus Defeated': (
        req(
            'Path: Far Fields - Bellway',
            'Event: Flexile Spines Completed',
            crest=False,
        ),
    ),
    # Flexile Spines uses farmable Common Spines
    # Its hasBrolly flag starts Fourth Chorus even if the cloak is elsewhere
    'Event: Flexile Spines Completed': (
        req(
            'Path: Far Fields - Seamstress',
            crest=False,
        ),
    ),
    # These Wishes use farmable resources, so only their routes and prerequisites matter
    'Event: Bone Bottom Repairs Completed': (
        req(
            'Path: Mosslands - Bone Bottom',
            'Event: Bell Beast Defeated',
            crest=False,
        ),
    ),
    'Event: Lifesaving Bridge Completed': (
        req(
            'Event: Bone Bottom Repairs Completed',
            'Event: Widow Defeated',
            crest=False,
        ),
        req(
            'Event: Bone Bottom Repairs Completed',
            'Path: Greymoor - Halfway House',
            crest=False,
        ),
    ),
    'Event: Other Courier Delivery Completed': (
        area(
            1,
            'Mosslands - Bone Bottom',
            'Path: Bellhart - Bellhart',
            'Event: Bell Beast Defeated',
            'Event: Missing Brother Rescued',
        ),
        area(
            3,
            'Mosslands - Bone Bottom',
            'Path: Bellhart - Bellhart',
        ),
        area(
            2,
            'Putrified Ducts - Fleatopia',
            'Path: Bellhart - Bellhart',
            'Event: Missing Brother Rescued',
            item_counts=(item_count(22, *FLEA_ITEMS),),
        ),
        area(
            1,
            "Far Fields - Pilgrim's Rest",
            'Path: Bellhart - Bellhart',
            'Event: Missing Brother Rescued',
        ),
        area(
            2,
            'Choral Chambers - Songclave',
            'Path: Bellhart - Bellhart',
            'Event: Missing Brother Rescued',
        ),
        area(
            3,
            'Choral Chambers - Songclave',
            'Path: Bellhart - Bellhart',
        ),
    ),
    'Event: Queen\'s Egg Delivered': (
        req(
            'Path: Bellhart - Bellhart',
            'Event: Missing Brother Rescued',
            'Event: Other Courier Delivery Completed',
            room_node_name(
                'sinner-s-road/sinner-s-road-styx-room#right'
            ),
            crest=False,
        ),
    ),
    'Event: Fine Pins Completed': (
        req(
            'Path: Choral Chambers - First Shrine',
            'Path: Choral Chambers - Songclave',
            crest=False,
        ),
    ),
    'Event: Building Up Songclave Completed': (
        req(
            'Path: Choral Chambers - First Shrine',
            'Path: Choral Chambers - Songclave',
            crest=False,
        ),
    ),
    'Event: Wandering Merchant Rescued': (
        req(
            'Path: Choral Chambers - Below Dining',
            'Path: Choral Chambers - Songclave',
            crest=False,
        ),
    ),
    'Event: Missing Courier Rescued': (
        req(
            # Bellhart Wishwall starts the search and Aspid_01 has the rescue
            # The Shellwood clues are optional
            'Event: Widow Defeated',
            'Path: Bellhart - Bellhart',
            'Path: Mosslands - Bone Bottom',
            crest=False,
        ),
    ),
    'Event: Missing Brother Rescued': (
        req(
            'Event: Missing Courier Rescued',
            "Path: Sinner's Road - Broken Toll",
            # One vanilla activation route is an active Songclave.
            'Path: Choral Chambers - Songclave',
            crest=False,
        ),
        req(
            'Event: Missing Courier Rescued',
            "Path: Sinner's Road - Broken Toll",
            # Accepting Great Taste by the First Shrine also works
            'Path: Choral Chambers - First Shrine',
            crest=False,
        ),
    ),
    'Event: Balm for the Wounded Completed': (
        req(
            # Meeting Sherma in Songclave and visiting Whiteward starts the Ward_09 rescue
            'Path: Choral Chambers - Songclave',
            'Path: Underworks - Whiteward',
            crest=False,
        ),
    ),
    'Event: Cloaks of the Choir Completed': (
        req(
            'Event: Building Up Songclave Completed',
            'Event: Fine Pins Completed',
            'Path: Choral Chambers - First Shrine',
            'Path: Choral Chambers - Songclave',
            crest=False,
        ),
    ),
    'Event: Strengthening Songclave Completed': (
        req(
            # Donation 2 needs Donation 1 and three other early Enclave Wishes
            'Event: Building Up Songclave Completed',
            'Path: Choral Chambers - Songclave',
            crest=False,
            item_counts=(
                item_count(4, SONGCLAVE_BOARD_COMPLETION_ITEM),
            ),
        ),
    ),
    'Event: Whiteward Elevator Unlocked': (
        req(
            'Path: Choral Chambers - First Shrine',
            WHITE_KEY_ITEM,
            crest=False,
        ),
    ),
    'Event: Elegy of the Deep Learned': (
        req(
            'Elegy of the Deep',
            'Ancestral Art: Needolin',
            crest=False,
        ),
    ),
    'Event: Shrine Guardian Seth Defeated': (
        req(
            'Act: 3',
            'Path: Grand Gate',
            'Ancestral Art: Silk Soar',
            crest=False,
        ),
    ),
    'Event: Craw Summons Obtained': (
        req(
            'Act: 3',
            'Path: Mosslands - Ruined Chapel',
            'Event: Craw Lake Cleared',
            any_of=(
                'Path: Bellhart - Bellhart',
                'Path: Bilewater - Bellway',
                'Path: Far Fields - Bellway',
                'Path: Shellwood - Overgrown West',
                "Path: Sinner's Road - Styx",
                'Path: Greymoor - Wisp Thicket',
            ),
            crest=False,
        ),
    ),
    'Event: Cogwork Dancers Defeated': (
        req(
            'Path: Choral Chambers - High Halls Entrance',
            crest=False,
        ),
    ),
    'Event: Trobbio Defeated': (
        req(
            'Path: Outlying Citadel - Library',
            crest=False,
        ),
    ),
    'Event: Tormented Trobbio Defeated': (
        area(
            3,
            'Outlying Citadel - Library',
            'Progressive Claw Mirror',
            'Ancestral Art: Silk Soar',
        ),
    ),
    'Event: Five Bellshrines Rung': (
        req(
            *JUDGE_BELL_ITEMS,
            crest=False,
        ),
    ),
    'Event: Last Judge Defeated': (
        req(
            LAST_JUDGE_ROOM_EVENT,
            crest=False,
        ),
    ),
    'Event: Phantom Defeated': (
        req(
            'Path: Bilewater - Exhaust Organ',
            'Ancestral Art: Needolin',
            crest=False,
        ),
    ),
    'Event: Act 2 Started': (
        req(
            'Room Node: grand-gate/grand-bridge#room',
            crest=False,
        ),
        req(
            'Room Node: choral-chambers/grand-bellway#base',
            crest=False,
        ),
    ),
    'Event: Threefold Melody Learned': (
        req(
            'Event: Act 2 Started',
            *THREEFOLD_MELODY_ITEMS,
            'Ancestral Art: Clawline',
            'Ancestral Art: Needolin',
            crest=False,
        ),
    ),
    'Event: Cradle Opened': (
        req(
            'Event: Threefold Melody Learned',
            'Path: Outlying Citadel - Cogwork Core',
            'Ancestral Art: Cling Grip',
            'Ancestral Art: Clawline',
            crest=False,
        ),
    ),
    ACT_TWO_GOAL_EVENT: (
        req(
            'Event: Cradle Opened',
            'Path: The Cradle - Terminus',
            crest=False,
        ),
    ),
    CURSED_ENDING_GOAL_EVENT: (
        req(
            ACT_TWO_GOAL_EVENT,
            'Path: Shellwood - Greyroot',
            'Twisted Bud',
            crest=False,
        ),
    ),
    # owned_maps makes Trail's End require the 14 map items instead of shop access
    "Trail's End Maps": get_trails_end_map_requirements(),
    'Event: Trail\'s End Completed': get_trails_end_requirements(),
    'Event: Bellhart Full House Conversation': (
        req('Path: Bellhart - Bellhart', crest=False),
    ),
    'Event: Silk and Soul Offered': tuple(
        req(
            'Event: Act 2 Started',
            'Path: Putrified Ducts - Fleatopia',
            'Room Event: event:mapper/reviewed:caravan-reached-fleatopia',
            'Path: Choral Chambers - Songclave',
            'Event: Bellhart Full House Conversation',
            "Event: Trail's End Completed",
            'Ability: Faydown Cloak',
            SILK_AND_SOUL_LACE_DEFEATED_ITEM,
            crest=False,
            item_counts=tuple(
                count_requirement
                for count_requirement in (
                    item_count(
                        len(SILK_AND_SOUL_MANDATORY_EVENTS),
                        SILK_AND_SOUL_MANDATORY_WISH_ITEM,
                    ),
                    item_count(
                        full_point_count,
                        SILK_AND_SOUL_WISH_POINT_ITEM,
                    ),
                    (
                        item_count(
                            half_point_count,
                            SILK_AND_SOUL_WISH_HALF_POINT_ITEM,
                        )
                        if half_point_count
                        else None
                    ),
                )
                if count_requirement is not None
            ),
        )
        # The target is 17 points, with six delivery Wishes worth half a point each
        # Only even half-point thresholds change how many full Wishes are needed
        for full_point_count, half_point_count in (
            (17, 0),
            (16, 2),
            (15, 4),
            (14, 6),
        )
    ),
    'Event: Silk and Soul Completed': (
        req('Event: Silk and Soul Offered', 'Maiden Soul', 'Hermit Soul', 'Seeker Soul', 'Tool: Snare Setter', crest=False),
    ),
    'Event: Grand Mother Silk Snared': (
        req(
            'Event: Silk and Soul Completed',
            room_node_name('the-cradle/act2-gms-arena#arena')
            if MAPPER_GRAPH_ENABLED else 'Path: The Cradle - Terminus',
            'Combat: Grand Mother Silk',
            'Ancestral Art: Needolin',
            crest=False,
        ),
    ),
    'Event: Act 3 Started': (
        req('Event: Grand Mother Silk Snared', crest=False),
    ),
    'Event: Three Old Hearts Awakened': tuple(
        req(
            'Act: 3',
            'Path: Abyss - Escape',
            *hearts,
            'Path: Mosslands - Snail Shamans',
            'Ancestral Art: Needolin',
            'Ancestral Art: Silk Soar',
            crest=False,
        )
        for hearts in combinations(('Pollen Heart', "Hunter's Heart", 'Encrusted Heart', 'Conjoined Heart'), 3)
    ),
    'Event: Everbloom Obtained': (
        req(
            'Event: Three Old Hearts Awakened',
            'Path: Mosslands - Snail Shamans',
            crest=False,
        ),
    ),
    FINAL_GOAL_EVENT: (
        req(
            'Event: Everbloom Obtained',
            'Path: Deep Docks - Diving Bell',
            'Path: Abyss - Void Tendrils',
            'Ancestral Art: Silk Soar',
        ),
    ),
}

class _VersionedRequirementMap(
    dict[str, tuple[LocationRequirement, ...]]
):
    """Track graph mutations so cached reachability stays valid."""

    revision: int = 0

    def __init__(self, *args, **kwargs) -> None:
        super().__init__(*args, **kwargs)
        self.revision = 0

    def __setitem__(self, key, value) -> None:
        super().__setitem__(key, value)
        self.revision += 1

    def __delitem__(self, key) -> None:
        super().__delitem__(key)
        self.revision += 1

    def clear(self) -> None:
        if self:
            super().clear()
            self.revision += 1

    def pop(self, key, *default):
        contained_key = key in self
        value = super().pop(key, *default)
        if contained_key:
            self.revision += 1
        return value

    def popitem(self):
        value = super().popitem()
        self.revision += 1
        return value

    def setdefault(self, key, default=None):
        if key in self:
            return self[key]
        value = super().setdefault(key, default)
        self.revision += 1
        return value

    def update(self, *args, **kwargs) -> None:
        if args or kwargs:
            super().update(*args, **kwargs)
            self.revision += 1

    def __ior__(self, other):
        super().__ior__(other)
        self.revision += 1
        return self


LEDGE_GRAB_CAPABILITY_REQUIREMENT = 'Capability: Ledge Grab'
SWIM_CAPABILITY_REQUIREMENT = 'Capability: Swim'
INNATE_CAPABILITY_REQUIREMENTS = {
    LEDGE_GRAB_CAPABILITY_REQUIREMENT: (req(crest=False),),
    SWIM_CAPABILITY_REQUIREMENT: (req(crest=False),),
}
RANDOMIZED_INNATE_CAPABILITY_REQUIREMENTS = {
    LEDGE_GRAB_CAPABILITY_REQUIREMENT: (
        req('Ledge Grab', crest=False),
    ),
    SWIM_CAPABILITY_REQUIREMENT: (
        req('Swim', crest=False),
    ),
}

if MAPPER_GRAPH_ENABLED:
    EVENT_REQUIREMENTS[RITE_OF_REBIRTH_EVENT] = (
        req(POLLIP_RITE_ROOM_NODE, 'Event: Widow Defeated', 'Event: Mapper Rebirth Started', crest=False),
    )
    EVENT_REQUIREMENTS['Event: Everbloom Obtained'] = (
        req(room_event_name('event:mapper/owned/everbloom'), crest=False),
    )
    EVENT_REQUIREMENTS['Event: Shrine Guardian Seth Defeated'] = (
        req(room_event_name('event:mapper/d3ccc449-7545-469b-abb9-596a597df834'), crest=False),
    )

PROFICIENT_COMBAT_REQUIREMENT = "Option: Proficient Combat"
PROFICIENT_COMBAT_REQUIREMENTS = (req(crest=False),)

@lru_cache(maxsize=2)
def eva_point_requirements(randomized_slots: bool):
    result = {
        source: (req(crest, *((slot,) if slot else ()), crest=False),)
        for source, crest, slot in EVA_POINT_SOURCES
    }
    for points in (12, 20, 27, 32):
        name = f'Event: Eva {points} Points'
        if randomized_slots:
            result[name] = (req(crest=False, item_counts=(item_count(points, EVA_POINT),)),)
        else:
            result[name] = tuple(
                req(*crests, crest=False, item_counts=(
                    (item_count(points - free, MEMORY_LOCKET_ITEM),) if points > free else ()
                ))
                for size in range(1, len(EVA_CREST_SLOTS) + 1)
                for crests in combinations(EVA_CREST_SLOTS, size)
                for free, locked in ((
                    sum(EVA_CREST_SLOTS[crest][0] for crest in crests),
                    sum(len(EVA_CREST_SLOTS[crest][1]) for crest in crests),
                ),)
                if free + locked >= points
            )
    return MappingProxyType(result)


EVENT_REQUIREMENTS.update({
    'Event: Hunt Combat Ready': (
        req(PROFICIENT_COMBAT_REQUIREMENT, crest=False),
        req('Ancestral Art: Swift Step', 'Ability: Faydown Cloak', item_counts=(item_count(3, 'Progressive Needle Upgrade'),)),
    ),
    'Event: Volatile Flintbeetles Completed': (
        _volatile_flintbeetle_act_one_requirement(crest=True),
    ),
    "Event: Pinmaster's Oil Completed": ROOM_CHECK_REQUIREMENTS["Wish: Pinmaster's Oil"],
    "Event: Pinmaster's Oil Point Earned": (
        req("Event: Pinmaster's Oil Completed", crest=False),
        req(item_counts=(item_count(2, PROGRESSIVE_NEEDLE_UPGRADE_ITEM),), crest=False),
    ),
    'Event: Silver Bells Completed': ROOM_CHECK_REQUIREMENTS['Wish: Silver Bells'],
    'Event: The Terrible Tyrant Completed': (
        req(room_node_name('bone-bottom/bone-bottom-town#ground-level'),
            room_node_name('the-marrow/the-marrow-skull-tyrant-arena#room'),
            'Ancestral Art: Cling Grip', 'Combat: Skull Tyrant (Bone Bottom)'),
    ),
    'Event: Wailing Mother Completed': (
        req(room_node_name('the-slab/slab-arena#arena'),
            room_event_name('event:mapper/260cb049-e57d-4d5e-8b29-983c717b1af5'),
            'Event: Strengthening Songclave Completed', 'Path: Choral Chambers - Songclave',
            'Ancestral Art: Cling Grip', 'Ability: Faydown Cloak',
            'Combat: Broodmother', 'Combat: Broodmother Gauntlet'),
    ),
    'Event: Bugs of Pharloom Completed': (),
})


ABSTRACT_REQUIREMENTS = _VersionedRequirementMap(
    {
        PROFICIENT_COMBAT_REQUIREMENT: (),
        'Renewable Rosaries': (),
        'Capability: Bind': tuple(req(crest, crest=False) for crest in sorted(CREST_ITEMS)),
        "Option: Proficient Movement": (),
        "Option: Elite Ball Knowledge": (),
        **directional_requirements(req),
        "Option: Flea Brew Jump Logic": (),
        **{f"Technique: {technique} {tier}": ()
           for technique in ("Damage Boost", "Heal Stall", "Hazard Respawn", "Scuttlebrace", "Crest Pogo", "Naked Pogo", "Needle Strike", "Enemy Pogo", "Drill Crystal Pogo", 'Flea Brew Stall', 'Flintslate Stall', 'Plasmium Phial Stall', 'Voltvessels Stall', 'Smart Tool Usage', 'Smart Skill Usage', 'Silk Skill Stall', 'Shaman Scuttle Slide', "Delver's Drill Stall", 'Silkshot (Original) Stall', 'Voltvessel Water Pogo', 'Silk Soar Cancel')
           for tier in (1, 2, 3, 4)},
        "Capability: Has Any Map": tuple(req("Map: " + area, crest=False) for area in (
            "Mosslands", "The Marrow", "Deep Docks", "Far Fields", "Wormways", "Hunter's March",
            "Greymoor", "Bellhart", "Shellwood", "Blasted Steps", "Sinner's Road", "Mount Fay",
            "Sands of Karak", "Bilewater", "Weavenest Atla", "Grand Gate", "Underworks",
            "Choral Chambers", "Whispering Vaults", "Whiteward", "Cogwork Core", "Memorium",
            "High Halls", "The Slab", "Putrified Ducts", "The Cradle", "The Abyss", "Verdania",
        )),
        "Event: Selected Steel Soul Resting Sites Visited": (),
        "Option: Entrance Randomizer On": (),
        "Option: Entrance Randomizer Off": (req(crest=False),),
        "Option: Steel Soul On": (),
        "Option: Steel Soul Off": (req(crest=False),),
        "Option: Bellshrinesanity On": (),
        "Option: Bellshrinesanity Off": (req(crest=False),),
        **INNATE_CAPABILITY_REQUIREMENTS,
        **eva_point_requirements(True),
        **ACT_REQUIREMENTS,
        **EVENT_REQUIREMENTS,
        **PATH_REQUIREMENTS,
        **build_combat_requirements(req, item_count, CREST_ITEMS),
        **EQUIPPED_SILK_SKILL_REQUIREMENTS,
        **EQUIPPED_COLORED_TOOL_REQUIREMENTS,
        SILK_RECOVERY_REQUIREMENT: (
            req(crest=False, item_counts=(item_count(1, SILK_HEART_ITEM),)),
            req('Usable Weavelight', crest=False),
        ),
        **{
            f'Damage: {kind}': tuple(
                req(
                    f"Usable {name.removeprefix('Tool: ')}"
                    if name.startswith('Tool: ') else name,
                    crest=False,
                )
                for name in names
            )
            for kind, names in (
                ('Searing', BROODFEAST_SEARED_TOOL_ITEMS),
                ('Shredding', BROODFEAST_SHREDDED_TOOL_ITEMS),
                ('Skewering', BROODFEAST_SKEWERED_TOOL_ITEMS),
            )
        },
        **ROOM_NODE_REQUIREMENTS,
        # The room event replaces the old path-based Bell Beast event
        **ROOM_EVENT_REQUIREMENTS,
        **_verdania_shard_requirements(),
        **_void_mass_requirements(),
        "Pilgrim Shawls: 12": enemy_souls.pilgrim_shawl_requirements(),
    }
)

MAPPER_UNRESOLVED_LEGACY_REFERENCES: frozenset[str] = frozenset()
if MAPPER_GRAPH_ENABLED:
    MAPPER_UNRESOLVED_LEGACY_REFERENCES = frozenset(
        name
        for alternatives in ABSTRACT_REQUIREMENTS.values()
        for alternative in alternatives
        for name in (*alternative.all_of, *alternative.any_of)
        if name.startswith(('Room Node: ', 'Room Event: ')) and name not in ABSTRACT_REQUIREMENTS
    )
    ABSTRACT_REQUIREMENTS.update({name: () for name in MAPPER_UNRESOLVED_LEGACY_REFERENCES})

WARDENFLY_OPEN_BELLWAY_REQUIREMENTS = (
    req('Ancestral Art: Cling Grip', crest=False),
)

BONE_BOTTOM_BELLWAY_NODE = room_node_name('bone-bottom/bone-bottom-bellway#room')
BELLWAY_MENU_NODE = room_node_name('fast-travel/bellway-menu#room')
BONE_BOTTOM_BELLWAY_EVENT = room_event_name('event:mapper/c98af456-e892-4765-b77d-db5b394c22df')
BELLWAY_RANDOMIZED_STATIONS_REQUIREMENTS = (
    req('Event: Bell Beast Defeated', crest=False),
    *(req(room_node_name(node), crest=False) for node in sorted({
        port.source_node_id for port in load_room_graph().transition_by_id.values()
        if port.is_compilable and port.target.room_id == 'fast-travel/bellway-menu'
        and port.id != 'the-marrow/the-marrow-bellway@bb'
    })),
) if MAPPER_GRAPH_ENABLED else (req('Path: Mosslands - Bone Bottom', crest=False),)

STARTING_LOCATION_VANILLA = 'vanilla'
STARTING_LOCATION_BONE_BOTTOM = 'bone_bottom'
ADDITIONAL_START_NODES = {
    'bellhart': 'bellhart/belltown#lower-area',
    'songclave': 'choral-chambers/bellshrine-enclave#room',
    'wormways': 'wormways/wormways-laboratory#zyolotl-lab',
    'pilgrims_rest': 'far-fields/far-fields-pilgrims-rest-shop#mort-is-in-the-shop',
    'deep_docks': 'deep-docks/deep-docks-bench-shaft#room',
    'shellwood': 'shellwood/shellwood-bellshrine#room',
    'blasted_steps': 'blasted-steps/blasted-steps-bellway#room',
}
SLAB_ENTRANCE_EVENT = 'Room Event: event:mapper/dca26eb6-34ab-4710-8aaa-003968428d7a'
SUPPORTED_STARTING_LOCATIONS = frozenset((
    STARTING_LOCATION_VANILLA,
    STARTING_LOCATION_BONE_BOTTOM,
    *ADDITIONAL_START_NODES,
))
MOSS_GROTTO_WITHOUT_START_ROOT_REQUIREMENTS = (
    PATH_REQUIREMENTS['Path: Mosslands - Moss Grotto'][1:]
)
BONE_BOTTOM_START_ROOT_REQUIREMENTS = (
    req(crest=False),
    *PATH_REQUIREMENTS['Path: Mosslands - Bone Bottom'],
)


def normalize_starting_location_key(starting_location: str) -> str:
    """Validate one concrete starting-location option key."""

    normalized = str(starting_location or '').strip().lower()
    if normalized not in SUPPORTED_STARTING_LOCATIONS:
        raise ValueError(
            f"Unknown Silksong starting location: {starting_location!r}"
        )
    return normalized


def bone_bottom_bellway_requirements(rules, starting_location):
    if starting_location not in ADDITIONAL_START_NODES:
        return rules
    return tuple(
        replace(rule, all_of=(*rule.all_of, BONE_BOTTOM_BELLWAY_EVENT))
        if BELLWAY_MENU_NODE in rule.all_of and BONE_BOTTOM_BELLWAY_EVENT not in rule.all_of else rule
        for rule in rules
    )


def apply_additional_start(requirements, starting_location):
    for node in load_room_graph().assumptions['starting_nodes']:
        name = 'Room Node: ' + node
        requirements[name] = tuple(rule for rule in requirements[name] if rule != req(crest=False))
    start = 'Room Node: ' + ADDITIONAL_START_NODES[starting_location]
    if start not in requirements:
        raise ValueError(f'Mapper graph has no starting node for {starting_location}')
    requirements[start] = (*requirements[start], req(crest=False))
    requirements['Path: Mosslands - Moss Grotto'] = MOSS_GROTTO_WITHOUT_START_ROOT_REQUIREMENTS
    requirements[BONE_BOTTOM_BELLWAY_NODE] = bone_bottom_bellway_requirements(
        requirements[BONE_BOTTOM_BELLWAY_NODE], starting_location
    )


DONATION_CAPACITY_EVENTS: Mapping[str, str] = {
    'Room Event: event:mapper/reviewed:bone-bottom-repairs-capacity': 'Wish: Bone Bottom Repairs',
    'Room Event: event:mapper/reviewed:bone-bottom-bridge-capacity': 'Wish: A Lifesaving Bridge',
    'Room Event: event:mapper/reviewed:bone-bottom-statue-capacity': 'Wish: An Icon of Hope',
}


@lru_cache(maxsize=25)
def get_silk_and_soul_requirements(points: int = 17):
    points = max(0, min(24, points))
    template = ABSTRACT_REQUIREMENTS['Event: Silk and Soul Offered'][0]
    mandatory = template.item_counts[0]
    return tuple(
        replace(template, item_counts=(mandatory, *(
            (item_count(max(0, points - halves // 2), SILK_AND_SOUL_WISH_POINT_ITEM),)
            if points > halves // 2 else ()
        ), *((item_count(halves, SILK_AND_SOUL_WISH_HALF_POINT_ITEM),) if halves else ())))
        for halves in range(0, min(6, points * 2) + 1, 2)
    )


@lru_cache(maxsize=3)
def combat_requirement_overrides(proficient_combat: int):
    if proficient_combat == 2:
        return {PROFICIENT_COMBAT_REQUIREMENT: PROFICIENT_COMBAT_REQUIREMENTS}
    if proficient_combat == 1:
        overrides = {
            name: alternatives
            for name, alternatives in build_combat_requirements(
                req, item_count, CREST_ITEMS, bind_threshold=2
            ).items()
            if name.startswith('Combat: ') and not name.endswith(' Damage')
        }
        return overrides
    return {}


def technique_requirement_overrides(
    heal_stall_tier: int,
    hazard_respawn_tier: int,
    scuttlebrace_tier: int,
    red_tool_stall_tier: int,
    crest_pogo_tier: int,
    naked_pogo_tier: int,
    needle_strike_tier: int,
    enemy_pogo_tier: int,
    drill_crystal_pogo_tier: int = 0,
    damage_boost_tier: int = 0,
    smart_tool_usage_tier: int = 0,
    smart_skill_usage_tier: int = 0,
    silk_skill_stall_tier: int = 0,
    shaman_scuttle_slide_tier: int = 0,
    voltvessel_water_pogo_tier: int = 0,
    silk_soar_cancel_tier: int = 0,
) -> dict[str, tuple[LocationRequirement, ...]]:
    return {
        f"Technique: {name} {tier}": (
            req(any_of=tuple(sorted(NON_SHAMAN_CREST_ITEMS)), crest=False) if name == "Heal Stall"
            else req(crest=name == "Crest Pogo"),
        ) if selected >= tier else ()
        for name, selected in (
            ("Heal Stall", heal_stall_tier),
            ("Damage Boost", damage_boost_tier),
            ("Hazard Respawn", hazard_respawn_tier),
            ("Scuttlebrace", scuttlebrace_tier),
            ("Crest Pogo", crest_pogo_tier),
            ("Naked Pogo", naked_pogo_tier),
            ("Needle Strike", needle_strike_tier),
            ("Enemy Pogo", enemy_pogo_tier),
            ("Drill Crystal Pogo", drill_crystal_pogo_tier),
            ("Flea Brew Stall", red_tool_stall_tier),
            ("Flintslate Stall", red_tool_stall_tier),
            ("Plasmium Phial Stall", red_tool_stall_tier),
            ("Voltvessels Stall", red_tool_stall_tier),
            ("Delver's Drill Stall", red_tool_stall_tier),
            ("Silkshot (Original) Stall", red_tool_stall_tier),
            ("Smart Tool Usage", smart_tool_usage_tier),
            ("Smart Skill Usage", smart_skill_usage_tier),
            ("Silk Skill Stall", silk_skill_stall_tier),
            ("Shaman Scuttle Slide", shaman_scuttle_slide_tier),
            ("Voltvessel Water Pogo", voltvessel_water_pogo_tier),
            ("Silk Soar Cancel", silk_soar_cancel_tier),
        )
        for tier in (1, 2, 3, 4)
    }


def get_abstract_requirements(
    allow_bellways_before_bell_beast: bool = False,
    randomized_crest_slots_enabled: bool = True,
    starting_location: str = STARTING_LOCATION_VANILLA,
    trails_end_requirement: str = TRAILS_END_REQUIREMENT_SHAKRA_STOCK,
    pollip_heart_count: int = 0,
    randomize_ledge_grab: bool = False,
    randomize_swim: bool = False,
    proficient_combat: int = 0,
    platforming_capability: int = 0,
    directional_abilities: tuple[str, ...] = (),
    damage_boost_tier: int = 0,
    flea_brew_jump_logic: bool = False,
    sharpdart_logic: bool = True,
    red_tool_stall_tier: int = 0,
    smart_tool_usage_tier: int = 0,
    smart_skill_usage_tier: int = 0,
    silk_skill_stall_tier: int = 0,
    shaman_scuttle_slide_tier: int = 0,
    voltvessel_water_pogo_tier: int = 0,
    silk_soar_cancel_tier: int = 0,
    crest_pogo_tier: int = 0,
    naked_pogo_tier: int = 0,
    needle_strike_tier: int = 0,
    enemy_pogo_tier: int = 0,
    drill_crystal_pogo_tier: int = 0,
    heal_stall_tier: int = 0,
    hazard_respawn_tier: int = 0,
    scuttlebrace_tier: int = 0,
    bell_shrine_sanity: bool = False,
    steel_soul: bool = False,
    steel_soul_sites: tuple[str, ...] = (),
    silk_and_soul_points: int = 17,
    donation_tool_pouch_requirements: Mapping[str, int] | None = None,
    room_node_overrides: Mapping[str, tuple[LocationRequirement, ...]] | None = None,
    entrance_randomizer: bool = False,
) -> Mapping[str, tuple[LocationRequirement, ...]]:
    """Return the abstract graph used by the selected world options."""

    starting_location = normalize_starting_location_key(starting_location)
    trails_end_requirement = normalize_trails_end_requirement(
        trails_end_requirement
    )
    if pollip_heart_count not in (0, POLLIP_HEART_COUNT):
        raise ValueError(
            "Pollip Heart count must use the live quest threshold of "
            f"{POLLIP_HEART_COUNT} but received {pollip_heart_count!r}."
        )

    if (
        not room_node_overrides
        and not entrance_randomizer
        and silk_and_soul_points == 17
        and not allow_bellways_before_bell_beast
        and randomized_crest_slots_enabled
        and starting_location == STARTING_LOCATION_VANILLA
        and trails_end_requirement == TRAILS_END_REQUIREMENT_SHAKRA_STOCK
        and not pollip_heart_count
        and not randomize_ledge_grab
        and not randomize_swim
        and not proficient_combat
        and not platforming_capability
        and not directional_abilities
        and not damage_boost_tier
        and not flea_brew_jump_logic
        and sharpdart_logic
        and not heal_stall_tier
        and not hazard_respawn_tier
        and not scuttlebrace_tier
        and not red_tool_stall_tier
        and not smart_tool_usage_tier
        and not smart_skill_usage_tier
        and not silk_skill_stall_tier
        and not shaman_scuttle_slide_tier
        and not voltvessel_water_pogo_tier
        and not silk_soar_cancel_tier
        and not crest_pogo_tier
        and not naked_pogo_tier
        and not needle_strike_tier
        and not enemy_pogo_tier
        and not drill_crystal_pogo_tier
        and not bell_shrine_sanity
        and not steel_soul
        and not any(name in ABSTRACT_REQUIREMENTS for name in DONATION_CAPACITY_EVENTS)
    ):
        return ABSTRACT_REQUIREMENTS

    adjusted_requirements = dict(ABSTRACT_REQUIREMENTS)
    adjusted_requirements['Option: Entrance Randomizer On'] = (req(crest=False),) if entrance_randomizer else ()
    adjusted_requirements['Option: Entrance Randomizer Off'] = () if entrance_randomizer else (req(crest=False),)
    adjusted_requirements.update(directional_requirements(req, directional_abilities))
    adjusted_requirements["Option: Elite Ball Knowledge"] = (req(crest=False),) if platforming_capability >= 2 else ()
    if steel_soul:
        adjusted_requirements["Option: Steel Soul On"] = (req(crest=False),)
        adjusted_requirements["Option: Steel Soul Off"] = ()
        from ..game_modes import RESTING_SITES_VISITED, resting_site_requirements
        adjusted_requirements[RESTING_SITES_VISITED] = resting_site_requirements(steel_soul_sites)
    if room_node_overrides:
        adjusted_requirements.update(room_node_overrides)
    adjusted_requirements['Event: Silk and Soul Offered'] = get_silk_and_soul_requirements(silk_and_soul_points)
    if platforming_capability:
        adjusted_requirements["Option: Proficient Movement"] = PROFICIENT_COMBAT_REQUIREMENTS
    if flea_brew_jump_logic:
        adjusted_requirements["Option: Flea Brew Jump Logic"] = (req(crest=False),)
    if bell_shrine_sanity:
        adjusted_requirements["Option: Bellshrinesanity On"] = (req(crest=False),)
        adjusted_requirements["Option: Bellshrinesanity Off"] = ()
    adjusted_requirements.update(technique_requirement_overrides(
        heal_stall_tier, hazard_respawn_tier, scuttlebrace_tier,
        red_tool_stall_tier, crest_pogo_tier, naked_pogo_tier, needle_strike_tier, enemy_pogo_tier, drill_crystal_pogo_tier, damage_boost_tier,
        smart_tool_usage_tier, smart_skill_usage_tier, silk_skill_stall_tier, shaman_scuttle_slide_tier, voltvessel_water_pogo_tier, silk_soar_cancel_tier,
    ))
    adjusted_requirements.update(combat_requirement_overrides(proficient_combat))
    if randomize_ledge_grab and "Ledge Grab" not in directional_abilities:
        adjusted_requirements[LEDGE_GRAB_CAPABILITY_REQUIREMENT] = (
            RANDOMIZED_INNATE_CAPABILITY_REQUIREMENTS[
                LEDGE_GRAB_CAPABILITY_REQUIREMENT
            ]
        )
    if randomize_swim:
        adjusted_requirements[SWIM_CAPABILITY_REQUIREMENT] = (
            RANDOMIZED_INNATE_CAPABILITY_REQUIREMENTS[
                SWIM_CAPABILITY_REQUIREMENT
            ]
        )
    if allow_bellways_before_bell_beast:
        adjusted_requirements['Path: Wardenfly Capture'] = WARDENFLY_OPEN_BELLWAY_REQUIREMENTS
        adjusted_requirements['Path: Bellways'] = (
            BELLWAY_RANDOMIZED_STATIONS_REQUIREMENTS
        )
    if not randomized_crest_slots_enabled:
        adjusted_requirements.update(eva_point_requirements(False))
        # Vanilla slots use neither received AP slot items nor AP Memory Locket counts
        adjusted_requirements.update(
            VANILLA_CREST_SLOT_COLORED_TOOL_REQUIREMENTS
        )
    if starting_location == STARTING_LOCATION_BONE_BOTTOM:
        if MAPPER_GRAPH_ENABLED:
            for node in load_room_graph().assumptions['starting_nodes']:
                name = 'Room Node: ' + node
                adjusted_requirements[name] = tuple(
                    clause for clause in adjusted_requirements[name]
                    if clause != req(crest=False)
                )
            start = 'Room Node: bone-bottom/bone-bottom-town#ground-level'
            if start not in adjusted_requirements:
                raise ValueError('Mapper graph has no Bone Bottom starting node')
            adjusted_requirements[start] = (*adjusted_requirements[start], req(crest=False))
        # Start at Bone Bottom and reach Moss Grotto through its normal return routes
        adjusted_requirements['Path: Mosslands - Moss Grotto'] = (
            MOSS_GROTTO_WITHOUT_START_ROOT_REQUIREMENTS
        )
        adjusted_requirements['Path: Mosslands - Bone Bottom'] = (
            BONE_BOTTOM_START_ROOT_REQUIREMENTS
        )
    elif starting_location in ADDITIONAL_START_NODES:
        apply_additional_start(adjusted_requirements, starting_location)
    if trails_end_requirement == TRAILS_END_REQUIREMENT_OWNED_MAPS:
        adjusted_requirements["Trail's End Maps"] = get_trails_end_map_requirements(trails_end_requirement)
        adjusted_requirements["Event: Trail's End Completed"] = (
            get_trails_end_requirements(trails_end_requirement)
        )
    if pollip_heart_count:
        adjusted_requirements[POLLIP_RITE_ROOM_NODE] = (
            _get_pollip_rite_room_requirements(pollip_heart_count)
        )
    capacity_events = DONATION_CAPACITY_EVENTS.keys() & adjusted_requirements.keys()
    if capacity_events:
        from ..prices import get_shell_shard_donation_tool_pouch_requirements
        capacities = get_shell_shard_donation_tool_pouch_requirements({})
        if donation_tool_pouch_requirements is not None:
            capacities.update(donation_tool_pouch_requirements)
        for name in capacity_events:
            count = capacities[DONATION_CAPACITY_EVENTS[name]]
            if type(count) is not int or not 0 <= count <= 4:
                raise ValueError(f'Invalid donation Tool Pouch requirement: {count!r}')
            if count:
                adjusted_requirements[name] = tuple(
                    replace(clause, item_counts=(*clause.item_counts, item_count(count, 'Progressive Tool Pouch')))
                    for clause in adjusted_requirements[name]
                )
    if not sharpdart_logic:
        adjusted_requirements[USABLE_SHARPDART_REQUIREMENT] = ()
    if directional_abilities:
        adjusted_requirements = {name: split_requirement_counts(rules, directional_abilities)
                                 for name, rules in adjusted_requirements.items()}
    return adjusted_requirements
