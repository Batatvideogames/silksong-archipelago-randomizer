from __future__ import annotations
from ..eva import EVA_NODE, EVA_REWARDS
from ..locations import RETIRED_LOCATION_NAMES, canonicalize_location_name
from ..room_graph import load_room_graph
from ..room_graph_cache import load_compiled_room_graph
from ..room_graph_logic import CompiledRoomClause, CompiledRoomGraph, SPOOL_FRAGMENT_COUNT_ITEM, room_event_name, room_node_name
from ..wish_events import WISH_LOGIC_EVENTS
from dataclasses import replace
from functools import lru_cache
from types import MappingProxyType
from typing import Dict, Mapping
from .items import (
    FLEA_ITEMS,
    JUDGE_BELL_ITEMS,
    POLLIP_HEART_COUNT,
    POLLIP_HEART_ITEM,
    POLLIP_HEART_SOURCE_LOCATION_NAMES,
    SPOOL_FRAGMENT_ITEM_NAMES,
)
from .types import (
    LocationRequirement,
    item_count,
    req,
)

# Normalize the mapper rules before building location requirements
def _canonicalize_compiled_checks(
    graph: CompiledRoomGraph,
) -> tuple[
    Mapping[str, tuple[CompiledRoomClause, ...]],
    Mapping[str, tuple[str, ...]],
]:
    requirements: dict[str, tuple[CompiledRoomClause, ...]] = {}
    source_ids: dict[str, list[str]] = {}
    for source_name, clauses in graph.check_requirements.items():
        canonical_name = canonicalize_location_name(source_name)
        if (
            canonical_name in requirements
            and requirements[canonical_name] != clauses
        ):
            raise ValueError(
                f'Conflicting room graph requirements for {canonical_name}'
            )
        requirements[canonical_name] = clauses
        canonical_source_ids = source_ids.setdefault(canonical_name, [])
        for source_id in graph.check_source_ids[source_name]:
            if source_id not in canonical_source_ids:
                canonical_source_ids.append(source_id)
    return (
        MappingProxyType(requirements),
        MappingProxyType({
            name: tuple(ids)
            for name, ids in source_ids.items()
        }),
    )


MAPPER_GRAPH_ENABLED = load_room_graph().assumptions.get("mapper_schema") in (3, 4)
_SOURCE_COMPILED_ROOM_GRAPH = load_compiled_room_graph()
(
    _CANONICAL_ROOM_GRAPH_CHECK_REQUIREMENTS,
    _CANONICAL_ROOM_GRAPH_CHECK_SOURCE_IDS,
) = _canonicalize_compiled_checks(_SOURCE_COMPILED_ROOM_GRAPH)
COMPILED_ROOM_GRAPH = replace(
    _SOURCE_COMPILED_ROOM_GRAPH,
    check_requirements=_CANONICAL_ROOM_GRAPH_CHECK_REQUIREMENTS,
    check_source_ids=_CANONICAL_ROOM_GRAPH_CHECK_SOURCE_IDS,
    compiled_check_names=frozenset(
        canonicalize_location_name(name)
        for name in _SOURCE_COMPILED_ROOM_GRAPH.compiled_check_names
    ),
    quarantined_check_names=frozenset(
        canonicalize_location_name(name)
        for name in _SOURCE_COMPILED_ROOM_GRAPH.quarantined_check_names
    ),
)

_eva_clauses = {
    name: (CompiledRoomClause(all_of=(room_node_name(EVA_NODE), *(
        (f'Event: Eva {points} Points',) if points else ()
    ))),)
    for name, (_, _, points) in EVA_REWARDS.items()
}
COMPILED_ROOM_GRAPH = replace(
    COMPILED_ROOM_GRAPH,
    check_requirements=MappingProxyType({**COMPILED_ROOM_GRAPH.check_requirements, **_eva_clauses}),
    check_source_ids=MappingProxyType({**COMPILED_ROOM_GRAPH.check_source_ids, **{name: (EVA_NODE,) for name in EVA_REWARDS}}),
    compiled_check_names=COMPILED_ROOM_GRAPH.compiled_check_names | EVA_REWARDS.keys(),
    quarantined_check_names=COMPILED_ROOM_GRAPH.quarantined_check_names - EVA_REWARDS.keys(),
)

