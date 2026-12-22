from __future__ import annotations
from ..locations import LOCATION_NAMES_BY_CATEGORY, PINMASTER_OIL_QUEST_LOCATION, RETIRED_LOCATION_NAMES, SCROUNGE_RELIC_ITEM_BY_TURN_IN_LOCATION, canonicalize_location_name
from ..room_graph_logic import room_node_name
from dataclasses import replace
from typing import Dict, Iterable, Mapping
from .graph import (
    MAPPER_GRAPH_ENABLED,
    ROOM_CHECK_REQUIREMENTS,
    ROOM_GRAPH_CANONICAL_CHECK_NAMES,
    SINNER_MISSING_BROTHER_LOCATION,
)
from .items import (
    ACT_ORDER,
    CRAFTMETAL_ITEM,
    CRAWFATHER_LOCATION,
    CREST_SLOT_LOCATION_NAMES,
    FLEA_ITEMS,
    MEMORY_LOCKET_ITEM,
    PALE_OIL_ITEM,
    PATH_ORDER,
    POLLIP_HEART_COUNT,
    POLLIP_HEART_ITEM,
    POLLIP_HEART_SOURCE_LOCATION_NAMES,
    PROGRESSIVE_NEEDLE_UPGRADE_ITEM,
    RITE_OF_REBIRTH_EVENT,
)
from .location_data import (
    REQUIREMENT_ROW_SOURCE,
)
from .paths import (
    ABSTRACT_REQUIREMENTS,
    DEFAULT_FLEA_HUNT_GOAL_COUNT,
    FLEA_HUNT_GOAL_KEY,
    GOAL_EVENT_BY_KEY,
    MAX_FLEA_HUNT_GOAL_COUNT,
    MIN_FLEA_HUNT_GOAL_COUNT,
    _volatile_flintbeetle_act_one_requirement,
    grindle_access,
)
from .types import (
    ItemCountRequirement,
    LocationRequirement,
    area,
    item_count,
    req,
)

def _world_order(requirement: LocationRequirement) -> tuple[int, int]:
    act_index = ACT_ORDER.index(requirement.act) if requirement.act in ACT_ORDER else -1
    path_index = PATH_ORDER.index(requirement.path_name) if requirement.path_name in PATH_ORDER else -1
    return act_index, path_index


# Keep these fallback rules where the mapper misses the pickup approach
_ROOM_GRAPH_ESTABLISHED_ONLY_LOCATIONS: frozenset[str] = frozenset(
    (
        'Crest: Shaman',
        'Elegy of the Deep',
        'Relic: Choral Commandment (Moss Grotto)',
        'Bone Bottom - Rosary Cache #8',
        'Bone Bottom - Rosary Cache #9',
        # Their graph records are not yet connected by a complete route.
        "Deep Docks - That bomb thrower's rosary stash",
        "Deep Docks - That bomb thrower's bombs budget",
    )
)