_quest_item_clauses = {
    'Loddie - Heavy Rosary Necklace': (CompiledRoomClause(all_of=(
        room_node_name('the-marrow/the-marrow-jail#ground-floor'),
        room_event_name('event:mapper/bb722371-5624-4a76-b335-a989e6677a1b'),
        'Event: Widow Defeated',
    )),),
    'Maiden Soul': (CompiledRoomClause(all_of=(
        room_node_name('bone-bottom/bone-bottom-town#ground-level'),
        'Event: Silk and Soul Offered',
    )),),
    'Hermit Soul': (CompiledRoomClause(all_of=(
        room_node_name('bellhart/bellhart-lower#hermit'),
        'Event: Silk and Soul Offered',
    )),),
    'Seeker Soul': (CompiledRoomClause(all_of=(
        room_node_name('bilewater/bilewater-arena-shack#room'),
    )),),
    'Pollen Heart': COMPILED_ROOM_GRAPH.check_requirements.get('Boss: Nyleth', ()),
    "Hunter's Heart": COMPILED_ROOM_GRAPH.check_requirements.get('Boss: Skarrsinger Karmelita', ()),
}
_quest_item_clauses = {name: clauses for name, clauses in _quest_item_clauses.items() if clauses}
_quest_item_nodes = {
    'Loddie - Heavy Rosary Necklace': 'the-marrow/the-marrow-jail#ground-floor',
    'Maiden Soul': 'bone-bottom/bone-bottom-town#ground-level',
    'Hermit Soul': 'bellhart/bellhart-lower#hermit',
    'Seeker Soul': 'bilewater/bilewater-arena-shack#room',
    'Pollen Heart': 'grand-gate/nyleth-fight#room',
    "Hunter's Heart": 'far-fields/memory-karmelita#arena',
}
COMPILED_ROOM_GRAPH = replace(
    COMPILED_ROOM_GRAPH,
    check_requirements=MappingProxyType({**COMPILED_ROOM_GRAPH.check_requirements, **_quest_item_clauses}),
    check_source_ids=MappingProxyType({**COMPILED_ROOM_GRAPH.check_source_ids, **{
        name: (node,) for name, node in _quest_item_nodes.items()
    }}),
    compiled_check_names=COMPILED_ROOM_GRAPH.compiled_check_names | _quest_item_clauses.keys(),
    quarantined_check_names=COMPILED_ROOM_GRAPH.quarantined_check_names - _quest_item_clauses.keys(),
)

# Checks whose mapper rules cannot compile stay out of progression
ROOM_GRAPH_CANONICAL_CHECK_NAMES: frozenset[str] = frozenset(
    canonicalize_location_name(name)
    for name in COMPILED_ROOM_GRAPH.compiled_check_names
    if canonicalize_location_name(name) not in RETIRED_LOCATION_NAMES
)
ROOM_GRAPH_QUARANTINED_CHECK_NAMES: frozenset[str] = frozenset(
    canonicalize_location_name(name)
    for name in COMPILED_ROOM_GRAPH.quarantined_check_names
)

SINNER_ROAD_EXACT_COMMUNITY_CHECK_NAMES: frozenset[str] = frozenset(canonicalize_location_name(name) for name in {
    "Sinner's Road - Rosary Chest",
    "Sinner's Road - Rosary Cache #1",
    "Sinner's Road - Rosary Cache #2",
    "Sinner's Road - Rosary Cache #3",
    "Sinner's Road - Rosary Cache #4",
    "Sinner's Road - Rosary Cache #5",
    "Sinner's Road - Rosary Cache #6",
    "Sinner's Road - Rosary Cache #7",
    "Sinner's Road - Rosary Cache #8",
    "Sinner's Road - Shell Shard Cache #1",
    "Sinner's Road - Shell Shard Cache #2",
    "Sinner's Road - Shell Shard Cache #3",
    "Sinner's Road - Shell Shard Cache #4",
    "Sinner's Road - Shell Shard Cache #5",
    "Sinner's Road - Shell Shard Cache #6",
    "Sinner's Road - Shell Shard Cache #7",
    "Sinner's Road - Frayed Rosary String",
    "Sinner's Road - Shard Bundle",
    "Sinner's Road - Map Purchase",
    "Boss: Disgraced Chef Lugoli",
    "Flea: Sinner's Road",
    "Wish: My Missing Brother",
    "Tacks",
    "Barbed Bracelet",
    "Roachkeeper - Simple Key",
})
SINNER_ROAD_UNRESOLVED_COMMUNITY_CHECK_NAMES: frozenset[str] = frozenset()
SINNER_ROAD_NON_COMMUNITY_FALLBACK_CHECK_NAMES: frozenset[str] = frozenset()
SINNER_MISSING_BROTHER_LOCATION = "Wish: My Missing Brother"
SINNER_MISSING_COURIER_EVENT = "Event: Missing Courier Rescued"
_SINNER_MISSING_BROTHER_COMMUNITY_CLAUSES = (
    COMPILED_ROOM_GRAPH.check_requirements.get(
        SINNER_MISSING_BROTHER_LOCATION,
        (),
    )
)
SINNER_MISSING_BROTHER_COMMUNITY_EVENT_COMPILED = bool(
    _SINNER_MISSING_BROTHER_COMMUNITY_CLAUSES
) and all(
    SINNER_MISSING_COURIER_EVENT in clause.all_of
    for clause in _SINNER_MISSING_BROTHER_COMMUNITY_CLAUSES
)