# Add these conditions to every mapped source route
_ROOM_GRAPH_PRESERVED_LOCAL_GATES: Mapping[
    str, tuple[LocationRequirement, ...]
] = {canonicalize_location_name(name): clauses for name, clauses in {
    'Throwing Ring': (
        req(
            "Event: Trail's End Completed",
            room_node_name('bellhart/belltown#lower-area'),
            crest=False,
        ),
    ),
    'Boss: Shakra': (
        req("Event: Trail's End Completed", crest=False),
    ),
    'Needolin': (
        req('Path: Bellhart - Widow', crest=False),
    ),
    'Boss: Widow': (
        req('Path: Bellhart - Widow', crest=False),
    ),
    'Boss: Nyleth': (
        req('Event: Shrine Guardian Seth Defeated', crest=False),
    ),
    'Cogwork Core - Pristine Core': (
        req('Act: 3', crest=False, act='Act 3'),
    ),
    # Each purchase needs one Craftmetal
    # Silkshot already has its Ruined Tool requirement
    'Silkshot (Forge Daughter)': (
        req(CRAFTMETAL_ITEM, crest=False),
    ),
    'Sting Shard': (
        req(CRAFTMETAL_ITEM, crest=False),
    ),
    'Magma Bell': (
        req(CRAFTMETAL_ITEM, crest=False),
    ),
    # Keelal needs Greyroot's Rite of Rebirth as well as room access
    'Relic: Weaver Effigy (Keelal, Shellwood)': (
        req(RITE_OF_REBIRTH_EVENT, crest=False),
    ),
    'Pin Purchase: Bellway Pins': (
        req('Event: Bell Beast Defeated', crest=False),
    ),
    'Loddie - Tool Pouch': (
        req('Event: Widow Defeated', crest=False),
    ),
    'Wish: Bone Bottom Repairs': (
        req('Event: Bone Bottom Repairs Completed', crest=False),
    ),
    'Wish: A Lifesaving Bridge': (
        req('Event: Lifesaving Bridge Completed', crest=False),
    ),
    'Wish: An Icon of Hope': (
        req(
            'Act: 2',
            'Event: Lifesaving Bridge Completed',
            crest=False,
            act='Act 2',
        ),
    ),
    # fixer_statue hides the fossil until An Icon of Hope is complete
    'Bone Bottom - Shell Shard Cache': (
        req(
            'Act: 2',
            'Event: Lifesaving Bridge Completed',
            crest=False,
            act='Act 2',
        ),
    ),
    'Wish: Volatile Flintbeetles': (
        _volatile_flintbeetle_act_one_requirement(crest=False),
        # The unfinished Wish becomes a ground reward in Bone_10 in Act 3.
        req('Act: 3', crest=False, act='Act 3'),
    ),
    'Wish: The Terrible Tyrant': (
        req(
            'Act: 1',
            'Ancestral Art: Cling Grip',
            crest=False,
            act='Act 1',
        ),
    ),
    'Wish: My Missing Courier': (
        req('Event: Missing Courier Rescued', crest=False),
    ),
    'Wish: The Lost Merchant': (
        req('Room Event: event:mapper/36657c01-a7ca-49db-b968-25cddb4d03fc', crest=False),
    ),
    SINNER_MISSING_BROTHER_LOCATION: (
        req('Event: Missing Brother Rescued', crest=False),
    ),
    'Shellwood - Weaver Harp Inscription': (
        req('Ancestral Art: Needolin', crest=False),
    ),
    'Bellhart Shop - Memory Locket': (
        req('Event: Widow Defeated', crest=False),
    ),
    'Frey (Bellhart) - Spool Fragment': (
        req('Event: Missing Courier Rescued', crest=False),
    ),
    'Multibinder': (
        req('Event: Missing Courier Rescued', crest=False),
    ),
    'Bellhart - Map Purchase': (
        req('Event: Widow Defeated', crest=False),
    ),
    'Pinmaster Plinney: Sharpened Needle': (
        req('Event: Widow Defeated', crest=False),
    ),
    'Pinmaster Plinney: Shining Needle': (
        req(
            'Event: Widow Defeated',
            crest=False,
            item_counts=(
                item_count(1, PROGRESSIVE_NEEDLE_UPGRADE_ITEM),
                item_count(1, PALE_OIL_ITEM),
            ),
        ),
    ),
    'Pinmaster Plinney: Hivesteel Needle': (
        req(
            'Event: Widow Defeated',
            crest=False,
            item_counts=(
                item_count(2, PROGRESSIVE_NEEDLE_UPGRADE_ITEM),
                item_count(2, PALE_OIL_ITEM),
            ),
        ),
    ),
    'Pinmaster Plinney: Pale Steel Needle': (
        req(
            'Event: Widow Defeated',
            crest=False,
            item_counts=(
                item_count(3, PROGRESSIVE_NEEDLE_UPGRADE_ITEM),
                item_count(3, PALE_OIL_ITEM),
            ),
        ),
    ),
    'Bellhart - Bellshrine': (
        req('Event: Widow Defeated', crest=False),
    ),
    'Boss: Skarrsinger Karmelita': (
        req(crest=False),
    ),
    'Far Fields (Skull Cave) - Mask Shard': (
        req('Act: 2', crest=False, act='Act 2'),
    ),
    **{
        location_name: (
            req(
                'Event: Widow Defeated',
                relic_item_name,
                crest=False,
            ),
        )
        for location_name, relic_item_name
        in SCROUNGE_RELIC_ITEM_BY_TURN_IN_LOCATION.items()
    },
}.items()}


# Alternate sources and later shop stock add routes rather than extra requirements
_ROOM_GRAPH_EXTERNAL_SOURCE_ALTERNATIVES: Mapping[
    str, tuple[LocationRequirement, ...]
] = {canonicalize_location_name(name): clauses for name, clauses in {
    'Boss: Fourth Chorus': (
        req('Event: Act 3 Started', crest=False),
    ),
    'Boss: Trobbio': (
        req('Event: Act 3 Started', crest=False),
    ),
    'Greymoor - Map Purchase': (
        req('Path: Greymoor - Halfway House', crest=False),
    ),
    'Bone Bottom Shop - Craftmetal': grindle_access(3),
    'Bone Bottom Shop - Simple Key': grindle_access(3),
    'Bone Bottom Shop - Mask Shard (Grindle in Act 3)': (
        grindle_access(3)
    ),
    'Magnetite Brooch': grindle_access(3),
    'The Marrow - Map Purchase': (
        req('Event: Bell Beast Defeated', crest=False),
    ),
    'Deep Docks - Map Purchase': (
        req('Event: Widow Defeated', crest=False),
    ),
    'Wormways - Map Purchase': (
        req('Event: Act 2 Started', crest=False),
    ),
    'Shellwood - Map Purchase': (
        req('Event: Widow Defeated', crest=False),
    ),
    'Blasted Steps - Map Purchase': (
        req('Event: Last Judge Defeated', crest=False),
    ),
    'Far Fields - Map Purchase': (
        req('Event: Widow Defeated', crest=False),
        req('Event: Act 2 Started', crest=False),
    ),
    "Hunter's March - Map Purchase": (
        req('Event: Act 2 Started', crest=False),
    ),
    "Far Fields - Pilgrim's Rest Shop - Mort's Sin Memory Locket": grindle_access(3),
    "Far Fields - Pilgrim's Rest Shop - Mort's Door Tools Pouch": grindle_access(3),
    'Pin Purchase: Vendor Pins': (
        req('Path: Greymoor - Halfway House', crest=False),
    ),
}.items()}


def _merge_item_count_requirements(
    *groups: Iterable[ItemCountRequirement],
) -> tuple[ItemCountRequirement, ...]:
    """Combine equal item-count predicates using their stricter minimum."""

    merged: dict[tuple[str, ...], int] = {}
    for group in groups:
        for count_requirement in group:
            item_names = count_requirement.item_names
            merged[item_names] = max(
                merged.get(item_names, 0),
                count_requirement.minimum,
            )
    return tuple(
        item_count(minimum, *item_names)
        for item_names, minimum in merged.items()
    )