def _compiled_room_clause_requirement(
    clause: CompiledRoomClause,
) -> LocationRequirement:
    return req(
        *clause.all_of,
        *((f"Silk Cost: {clause.silk_cost}",) if clause.silk_cost else ()),
        crest=False,
        silk_spear=clause.require_silk_spear,
        skip_tier=clause.minimum_skip_tier,
        rosary_prices=clause.rosary_prices,
        guides=clause.guides,
        item_counts=(
            item_count(
                minimum,
                *(
                    SPOOL_FRAGMENT_ITEM_NAMES
                    if item_name == SPOOL_FRAGMENT_COUNT_ITEM
                    else JUDGE_BELL_ITEMS if item_name == "$bellshrines"
                    else FLEA_ITEMS if item_name == "$fleas"
                    else (item_name,)
                ),
            )
            for item_name, minimum in clause.item_counts
        ),
    )


ROOM_NODE_REQUIREMENTS: Dict[str, tuple[LocationRequirement, ...]] = {
    name: tuple(
        _compiled_room_clause_requirement(clause)
        for clause in clauses
    )
    for name, clauses in COMPILED_ROOM_GRAPH.node_requirements.items()
}
ROOM_NODE_REQUIREMENTS["Room Node: wish-menus/bone-bottom-wish-wall#room"] += (
    req("Room Node: bone-bottom/bone-bottom-town#ground-level",
        "Room Event: event:mapper/visit-shellwood", crest=False),
)
ROOM_EVENT_REQUIREMENTS: Dict[str, tuple[LocationRequirement, ...]] = {
    name: tuple(
        _compiled_room_clause_requirement(clause)
        for clause in clauses
    )
    for name, clauses in COMPILED_ROOM_GRAPH.event_requirements.items()
}
for _event in WISH_LOGIC_EVENTS:
    if not _event.requires_checked_source:
        continue
    for _target in load_room_graph().assumptions.get("event_aliases", {}).get(_event.item_name, ()):
        _name = room_event_name("event:mapper/" + _target)
        ROOM_EVENT_REQUIREMENTS[_name] = tuple(
            replace(clause, item_counts=(*clause.item_counts, item_count(1, _event.item_name)))
            for clause in ROOM_EVENT_REQUIREMENTS[_name]
        )

ROOM_CHECK_REQUIREMENTS: Dict[str, tuple[LocationRequirement, ...]] = {
    canonicalize_location_name(name): tuple(
        _compiled_room_clause_requirement(clause)
        for clause in clauses
    )
    for name, clauses in COMPILED_ROOM_GRAPH.check_requirements.items()
}


ROOM_CHECK_REQUIREMENTS['Volt Filament'] = tuple(
    replace(source, all_of=(*source.all_of,
        room_event_name('event:mapper/a6c761eb-15e4-448e-ab9e-4f3928c35821')))
    for source in ROOM_CHECK_REQUIREMENTS['Volt Filament']
)