def _combine_room_graph_gate(
    graph_source: LocationRequirement,
    gate: LocationRequirement,
) -> LocationRequirement:
    """Attach one non-source gate to one source."""

    if (graph_source.any_of and gate.any_of
            and (graph_source.minimum_any_of != 1 or gate.minimum_any_of != 1)):
        raise ValueError('Counted requirements need separate gates.')
    return LocationRequirement(
        all_of=tuple(dict.fromkeys((
            *graph_source.all_of,
            *gate.all_of,
        ))),
        any_of=tuple(dict.fromkeys((*graph_source.any_of, *gate.any_of))),
        minimum_any_of=max(graph_source.minimum_any_of, gate.minimum_any_of),
        required_locations=tuple(dict.fromkeys((
            *graph_source.required_locations,
            *gate.required_locations,
        ))),
        require_any_crest=(
            graph_source.require_any_crest or gate.require_any_crest
        ),
        require_silk_spear=(
            graph_source.require_silk_spear or gate.require_silk_spear
        ),
        minimum_skip_tier=max(
            graph_source.minimum_skip_tier,
            gate.minimum_skip_tier,
        ),
        act=gate.act or graph_source.act,
        path_name=gate.path_name or graph_source.path_name,
        item_counts=_merge_item_count_requirements(
            graph_source.item_counts,
            gate.item_counts,
        ),
    )


_CANONICAL_REQUIREMENT_ROW_SOURCE: tuple[
    tuple[str, LocationRequirement], ...
] = tuple(
    (
        canonicalize_location_name(location_name),
        requirement,
    )
    for location_name, requirement in REQUIREMENT_ROW_SOURCE
)


def _compile_requirements(
    rows: Iterable[tuple[str, LocationRequirement]],
) -> Dict[str, tuple[LocationRequirement, ...]]:
    compiled: dict[str, list[LocationRequirement]] = {}
    for location_name, requirement in rows:
        compiled.setdefault(location_name, []).append(requirement)
    return {name: tuple(requirements) for name, requirements in compiled.items()}


def _attach_preserved_local_gates(
    location_name: str,
    sources: Iterable[LocationRequirement],
) -> Iterable[LocationRequirement]:
    gates = _ROOM_GRAPH_PRESERVED_LOCAL_GATES.get(location_name)
    if MAPPER_GRAPH_ENABLED and location_name in {
        'Wish: Volatile Flintbeetles',
        'Volatile Flintbeetles - Memory Locket',
        'Pinmaster Plinney: Sharpened Needle',
        'Pinmaster Plinney: Shining Needle',
        'Pinmaster Plinney: Hivesteel Needle',
        'Pinmaster Plinney: Pale Steel Needle',
    }:
        gates = None
    if not gates:
        yield from sources
        return
    yield from (
        _combine_room_graph_gate(source, gate)
        for source in sources
        for gate in gates
    )


_ESTABLISHED_REQUIREMENTS_BY_LOCATION: dict[
    str, tuple[LocationRequirement, ...]
] = _compile_requirements(_CANONICAL_REQUIREMENT_ROW_SOURCE)


def _authoritative_requirement_rows() -> Iterable[
    tuple[str, LocationRequirement]
]:
    """Use mapper rules where they cover the pickup route"""

    for location_name, established in _ESTABLISHED_REQUIREMENTS_BY_LOCATION.items():
        if location_name in RETIRED_LOCATION_NAMES:
            continue
        graph_sources = ROOM_CHECK_REQUIREMENTS.get(location_name)
        if MAPPER_GRAPH_ENABLED and not graph_sources and location_name != 'Goal':
            yield location_name, req(crest=False)
            continue
        if (
            not graph_sources
            or (not MAPPER_GRAPH_ENABLED and location_name in _ROOM_GRAPH_ESTABLISHED_ONLY_LOCATIONS)
        ):
            yield from (
                (location_name, requirement)
                for requirement in _attach_preserved_local_gates(
                    location_name,
                    established,
                )
            )
            continue

        yield from (
            (location_name, requirement)
            for requirement in _attach_preserved_local_gates(
                location_name,
                graph_sources,
            )
        )

        yield from (
            (location_name, alternative)
            for alternative in (() if MAPPER_GRAPH_ENABLED else _ROOM_GRAPH_EXTERNAL_SOURCE_ALTERNATIVES.get(
                location_name,
                (),
            ))
        )

    # Complete mapper rules take precedence over the fallback row
    yield from (
        (location_name, requirement)
        for location_name, requirements in ROOM_CHECK_REQUIREMENTS.items()
        if location_name not in _ESTABLISHED_REQUIREMENTS_BY_LOCATION
        and location_name not in RETIRED_LOCATION_NAMES
        for requirement in _attach_preserved_local_gates(
            location_name,
            requirements,
        )
    )


REQUIREMENT_ROWS: tuple[tuple[str, LocationRequirement], ...] = tuple(
    sorted(
        _authoritative_requirement_rows(),
        key=lambda row: _world_order(row[1]),
    )
)


REQUIREMENTS: Dict[str, tuple[LocationRequirement, ...]] = _compile_requirements(REQUIREMENT_ROWS)
from ..boss_journal import base_requirements as journal_requirements
REQUIREMENTS.update(journal_requirements(REQUIREMENTS, req))
from ..journal_randomization import base_graph as journal_graph, base_requirements as enemy_journal_requirements
REQUIREMENTS.update(enemy_journal_requirements())
ABSTRACT_REQUIREMENTS.update(journal_graph(REQUIREMENTS))


def get_location_requirements(
    location_name: str,
    crest_slot_memory_locket_count: int = 0,
    pollip_heart_count: int = 0,
) -> tuple[LocationRequirement, ...]:
    """Return option-adjusted requirements for one physical check."""

    canonical_name = canonicalize_location_name(location_name)
    requirements = REQUIREMENTS[canonical_name]
    if crest_slot_memory_locket_count < 0:
        raise ValueError(
            "Crest Slot Memory Locket count cannot be negative."
        )
    if pollip_heart_count < 0:
        raise ValueError("Pollip Heart count cannot be negative.")
    if pollip_heart_count not in (0, POLLIP_HEART_COUNT):
        raise ValueError(
            "Pollip Heart count must use the live quest threshold of "
            f"{POLLIP_HEART_COUNT} but received {pollip_heart_count!r}."
        )

    count_requirements: list[ItemCountRequirement] = []
    if (
        crest_slot_memory_locket_count
        and canonical_name in CREST_SLOT_LOCATION_NAMES
    ):
        count_requirements.append(
            item_count(
                crest_slot_memory_locket_count,
                MEMORY_LOCKET_ITEM,
            )
        )
    pollip_source_requirements: tuple[str, ...] = ()
    if canonical_name == 'Pollip Pouch':
        if pollip_heart_count:
            count_requirements.append(
                item_count(pollip_heart_count, POLLIP_HEART_ITEM)
            )
        else:
            pollip_source_requirements = (
                POLLIP_HEART_SOURCE_LOCATION_NAMES
            )
    if (
        count_requirements
        or pollip_source_requirements
    ):
        return tuple(
            replace(
                requirement,

                required_locations=tuple(dict.fromkeys((
                    *requirement.required_locations,
                    *pollip_source_requirements,
                ))),
                item_counts=(
                    *requirement.item_counts,
                    *count_requirements,
                ),
            )
            for requirement in requirements
        )
    return requirements


def get_pinmaster_oil_requirements(
    randomize_pale_oils: bool,
) -> tuple[LocationRequirement, ...]:
    requirements = get_location_requirements(PINMASTER_OIL_QUEST_LOCATION)
    if not randomize_pale_oils:
        return requirements
    return (area(
        2,
        'Bellhart - Bellhart',
        'Event: Widow Defeated',
        item_counts=(
            item_count(1, PROGRESSIVE_NEEDLE_UPGRADE_ITEM),
            item_count(1, PALE_OIL_ITEM),
        ),
    ),)