ABYSS_ESCAPED_EVENT = 'Event: Abyss Escaped'
if MAPPER_GRAPH_ENABLED:
    _escape_start = room_node_name('the-abyss/abyss-escape#start')
    _escape_end = room_node_name('the-abyss/abyss-escape#end')
    _escape_route = tuple(
        source for source in ROOM_NODE_REQUIREMENTS[_escape_end]
        if _escape_start in source.all_of
    )
    if not _escape_route:
        raise ValueError('The directed Abyss escape route is missing.')
    ROOM_EVENT_REQUIREMENTS[ABYSS_ESCAPED_EVENT] = tuple(
        replace(source, all_of=(*source.all_of,
            'Act: 3',
            room_node_name('the-abyss/weavenest-absolom#the-void'),
            room_node_name('deep-docks/deep-docks-church#top'),
            room_event_name('event:mapper/reviewed:dark-below-accepted')))
        for source in _escape_route
    )
    _ritual = room_event_name('event:mapper/reviewed:everbloom-ritual')
    ROOM_EVENT_REQUIREMENTS[_ritual] = tuple(
        replace(source, all_of=(*source.all_of, ABYSS_ESCAPED_EVENT))
        for source in ROOM_EVENT_REQUIREMENTS[_ritual]
    )
    ROOM_CHECK_REQUIREMENTS['Elegy of the Deep'] = tuple(
        replace(source, all_of=(*source.all_of, ABYSS_ESCAPED_EVENT))
        for source in ROOM_CHECK_REQUIREMENTS['Elegy of the Deep']
    )


BUGS_OF_PHARLOOM_REWARD_LOCATIONS = frozenset((
    canonicalize_location_name('Tool Pouch: Bugs of Pharloom'),
    'Wish: Bugs of Pharloom',
))
for _room in load_room_graph().rooms:
    for _event in _room.events:
        if canonicalize_location_name(_event.label) in BUGS_OF_PHARLOOM_REWARD_LOCATIONS:
            ROOM_EVENT_REQUIREMENTS[room_event_name(_event.id)] = tuple(
                replace(source, all_of=(*source.all_of, 'Event: Bugs of Pharloom Completed'))
                for source in ROOM_EVENT_REQUIREMENTS[room_event_name(_event.id)]
            )
for _journal_reward in BUGS_OF_PHARLOOM_REWARD_LOCATIONS:
    if _journal_reward in ROOM_CHECK_REQUIREMENTS:
        ROOM_CHECK_REQUIREMENTS[_journal_reward] = tuple(
            replace(source, all_of=(*source.all_of, 'Event: Bugs of Pharloom Completed'))
            for source in ROOM_CHECK_REQUIREMENTS[_journal_reward]
        )


POLLIP_RITE_ROOM_NODE = (
    room_event_name("event:mapper/pollip-rite-completed")
    if MAPPER_GRAPH_ENABLED
    else room_node_name("shellwood/shellwood-25b#room")
)
_POLLIP_RITE_BASE_REQUIREMENTS = (
    (req(room_node_name("shellwood/greyroot#room"), crest=False),)
    if MAPPER_GRAPH_ENABLED
    else ROOM_NODE_REQUIREMENTS.get(POLLIP_RITE_ROOM_NODE, ())
)


@lru_cache(maxsize=2)
def _get_pollip_rite_room_requirements(
    pollip_heart_count: int,
) -> tuple[LocationRequirement, ...]:
    if pollip_heart_count not in (0, POLLIP_HEART_COUNT):
        raise ValueError(
            "Pollip Heart count must use the live quest threshold of "
            f"{POLLIP_HEART_COUNT} but received {pollip_heart_count!r}."
        )

    adjusted = []
    for requirement in _POLLIP_RITE_BASE_REQUIREMENTS:
        item_counts = tuple(
            count_requirement
            for count_requirement in requirement.item_counts
            if POLLIP_HEART_ITEM not in count_requirement.item_names
        )
        required_locations = tuple(
            location_name
            for location_name in requirement.required_locations
            if location_name not in POLLIP_HEART_SOURCE_LOCATION_NAMES
        )
        if pollip_heart_count:
            item_counts = (
                *item_counts,
                item_count(pollip_heart_count, POLLIP_HEART_ITEM),
            )
        else:
            required_locations = tuple(dict.fromkeys((
                *required_locations,
                *POLLIP_HEART_SOURCE_LOCATION_NAMES,
            )))
        adjusted.append(replace(
            requirement,
            item_counts=item_counts,
            required_locations=required_locations,
        ))
    return tuple(adjusted)


if _POLLIP_RITE_BASE_REQUIREMENTS:
    ROOM_NODE_REQUIREMENTS[POLLIP_RITE_ROOM_NODE] = (
        _get_pollip_rite_room_requirements(0)
    )