def get_crawfather_requirements(
    randomize_needle_upgrades: bool,
    randomize_pale_oils: bool,
) -> tuple[LocationRequirement, ...]:
    """Return Crawfather's movement and Needle upgrade gates."""

    requirements = get_location_requirements(CRAWFATHER_LOCATION)
    if MAPPER_GRAPH_ENABLED and CRAWFATHER_LOCATION in ROOM_GRAPH_CANONICAL_CHECK_NAMES:
        return requirements
    if randomize_needle_upgrades or randomize_pale_oils:
        return tuple(
            replace(
                requirement,
                item_counts=_merge_item_count_requirements(
                    requirement.item_counts,
                    (
                        item_count(
                            2,
                            PROGRESSIVE_NEEDLE_UPGRADE_ITEM,
                        ),
                    ),
                ),
            )
            for requirement in requirements
        )

    needle_requirements = get_location_requirements(
        PINMASTER_OIL_QUEST_LOCATION
    )
    return tuple(
        _combine_room_graph_gate(requirement, needle_requirement)
        for requirement in requirements
        for needle_requirement in needle_requirements
    )


def get_goal_requirements(
    goal_key: str,
    flea_hunt_count: int = DEFAULT_FLEA_HUNT_GOAL_COUNT,
    pollip_heart_count: int = 0,
    spelling_bee_item_names: tuple[str, ...] | None = None,
) -> tuple[LocationRequirement, ...]:
    if pollip_heart_count < 0:
        raise ValueError("Pollip Heart count cannot be negative.")
    if pollip_heart_count not in (0, POLLIP_HEART_COUNT):
        raise ValueError(
            "Pollip Heart count must use the live quest threshold of "
            f"{POLLIP_HEART_COUNT} but received {pollip_heart_count!r}."
        )

    from ..alphabet_mode import (
        ALPHABET_ITEM_NAMES,
        SPELLING_BEE_GOAL_KEY,
    )

    if goal_key == SPELLING_BEE_GOAL_KEY:
        return (
            req(
                *(
                    ALPHABET_ITEM_NAMES
                    if spelling_bee_item_names is None
                    else spelling_bee_item_names
                ),
                crest=False,
            ),
        )

    if goal_key == FLEA_HUNT_GOAL_KEY:
        if not (
            MIN_FLEA_HUNT_GOAL_COUNT
            <= flea_hunt_count
            <= MAX_FLEA_HUNT_GOAL_COUNT
        ):
            raise ValueError(
                "Flea Hunt count must be between "
                f"{MIN_FLEA_HUNT_GOAL_COUNT} and "
                f"{MAX_FLEA_HUNT_GOAL_COUNT} but received "
                f"{flea_hunt_count!r}."
            )
        return (
            req(
                crest=False,
                item_counts=(
                    item_count(flea_hunt_count, *FLEA_ITEMS),
                ),
            ),
        )

    try:
        goal_event = GOAL_EVENT_BY_KEY[goal_key]
    except KeyError as exc:
        raise ValueError(f"Unknown Silksong goal option: {goal_key!r}") from exc

    if goal_key == 'cursed_ending':
        if pollip_heart_count:
            # Received Hearts update the native Shell Flower quest count.
            return (
                req(
                    goal_event,
                    item_counts=(
                        item_count(
                            pollip_heart_count,
                            POLLIP_HEART_ITEM,
                        ),
                    ),
                ),
            )

        # Combine one route per Heart source, preserving the movement alternatives
        combined_routes: tuple[LocationRequirement, ...] = (
            req(goal_event, crest=False),
        )
        for location_name in LOCATION_NAMES_BY_CATEGORY['PollipHeart']:
            source_requirements = get_location_requirements(location_name)
            expanded_sources = tuple(
                replace(
                    source_requirement,
                    all_of=(
                        *source_requirement.all_of,
                        *((any_of_item,) if any_of_item is not None else ()),
                    ),
                    any_of=(),
                )
                for source_requirement in source_requirements
                for any_of_item in (
                    source_requirement.any_of
                    if source_requirement.any_of
                    else (None,)
                )
            )
            combined_routes = tuple(dict.fromkeys(
                _combine_room_graph_gate(combined, source_requirement)
                for combined in combined_routes
                for source_requirement in expanded_sources
            ))
        return combined_routes

    return (req(goal_event),)
