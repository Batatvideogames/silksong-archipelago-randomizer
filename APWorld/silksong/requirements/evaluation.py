from __future__ import annotations
from ..directional_abilities import requirements as directional_requirements, split_requirement_counts
from ..display_names import clean_item_display_name
from ..locations import canonicalize_location_name
from BaseClasses import CollectionState
from collections import OrderedDict, deque
from dataclasses import dataclass
from functools import lru_cache
from types import MappingProxyType
from typing import Callable, Iterable, Mapping
from weakref import WeakKeyDictionary
from .coverage import (
    LOGIC_UNKNOWN_LOCATIONS,
    is_logic_unknown_location,
)
from .graph import (
    POLLIP_RITE_ROOM_NODE,
    _get_pollip_rite_room_requirements,
)
from .items import (
    CLOAK_REQUIRED_SKILL_ITEMS,
    CREST_ITEMS,
    LOGIC_ITEM_DEPENDENCIES,
    NON_ARCHITECT_CREST_ITEMS,
    POLLIP_HEART_COUNT,
    PROGRESSIVE_SWIFT_STEP_ITEM,
    SWIFT_STEP_ITEM,
    TRAILS_END_REQUIREMENT_OWNED_MAPS,
    TRAILS_END_REQUIREMENT_SHAKRA_STOCK,
    USABLE_SCUTTLEBRACE_REQUIREMENT,
    USABLE_SHARPDART_REQUIREMENT,
)
from .loadouts import (
    VANILLA_CREST_SLOT_COLORED_TOOL_REQUIREMENTS,
)
from .locations import (
    REQUIREMENTS,
    get_goal_requirements,
    get_location_requirements,
)
from .paths import (
    ABSTRACT_REQUIREMENTS,
    ADDITIONAL_START_NODES,
    BELLWAY_RANDOMIZED_STATIONS_REQUIREMENTS,
    BONE_BOTTOM_START_ROOT_REQUIREMENTS,
    DEFAULT_FLEA_HUNT_GOAL_COUNT,
    LEDGE_GRAB_CAPABILITY_REQUIREMENT,
    MOSS_GROTTO_WITHOUT_START_ROOT_REQUIREMENTS,
    PROFICIENT_COMBAT_REQUIREMENTS,
    RANDOMIZED_INNATE_CAPABILITY_REQUIREMENTS,
    STARTING_LOCATION_BONE_BOTTOM,
    STARTING_LOCATION_VANILLA,
    SWIM_CAPABILITY_REQUIREMENT,
    WARDENFLY_OPEN_BELLWAY_REQUIREMENTS,
    apply_additional_start,
    combat_requirement_overrides,
    eva_point_requirements,
    get_abstract_requirements,
    get_silk_and_soul_requirements,
    get_trails_end_requirements,
    normalize_starting_location_key,
    normalize_trails_end_requirement,
    technique_requirement_overrides,
)
from .types import (
    LocationRequirement,
    req,
)

@dataclass(frozen=True)
class _AbstractValuesSnapshot:
    """Cached results for one inventory"""

    abstract_values: Mapping[str, bool]
    item_counts: tuple[tuple[str, int], ...]
    has_crest: bool
    has_spear: bool


_ABSTRACT_VALUES_CACHE_LIMIT = 128
_ABSTRACT_VALUES_CACHE: WeakKeyDictionary[object, OrderedDict] = (
    WeakKeyDictionary()
)


def _player_inventory_signature(
    state: CollectionState,
    player: int,
) -> tuple[object, ...] | None:
    """Track inventory changes, skipping caching when prog_items is unavailable"""

    validation_signature = getattr(
        state,
        '_silksong_inventory_signature',
        None,
    )
    if validation_signature is not None:
        return validation_signature

    progression_items = getattr(state, 'prog_items', None)
    if progression_items is None:
        return None
    try:
        player_items = progression_items[player]
    except (KeyError, IndexError, TypeError):
        return None
    items_method = getattr(player_items, 'items', None)
    if not callable(items_method):
        return None
    return tuple(
        (str(name), int(count))
        for name, count in items_method()
        if count
    )


def _get_abstract_values_cache(
    state: CollectionState,
    player: int,
    cache_key: tuple[object, ...],
) -> _AbstractValuesSnapshot | None:
    try:
        state_cache = _ABSTRACT_VALUES_CACHE.get(state)
    except TypeError:
        return None
    if state_cache is None:
        return None
    snapshot = state_cache.get(cache_key)
    if snapshot is not None:
        state_cache.move_to_end(cache_key)
    return snapshot


def _store_abstract_values_cache(
    state: CollectionState,
    cache_key: tuple[object, ...],
    snapshot: _AbstractValuesSnapshot,
) -> None:
    try:
        state_cache = _ABSTRACT_VALUES_CACHE.setdefault(
            state,
            OrderedDict(),
        )
    except TypeError:
        return
    state_cache[cache_key] = snapshot
    state_cache.move_to_end(cache_key)
    while len(state_cache) > _ABSTRACT_VALUES_CACHE_LIMIT:
        state_cache.popitem(last=False)


def get_logic_item_dependencies(
    split_dash_and_sprint: bool = False,
    silk_heart_logic: bool = False,
) -> Mapping[str, tuple[str, ...]]:
    """Return dependencies that apply to the selected movement model."""

    dependencies = dict(LOGIC_ITEM_DEPENDENCIES) if silk_heart_logic else {}
    if split_dash_and_sprint:
        # Duplicate slot-data entries mean two progressive copies
        dependencies[SWIFT_STEP_ITEM] = (
            PROGRESSIVE_SWIFT_STEP_ITEM,
            PROGRESSIVE_SWIFT_STEP_ITEM,
        )
    return dependencies


_STATIC_ABSTRACT_REQUIREMENT_ITEMS = tuple(ABSTRACT_REQUIREMENTS.items())
_STATIC_BELLWAY_ABSTRACT_REQUIREMENT_ITEMS = tuple(
    (
        requirement_name,
        BELLWAY_RANDOMIZED_STATIONS_REQUIREMENTS
        if requirement_name == 'Path: Bellways'
        else WARDENFLY_OPEN_BELLWAY_REQUIREMENTS
        if requirement_name == 'Path: Wardenfly Capture'
        else alternatives,
    )
    for requirement_name, alternatives in _STATIC_ABSTRACT_REQUIREMENT_ITEMS
)
_STATIC_VANILLA_CREST_SLOT_ABSTRACT_REQUIREMENT_ITEMS = tuple(
    (
        requirement_name,
        VANILLA_CREST_SLOT_COLORED_TOOL_REQUIREMENTS.get(
            requirement_name,
            alternatives,
        ),
    )
    for requirement_name, alternatives in _STATIC_ABSTRACT_REQUIREMENT_ITEMS
)
_STATIC_BELLWAY_VANILLA_CREST_SLOT_ABSTRACT_REQUIREMENT_ITEMS = tuple(
    (
        requirement_name,
        BELLWAY_RANDOMIZED_STATIONS_REQUIREMENTS
        if requirement_name == 'Path: Bellways'
        else WARDENFLY_OPEN_BELLWAY_REQUIREMENTS
        if requirement_name == 'Path: Wardenfly Capture'
        else VANILLA_CREST_SLOT_COLORED_TOOL_REQUIREMENTS.get(
            requirement_name,
            alternatives,
        ),
    )
    for requirement_name, alternatives in _STATIC_ABSTRACT_REQUIREMENT_ITEMS
)


@lru_cache(maxsize=64)
def _get_static_abstract_requirement_items(
    allow_bellways_before_bell_beast: bool,
    randomized_crest_slots_enabled: bool,
    starting_location: str = STARTING_LOCATION_VANILLA,
    trails_end_requirement: str = TRAILS_END_REQUIREMENT_SHAKRA_STOCK,
    randomize_ledge_grab: bool = False,
    randomize_swim: bool = False,
    pollip_heart_count: int = 0,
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
) -> tuple[tuple[str, tuple[LocationRequirement, ...]], ...]:
    starting_location = normalize_starting_location_key(starting_location)
    trails_end_requirement = normalize_trails_end_requirement(
        trails_end_requirement
    )
    if pollip_heart_count not in (0, POLLIP_HEART_COUNT):
        raise ValueError(
            "Pollip Heart count must use the live quest threshold of "
            f"{POLLIP_HEART_COUNT} but received {pollip_heart_count!r}."
        )
    if randomized_crest_slots_enabled:
        requirement_items = (
            _STATIC_BELLWAY_ABSTRACT_REQUIREMENT_ITEMS
            if allow_bellways_before_bell_beast
            else _STATIC_ABSTRACT_REQUIREMENT_ITEMS
        )
    else:
        requirement_items = (
            _STATIC_BELLWAY_VANILLA_CREST_SLOT_ABSTRACT_REQUIREMENT_ITEMS
            if allow_bellways_before_bell_beast
            else _STATIC_VANILLA_CREST_SLOT_ABSTRACT_REQUIREMENT_ITEMS
        )

    if not randomized_crest_slots_enabled:
        eva_rules = eva_point_requirements(False)
        requirement_items = tuple((name, eva_rules.get(name, alternatives)) for name, alternatives in requirement_items)

    if silk_and_soul_points != 17:
        requirement_items = tuple(
            (name, get_silk_and_soul_requirements(silk_and_soul_points) if name == 'Event: Silk and Soul Offered' else alternatives)
            for name, alternatives in requirement_items
        )

    if steel_soul:
        from ..game_modes import RESTING_SITES_VISITED, resting_site_requirements
        requirement_items = tuple((name, resting_site_requirements(steel_soul_sites) if name == RESTING_SITES_VISITED else rules)
                                  for name, rules in requirement_items)
        requirement_items = tuple(
            (name, (req(crest=False),) if name == "Option: Steel Soul On" else () if name == "Option: Steel Soul Off" else alternatives)
            for name, alternatives in requirement_items
        )

    if bell_shrine_sanity:
        requirement_items = tuple(
            (name, (req(crest=False),) if name == "Option: Bellshrinesanity On" else () if name == "Option: Bellshrinesanity Off" else alternatives)
            for name, alternatives in requirement_items
        )

    if platforming_capability:
        requirement_items = tuple(
            (name, PROFICIENT_COMBAT_REQUIREMENTS if name == "Option: Proficient Movement" else alternatives)
            for name, alternatives in requirement_items
        )

    if flea_brew_jump_logic:
        requirement_items = tuple(
            (name, (req(crest=False),) if name == "Option: Flea Brew Jump Logic" else alternatives)
            for name, alternatives in requirement_items
        )

    if not sharpdart_logic:
        requirement_items = tuple(
            (name, () if name == USABLE_SHARPDART_REQUIREMENT else alternatives)
            for name, alternatives in requirement_items
        )

    technique_overrides = technique_requirement_overrides(
        heal_stall_tier, hazard_respawn_tier, scuttlebrace_tier,
        red_tool_stall_tier, crest_pogo_tier, naked_pogo_tier, needle_strike_tier, enemy_pogo_tier, drill_crystal_pogo_tier, damage_boost_tier,
        smart_tool_usage_tier, smart_skill_usage_tier, silk_skill_stall_tier, shaman_scuttle_slide_tier, voltvessel_water_pogo_tier, silk_soar_cancel_tier,
    )
    requirement_items = tuple((name, technique_overrides.get(name, alternatives)) for name, alternatives in requirement_items)

    if proficient_combat:
        combat_overrides = combat_requirement_overrides(proficient_combat)
        requirement_items = tuple(
            (name, combat_overrides.get(name, alternatives))
            for name, alternatives in requirement_items
        )

    if randomize_ledge_grab or randomize_swim:
        randomized_capabilities = {
            **(
                {
                    LEDGE_GRAB_CAPABILITY_REQUIREMENT: (
                        RANDOMIZED_INNATE_CAPABILITY_REQUIREMENTS[
                            LEDGE_GRAB_CAPABILITY_REQUIREMENT
                        ]
                    )
                }
                if randomize_ledge_grab
                else {}
            ),
            **(
                {
                    SWIM_CAPABILITY_REQUIREMENT: (
                        RANDOMIZED_INNATE_CAPABILITY_REQUIREMENTS[
                            SWIM_CAPABILITY_REQUIREMENT
                        ]
                    )
                }
                if randomize_swim
                else {}
            ),
        }
        requirement_items = tuple(
            (
                requirement_name,
                randomized_capabilities.get(
                    requirement_name,
                    alternatives,
                ),
            )
            for requirement_name, alternatives in requirement_items
        )

    overrides = directional_requirements(req, directional_abilities)
    overrides['Option: Elite Ball Knowledge'] = (req(crest=False),) if platforming_capability >= 2 else ()
    requirement_items = tuple((name, overrides.get(name, rules)) for name, rules in requirement_items)
    existing = {name for name, _ in requirement_items}
    requirement_items += tuple((name, rules) for name, rules in overrides.items() if name not in existing)
    if directional_abilities:
        requirement_items = tuple((name, split_requirement_counts(rules, directional_abilities))
                                 for name, rules in requirement_items)

    if starting_location in ADDITIONAL_START_NODES:
        adjusted_start = dict(requirement_items)
        apply_additional_start(adjusted_start, starting_location)
        requirement_items = tuple(adjusted_start.items())

    if (
        starting_location == STARTING_LOCATION_VANILLA
        and trails_end_requirement == TRAILS_END_REQUIREMENT_SHAKRA_STOCK
        and not pollip_heart_count
    ):
        return requirement_items

    return tuple(
        (
            requirement_name,
            MOSS_GROTTO_WITHOUT_START_ROOT_REQUIREMENTS
            if (
                starting_location == STARTING_LOCATION_BONE_BOTTOM
                and requirement_name == 'Path: Mosslands - Moss Grotto'
            )
            else BONE_BOTTOM_START_ROOT_REQUIREMENTS
            if (
                starting_location == STARTING_LOCATION_BONE_BOTTOM
                and requirement_name == 'Path: Mosslands - Bone Bottom'
            )
            else get_trails_end_requirements(trails_end_requirement)
            if (
                requirement_name == "Event: Trail's End Completed"
                and trails_end_requirement
                == TRAILS_END_REQUIREMENT_OWNED_MAPS
            )
            else _get_pollip_rite_room_requirements(pollip_heart_count)
            if (
                requirement_name == POLLIP_RITE_ROOM_NODE
                and pollip_heart_count
            )
            else alternatives,
        )
        for requirement_name, alternatives in requirement_items
    )


@dataclass(frozen=True)
class _AbstractWorklistPlan:
    requirement_names: tuple[str, ...]
    dependents_by_requirement: Mapping[str, tuple[str, ...]]


def _iter_abstract_references_for_worklist(
    requirement: LocationRequirement,
    known_requirements: frozenset[str],
    active_locations: tuple[str, ...] = (),
) -> Iterable[str]:
    yield from (
        reference
        for reference in (*requirement.all_of, *requirement.any_of)
        if reference in known_requirements
    )
    for reference in (*requirement.all_of, *requirement.any_of):
        yield from (
            dependency for dependency in LOGIC_ITEM_DEPENDENCIES.get(clean_item_display_name(reference), ())
            if dependency in known_requirements
        )
    for location_name in requirement.required_locations:
        canonical_name = canonicalize_location_name(location_name)
        if canonical_name in active_locations:
            continue
        next_active_locations = (*active_locations, canonical_name)
        for location_requirement in REQUIREMENTS.get(canonical_name, ()):
            yield from _iter_abstract_references_for_worklist(
                location_requirement,
                known_requirements,
                next_active_locations,
            )


@lru_cache(maxsize=16)
def _compile_abstract_worklist_plan(
    requirements_signature: tuple[
        tuple[str, tuple[LocationRequirement, ...]], ...
    ],
) -> _AbstractWorklistPlan:
    """Cache reverse dependencies until the graph changes"""

    requirement_names = tuple(
        name for name, _alternatives in requirements_signature
    )
    known_requirements = frozenset(requirement_names)
    dependents: dict[str, list[str]] = {
        name: [] for name in requirement_names
    }
    for owner_name, alternatives in requirements_signature:
        dependencies = {
            reference
            for requirement in alternatives
            for reference in _iter_abstract_references_for_worklist(
                requirement,
                known_requirements,
            )
        }
        for dependency_name in dependencies:
            dependents[dependency_name].append(owner_name)

    return _AbstractWorklistPlan(
        requirement_names=requirement_names,
        dependents_by_requirement={
            name: tuple(owners)
            for name, owners in dependents.items()
            if owners
        },
    )


@lru_cache(maxsize=64)
def _compile_static_abstract_worklist_plan(
    allow_bellways_before_bell_beast: bool,
    randomized_crest_slots_enabled: bool,
    starting_location: str = STARTING_LOCATION_VANILLA,
    trails_end_requirement: str = TRAILS_END_REQUIREMENT_SHAKRA_STOCK,
    randomize_ledge_grab: bool = False,
    randomize_swim: bool = False,
    pollip_heart_count: int = 0,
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
) -> _AbstractWorklistPlan:
    requirements_signature = _get_static_abstract_requirement_items(
        allow_bellways_before_bell_beast,
        randomized_crest_slots_enabled,
        starting_location,
        trails_end_requirement,
        randomize_ledge_grab,
        randomize_swim,
        pollip_heart_count,
        proficient_combat=proficient_combat,
        platforming_capability=platforming_capability,
        directional_abilities=directional_abilities,
        damage_boost_tier=damage_boost_tier,
        flea_brew_jump_logic=flea_brew_jump_logic,
        sharpdart_logic=sharpdart_logic,
        red_tool_stall_tier=red_tool_stall_tier,
        smart_tool_usage_tier=smart_tool_usage_tier,
        smart_skill_usage_tier=smart_skill_usage_tier,
        silk_skill_stall_tier=silk_skill_stall_tier,
        shaman_scuttle_slide_tier=shaman_scuttle_slide_tier,
        voltvessel_water_pogo_tier=voltvessel_water_pogo_tier,
        silk_soar_cancel_tier=silk_soar_cancel_tier,
        crest_pogo_tier=crest_pogo_tier,
        naked_pogo_tier=naked_pogo_tier,
        needle_strike_tier=needle_strike_tier,
        enemy_pogo_tier=enemy_pogo_tier,
        drill_crystal_pogo_tier=drill_crystal_pogo_tier,
        heal_stall_tier=heal_stall_tier,
        hazard_respawn_tier=hazard_respawn_tier,
        scuttlebrace_tier=scuttlebrace_tier,
        bell_shrine_sanity=bell_shrine_sanity,
        steel_soul=steel_soul,
        steel_soul_sites=steel_soul_sites,
        silk_and_soul_points=silk_and_soul_points,
    )
    return _compile_abstract_worklist_plan(requirements_signature)


def _matches_static_abstract_requirements(
    abstract_requirements: Mapping[
        str,
        tuple[LocationRequirement, ...],
    ],
    allow_bellways_before_bell_beast: bool,
    randomized_crest_slots_enabled: bool,
    starting_location: str = STARTING_LOCATION_VANILLA,
    trails_end_requirement: str = TRAILS_END_REQUIREMENT_SHAKRA_STOCK,
    randomize_ledge_grab: bool = False,
    randomize_swim: bool = False,
    pollip_heart_count: int = 0,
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
) -> bool:
    """Return whether this is the unchanged runtime graph."""

    expected_items = _get_static_abstract_requirement_items(
        allow_bellways_before_bell_beast,
        randomized_crest_slots_enabled,
        starting_location,
        trails_end_requirement,
        randomize_ledge_grab,
        randomize_swim,
        pollip_heart_count,
        proficient_combat=proficient_combat,
        platforming_capability=platforming_capability,
        directional_abilities=directional_abilities,
        damage_boost_tier=damage_boost_tier,
        flea_brew_jump_logic=flea_brew_jump_logic,
        sharpdart_logic=sharpdart_logic,
        red_tool_stall_tier=red_tool_stall_tier,
        smart_tool_usage_tier=smart_tool_usage_tier,
        smart_skill_usage_tier=smart_skill_usage_tier,
        silk_skill_stall_tier=silk_skill_stall_tier,
        shaman_scuttle_slide_tier=shaman_scuttle_slide_tier,
        voltvessel_water_pogo_tier=voltvessel_water_pogo_tier,
        silk_soar_cancel_tier=silk_soar_cancel_tier,
        crest_pogo_tier=crest_pogo_tier,
        naked_pogo_tier=naked_pogo_tier,
        needle_strike_tier=needle_strike_tier,
        enemy_pogo_tier=enemy_pogo_tier,
        drill_crystal_pogo_tier=drill_crystal_pogo_tier,
        heal_stall_tier=heal_stall_tier,
        hazard_respawn_tier=hazard_respawn_tier,
        scuttlebrace_tier=scuttlebrace_tier,
        bell_shrine_sanity=bell_shrine_sanity,
        steel_soul=steel_soul,
        steel_soul_sites=steel_soul_sites,
        silk_and_soul_points=silk_and_soul_points,
    )
    return (
        len(abstract_requirements) == len(expected_items)
        and all(
            abstract_requirements.get(requirement_name) is alternatives
            for requirement_name, alternatives in expected_items
        )
    )


def _compute_abstract_values(
    state: CollectionState,
    player: int,
    split_dash_and_sprint: bool = False,
    allow_bellways_before_bell_beast: bool = False,
    skips_tier: int = 0,
    randomized_crest_slots_enabled: bool = True,
    starting_location: str = STARTING_LOCATION_VANILLA,
    trails_end_requirement: str = TRAILS_END_REQUIREMENT_SHAKRA_STOCK,
    scuttlebrace_logic_enabled: bool = True,
    randomize_ledge_grab: bool = False,
    randomize_swim: bool = False,
    pollip_heart_count: int = 0,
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
    silk_heart_logic: bool = False,
) -> tuple[
    dict[str, bool],
    bool,
    bool,
    Callable[[str], bool],
    Callable[[str], int],
]:
    """Solve cyclic routes by revisiting only requirements whose inputs changed"""
    logic_item_dependencies = get_logic_item_dependencies(
        split_dash_and_sprint,
        silk_heart_logic=silk_heart_logic,
    )
    item_counts: dict[str, int] = {}

    inventory_signature = _player_inventory_signature(state, player)
    cache_key: tuple[object, ...] | None = None
    cached_snapshot: _AbstractValuesSnapshot | None = None
    if inventory_signature is not None:
        cache_key = (
            player,
            split_dash_and_sprint,
            silk_heart_logic,
            allow_bellways_before_bell_beast,
            skips_tier,
            randomized_crest_slots_enabled,
            normalize_starting_location_key(starting_location),
            normalize_trails_end_requirement(trails_end_requirement),
            scuttlebrace_logic_enabled,
            randomize_ledge_grab,
            randomize_swim,
            pollip_heart_count,
            proficient_combat,
            platforming_capability,
            directional_abilities,
            damage_boost_tier,
            flea_brew_jump_logic,
            sharpdart_logic,
            red_tool_stall_tier,
            smart_tool_usage_tier,
            smart_skill_usage_tier,
            silk_skill_stall_tier,
            shaman_scuttle_slide_tier,
            voltvessel_water_pogo_tier,
            silk_soar_cancel_tier,
            crest_pogo_tier,
            naked_pogo_tier,
            needle_strike_tier,
            enemy_pogo_tier,
            drill_crystal_pogo_tier,
            heal_stall_tier,
            hazard_respawn_tier,
            scuttlebrace_tier,
            bell_shrine_sanity,
            steel_soul,
            steel_soul_sites,
            silk_and_soul_points,
            inventory_signature,
            ABSTRACT_REQUIREMENTS.revision,
        )

    def count_item(item_name: str) -> int:
        canonical_name = clean_item_display_name(item_name)
        if canonical_name not in item_counts:
            count_method = getattr(state, "count", None)
            if callable(count_method):
                count = count_method(canonical_name, player)
            else:
                count = int(state.has(canonical_name, player))
            item_counts[canonical_name] = count
        return item_counts[canonical_name]

    def has_item(item_name: str) -> bool:
        canonical_name = clean_item_display_name(item_name)
        if (
            split_dash_and_sprint
            and canonical_name == SWIFT_STEP_ITEM
        ):
            return count_item(PROGRESSIVE_SWIFT_STEP_ITEM) >= 2
        return count_item(item_name) > 0

    if cache_key is not None:
        cached_snapshot = _get_abstract_values_cache(
            state,
            player,
            cache_key,
        )
    if cached_snapshot is not None:
        item_counts.update(cached_snapshot.item_counts)
        return (
            cached_snapshot.abstract_values,
            cached_snapshot.has_crest,
            cached_snapshot.has_spear,
            has_item,
            count_item,
        )

    has_crest = any(has_item(crest) for crest in CREST_ITEMS)
    has_spear = (
        has_item('Silkspear')
        and any(has_item(crest) for crest in NON_ARCHITECT_CREST_ITEMS)
    )

    abstract_requirements = get_abstract_requirements(
        allow_bellways_before_bell_beast,
        randomized_crest_slots_enabled,
        starting_location,
        trails_end_requirement,
        pollip_heart_count,
        randomize_ledge_grab=randomize_ledge_grab,
        randomize_swim=randomize_swim,
        proficient_combat=proficient_combat,
        platforming_capability=platforming_capability,
        directional_abilities=directional_abilities,
        damage_boost_tier=damage_boost_tier,
        flea_brew_jump_logic=flea_brew_jump_logic,
        sharpdart_logic=sharpdart_logic,
        red_tool_stall_tier=red_tool_stall_tier,
        smart_tool_usage_tier=smart_tool_usage_tier,
        smart_skill_usage_tier=smart_skill_usage_tier,
        silk_skill_stall_tier=silk_skill_stall_tier,
        shaman_scuttle_slide_tier=shaman_scuttle_slide_tier,
        voltvessel_water_pogo_tier=voltvessel_water_pogo_tier,
        silk_soar_cancel_tier=silk_soar_cancel_tier,
        crest_pogo_tier=crest_pogo_tier,
        naked_pogo_tier=naked_pogo_tier,
        needle_strike_tier=needle_strike_tier,
        enemy_pogo_tier=enemy_pogo_tier,
        drill_crystal_pogo_tier=drill_crystal_pogo_tier,
        heal_stall_tier=heal_stall_tier,
        hazard_respawn_tier=hazard_respawn_tier,
        scuttlebrace_tier=scuttlebrace_tier,
        bell_shrine_sanity=bell_shrine_sanity,
        steel_soul=steel_soul,
        steel_soul_sites=steel_soul_sites,
        silk_and_soul_points=silk_and_soul_points,
    )
    if _matches_static_abstract_requirements(
        abstract_requirements,
        allow_bellways_before_bell_beast,
        randomized_crest_slots_enabled,
        starting_location,
        trails_end_requirement,
        randomize_ledge_grab,
        randomize_swim,
        pollip_heart_count,
        proficient_combat=proficient_combat,
        platforming_capability=platforming_capability,
        directional_abilities=directional_abilities,
        damage_boost_tier=damage_boost_tier,
        flea_brew_jump_logic=flea_brew_jump_logic,
        sharpdart_logic=sharpdart_logic,
        red_tool_stall_tier=red_tool_stall_tier,
        smart_tool_usage_tier=smart_tool_usage_tier,
        smart_skill_usage_tier=smart_skill_usage_tier,
        silk_skill_stall_tier=silk_skill_stall_tier,
        shaman_scuttle_slide_tier=shaman_scuttle_slide_tier,
        voltvessel_water_pogo_tier=voltvessel_water_pogo_tier,
        silk_soar_cancel_tier=silk_soar_cancel_tier,
        crest_pogo_tier=crest_pogo_tier,
        naked_pogo_tier=naked_pogo_tier,
        needle_strike_tier=needle_strike_tier,
        enemy_pogo_tier=enemy_pogo_tier,
        drill_crystal_pogo_tier=drill_crystal_pogo_tier,
        heal_stall_tier=heal_stall_tier,
        hazard_respawn_tier=hazard_respawn_tier,
        scuttlebrace_tier=scuttlebrace_tier,
        bell_shrine_sanity=bell_shrine_sanity,
        steel_soul=steel_soul,
        steel_soul_sites=steel_soul_sites,
        silk_and_soul_points=silk_and_soul_points,
    ):
        worklist_plan = _compile_static_abstract_worklist_plan(
            allow_bellways_before_bell_beast,
            randomized_crest_slots_enabled,
            starting_location,
            trails_end_requirement,
            randomize_ledge_grab,
            randomize_swim,
            pollip_heart_count,
            proficient_combat=proficient_combat,
            platforming_capability=platforming_capability,
            directional_abilities=directional_abilities,
            damage_boost_tier=damage_boost_tier,
            flea_brew_jump_logic=flea_brew_jump_logic,
            sharpdart_logic=sharpdart_logic,
            red_tool_stall_tier=red_tool_stall_tier,
            smart_tool_usage_tier=smart_tool_usage_tier,
            smart_skill_usage_tier=smart_skill_usage_tier,
            silk_skill_stall_tier=silk_skill_stall_tier,
            shaman_scuttle_slide_tier=shaman_scuttle_slide_tier,
            voltvessel_water_pogo_tier=voltvessel_water_pogo_tier,
            silk_soar_cancel_tier=silk_soar_cancel_tier,
            crest_pogo_tier=crest_pogo_tier,
            naked_pogo_tier=naked_pogo_tier,
            needle_strike_tier=needle_strike_tier,
            enemy_pogo_tier=enemy_pogo_tier,
            drill_crystal_pogo_tier=drill_crystal_pogo_tier,
            heal_stall_tier=heal_stall_tier,
            hazard_respawn_tier=hazard_respawn_tier,
            scuttlebrace_tier=scuttlebrace_tier,
            bell_shrine_sanity=bell_shrine_sanity,
            steel_soul=steel_soul,
            steel_soul_sites=steel_soul_sites,
            silk_and_soul_points=silk_and_soul_points,
        )
    else:
        # Recompile when validation changes the graph
        worklist_plan = _compile_abstract_worklist_plan(
            tuple(abstract_requirements.items())
        )
    abstract_values = {
        requirement_name: False
        for requirement_name in worklist_plan.requirement_names
    }
    pending: deque[str] = deque(worklist_plan.requirement_names)
    queued = set(worklist_plan.requirement_names)

    def activate_if_satisfied(requirement_name: str) -> None:
        if abstract_values[requirement_name]:
            return
        if any(
            _satisfies_requirement_with_values(
                alternative,
                abstract_values,
                has_item,
                count_item,
                has_crest,
                has_spear,
                logic_item_dependencies,
                skips_tier,
                scuttlebrace_logic_enabled=scuttlebrace_logic_enabled,
            )
            for alternative in abstract_requirements[requirement_name]
        ):
            abstract_values[requirement_name] = True
            for owner_name in worklist_plan.dependents_by_requirement.get(
                requirement_name, (),
            ):
                if not abstract_values[owner_name] and owner_name not in queued:
                    pending.append(owner_name)
                    queued.add(owner_name)

    while pending:
        requirement_name = pending.popleft()
        queued.remove(requirement_name)
        activate_if_satisfied(requirement_name)

    if cache_key is not None:
        _store_abstract_values_cache(
            state,
            cache_key,
            _AbstractValuesSnapshot(
                abstract_values=MappingProxyType(abstract_values.copy()),
                item_counts=tuple(item_counts.items()),
                has_crest=has_crest,
                has_spear=has_spear,
            ),
        )

    return abstract_values, has_crest, has_spear, has_item, count_item


def _has_named_requirement_with_values(
    item_or_requirement_name: str,
    abstract_values: Mapping[str, bool],
    has_item: Callable[[str], bool],
    logic_item_dependencies: Mapping[str, tuple[str, ...]] = (
        LOGIC_ITEM_DEPENDENCIES
    ),
    scuttlebrace_logic_enabled: bool = True,
) -> bool:
    if (
        not scuttlebrace_logic_enabled
        and item_or_requirement_name == USABLE_SCUTTLEBRACE_REQUIREMENT
    ):
        return False
    if item_or_requirement_name in abstract_values:
        return abstract_values[item_or_requirement_name]
    canonical_name = clean_item_display_name(
        item_or_requirement_name
    )
    return (
        has_item(item_or_requirement_name)
        and (canonical_name not in CLOAK_REQUIRED_SKILL_ITEMS or any(has_item(crest) for crest in CREST_ITEMS))
        and all(
            abstract_values[dependency_name] if dependency_name in abstract_values else has_item(dependency_name)
            for dependency_name in logic_item_dependencies.get(
                canonical_name,
                (),
            )
        )
    )


def _satisfies_requirement_with_values(
    requirement: LocationRequirement,
    abstract_values: Mapping[str, bool],
    has_item: Callable[[str], bool],
    count_item: Callable[[str], int],
    has_crest: bool,
    has_spear: bool,
    logic_item_dependencies: Mapping[str, tuple[str, ...]] = (
        LOGIC_ITEM_DEPENDENCIES
    ),
    skips_tier: int = 0,
    active_locations: tuple[str, ...] = (),
    scuttlebrace_logic_enabled: bool = True,
) -> bool:
    if requirement.minimum_skip_tier > skips_tier:
        return False
    if requirement.require_any_crest and not has_crest:
        return False
    if requirement.require_silk_spear and not has_spear:
        return False
    if requirement.all_of and not all(
        _has_named_requirement_with_values(
            item_name,
            abstract_values,
            has_item,
            logic_item_dependencies,
            scuttlebrace_logic_enabled,
        )
        for item_name in requirement.all_of
    ):
        return False
    if requirement.any_of or requirement.minimum_any_of != 1:
        remaining = requirement.minimum_any_of
        for name in dict.fromkeys(requirement.any_of):
            if _has_named_requirement_with_values(
                    name, abstract_values, has_item, logic_item_dependencies, scuttlebrace_logic_enabled):
                remaining -= 1
                if remaining <= 0:
                    break
        if remaining > 0:
            return False
    if any(
        not _can_reach_required_location_with_values(
            location_name,
            abstract_values,
            has_item,
            count_item,
            has_crest,
            has_spear,
            logic_item_dependencies,
            skips_tier,
            active_locations,
            scuttlebrace_logic_enabled,
        )
        for location_name in requirement.required_locations
    ):
        return False
    if any(
        sum(count_item(item_name) for item_name in count_requirement.item_names)
        < count_requirement.minimum
        for count_requirement in requirement.item_counts
    ):
        return False
    return True


def _can_reach_required_location_with_values(
    location_name: str,
    abstract_values: Mapping[str, bool],
    has_item: Callable[[str], bool],
    count_item: Callable[[str], int],
    has_crest: bool,
    has_spear: bool,
    logic_item_dependencies: Mapping[str, tuple[str, ...]],
    skips_tier: int,
    active_locations: tuple[str, ...],
    scuttlebrace_logic_enabled: bool,
) -> bool:
    canonical_name = canonicalize_location_name(location_name)
    if canonical_name in LOGIC_UNKNOWN_LOCATIONS:
        return False
    if canonical_name in active_locations:
        return False
    alternatives = REQUIREMENTS.get(canonical_name)
    if not alternatives:
        return False
    next_active_locations = (*active_locations, canonical_name)
    return any(
        _satisfies_requirement_with_values(
            alternative,
            abstract_values,
            has_item,
            count_item,
            has_crest,
            has_spear,
            logic_item_dependencies,
            skips_tier,
            next_active_locations,
            scuttlebrace_logic_enabled,
        )
        for alternative in alternatives
    )


def _has_named_requirement(
    item_or_requirement_name: str,
    state: CollectionState,
    player: int,
    seen: tuple[str, ...] = (),
    split_dash_and_sprint: bool = False,
    allow_bellways_before_bell_beast: bool = False,
    skips_tier: int = 0,
    randomized_crest_slots_enabled: bool = True,
    starting_location: str = STARTING_LOCATION_VANILLA,
    trails_end_requirement: str = TRAILS_END_REQUIREMENT_SHAKRA_STOCK,
    scuttlebrace_logic_enabled: bool = True,
    randomize_ledge_grab: bool = False,
    randomize_swim: bool = False,
    pollip_heart_count: int = 0,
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
    silk_heart_logic: bool = False,
) -> bool:
    # Uses solved graph values, so seen is unused
    del seen
    logic_item_dependencies = get_logic_item_dependencies(
        split_dash_and_sprint,
        silk_heart_logic=silk_heart_logic,
    )
    abstract_values, _, _, has_item, _ = _compute_abstract_values(
        state,
        player,
        split_dash_and_sprint,
        allow_bellways_before_bell_beast,
        skips_tier,
        randomized_crest_slots_enabled,
        starting_location,
        trails_end_requirement,
        scuttlebrace_logic_enabled,
        randomize_ledge_grab,
        randomize_swim,
        pollip_heart_count,
        proficient_combat=proficient_combat,
        platforming_capability=platforming_capability,
        directional_abilities=directional_abilities,
        damage_boost_tier=damage_boost_tier,
        flea_brew_jump_logic=flea_brew_jump_logic,
        sharpdart_logic=sharpdart_logic,
        red_tool_stall_tier=red_tool_stall_tier,
        smart_tool_usage_tier=smart_tool_usage_tier,
        smart_skill_usage_tier=smart_skill_usage_tier,
        silk_skill_stall_tier=silk_skill_stall_tier,
        shaman_scuttle_slide_tier=shaman_scuttle_slide_tier,
        voltvessel_water_pogo_tier=voltvessel_water_pogo_tier,
        silk_soar_cancel_tier=silk_soar_cancel_tier,
        crest_pogo_tier=crest_pogo_tier,
        naked_pogo_tier=naked_pogo_tier,
        needle_strike_tier=needle_strike_tier,
        enemy_pogo_tier=enemy_pogo_tier,
        drill_crystal_pogo_tier=drill_crystal_pogo_tier,
        heal_stall_tier=heal_stall_tier,
        hazard_respawn_tier=hazard_respawn_tier,
        scuttlebrace_tier=scuttlebrace_tier,
        bell_shrine_sanity=bell_shrine_sanity,
        steel_soul=steel_soul,
        steel_soul_sites=steel_soul_sites,
        silk_and_soul_points=silk_and_soul_points,
        silk_heart_logic=silk_heart_logic,
    )
    return _has_named_requirement_with_values(
        item_or_requirement_name,
        abstract_values,
        has_item,
        logic_item_dependencies,
        scuttlebrace_logic_enabled,
    )


def _satisfies_requirement(
    requirement: LocationRequirement,
    state: CollectionState,
    player: int,
    seen: tuple[str, ...] = (),
    split_dash_and_sprint: bool = False,
    skips_tier: int = 0,
    randomized_crest_slots_enabled: bool = True,
    starting_location: str = STARTING_LOCATION_VANILLA,
    trails_end_requirement: str = TRAILS_END_REQUIREMENT_SHAKRA_STOCK,
    scuttlebrace_logic_enabled: bool = True,
    randomize_ledge_grab: bool = False,
    randomize_swim: bool = False,
    pollip_heart_count: int = 0,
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
    silk_heart_logic: bool = False,
) -> bool:
    # Uses solved graph values, so seen is unused
    del seen
    logic_item_dependencies = get_logic_item_dependencies(
        split_dash_and_sprint,
        silk_heart_logic=silk_heart_logic,
    )
    abstract_values, has_crest, has_spear, has_item, count_item = (
        _compute_abstract_values(
            state,
            player,
            split_dash_and_sprint,
            False,
            skips_tier,
            randomized_crest_slots_enabled,
            starting_location,
            trails_end_requirement,
            scuttlebrace_logic_enabled,
            randomize_ledge_grab,
            randomize_swim,
            pollip_heart_count,
            proficient_combat=proficient_combat,
            platforming_capability=platforming_capability,
            directional_abilities=directional_abilities,
            damage_boost_tier=damage_boost_tier,
            flea_brew_jump_logic=flea_brew_jump_logic,
            sharpdart_logic=sharpdart_logic,
            red_tool_stall_tier=red_tool_stall_tier,
            smart_tool_usage_tier=smart_tool_usage_tier,
            smart_skill_usage_tier=smart_skill_usage_tier,
            silk_skill_stall_tier=silk_skill_stall_tier,
            shaman_scuttle_slide_tier=shaman_scuttle_slide_tier,
            voltvessel_water_pogo_tier=voltvessel_water_pogo_tier,
            silk_soar_cancel_tier=silk_soar_cancel_tier,
            crest_pogo_tier=crest_pogo_tier,
            naked_pogo_tier=naked_pogo_tier,
            needle_strike_tier=needle_strike_tier,
            enemy_pogo_tier=enemy_pogo_tier,
            drill_crystal_pogo_tier=drill_crystal_pogo_tier,
            heal_stall_tier=heal_stall_tier,
            hazard_respawn_tier=hazard_respawn_tier,
            scuttlebrace_tier=scuttlebrace_tier,
            bell_shrine_sanity=bell_shrine_sanity,
            steel_soul=steel_soul,
            steel_soul_sites=steel_soul_sites,
            silk_and_soul_points=silk_and_soul_points,
            silk_heart_logic=silk_heart_logic,
        )
    )
    return _satisfies_requirement_with_values(
        requirement,
        abstract_values,
        has_item,
        count_item,
        has_crest,
        has_spear,
        logic_item_dependencies,
        skips_tier,
        scuttlebrace_logic_enabled=scuttlebrace_logic_enabled,
    )


def make_requirements_rule(
    requirements: tuple[LocationRequirement, ...],
    player: int,
    split_dash_and_sprint: bool = False,
    allow_bellways_before_bell_beast: bool = False,
    skips_tier: int = 0,
    randomized_crest_slots_enabled: bool = True,
    starting_location: str = STARTING_LOCATION_VANILLA,
    trails_end_requirement: str = TRAILS_END_REQUIREMENT_SHAKRA_STOCK,
    scuttlebrace_logic_enabled: bool = True,
    randomize_ledge_grab: bool = False,
    randomize_swim: bool = False,
    pollip_heart_count: int = 0,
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
    silk_heart_logic: bool = False,
):
    requirements = split_requirement_counts(requirements, directional_abilities)
    def access_rule(state: CollectionState) -> bool:
        logic_item_dependencies = get_logic_item_dependencies(
            split_dash_and_sprint,
            silk_heart_logic=silk_heart_logic,
        )
        abstract_values, has_crest, has_spear, has_item, count_item = (
            _compute_abstract_values(
                state,
                player,
                split_dash_and_sprint,
                allow_bellways_before_bell_beast,
                skips_tier,
                randomized_crest_slots_enabled,
                starting_location,
                trails_end_requirement,
                scuttlebrace_logic_enabled,
                randomize_ledge_grab,
                randomize_swim,
                pollip_heart_count,
                proficient_combat=proficient_combat,
                platforming_capability=platforming_capability,
                directional_abilities=directional_abilities,
                damage_boost_tier=damage_boost_tier,
                flea_brew_jump_logic=flea_brew_jump_logic,
                sharpdart_logic=sharpdart_logic,
                red_tool_stall_tier=red_tool_stall_tier,
                smart_tool_usage_tier=smart_tool_usage_tier,
                smart_skill_usage_tier=smart_skill_usage_tier,
                silk_skill_stall_tier=silk_skill_stall_tier,
                shaman_scuttle_slide_tier=shaman_scuttle_slide_tier,
                voltvessel_water_pogo_tier=voltvessel_water_pogo_tier,
                silk_soar_cancel_tier=silk_soar_cancel_tier,
                crest_pogo_tier=crest_pogo_tier,
                naked_pogo_tier=naked_pogo_tier,
                needle_strike_tier=needle_strike_tier,
                enemy_pogo_tier=enemy_pogo_tier,
                drill_crystal_pogo_tier=drill_crystal_pogo_tier,
                heal_stall_tier=heal_stall_tier,
                hazard_respawn_tier=hazard_respawn_tier,
                scuttlebrace_tier=scuttlebrace_tier,
                bell_shrine_sanity=bell_shrine_sanity,
                steel_soul=steel_soul,
                steel_soul_sites=steel_soul_sites,
                silk_and_soul_points=silk_and_soul_points,
                silk_heart_logic=silk_heart_logic,
            )
        )
        return any(
            _satisfies_requirement_with_values(
                requirement,
                abstract_values,
                has_item,
                count_item,
                has_crest,
                has_spear,
                logic_item_dependencies,
                skips_tier,
                scuttlebrace_logic_enabled=scuttlebrace_logic_enabled,
            )
            for requirement in requirements
        )

    return access_rule


def make_rule(
    location_name: str,
    player: int,
    split_dash_and_sprint: bool = False,
    allow_bellways_before_bell_beast: bool = False,
    skips_tier: int = 0,
    crest_slot_memory_locket_count: int = 0,
    randomized_crest_slots_enabled: bool = True,
    starting_location: str = STARTING_LOCATION_VANILLA,
    trails_end_requirement: str = TRAILS_END_REQUIREMENT_SHAKRA_STOCK,
    scuttlebrace_logic_enabled: bool = True,
    randomize_ledge_grab: bool = False,
    randomize_swim: bool = False,
    pollip_heart_count: int = 0,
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
    silk_heart_logic: bool = False,
):
    if is_logic_unknown_location(location_name):
        return lambda _state: False
    return make_requirements_rule(
        get_location_requirements(
            location_name,
            crest_slot_memory_locket_count,
            pollip_heart_count,
        ),
        player,
        split_dash_and_sprint,
        allow_bellways_before_bell_beast,
        skips_tier,
        randomized_crest_slots_enabled,
        starting_location,
        trails_end_requirement,
        scuttlebrace_logic_enabled,
        randomize_ledge_grab,
        randomize_swim,
        pollip_heart_count,
        proficient_combat=proficient_combat,
        platforming_capability=platforming_capability,
        directional_abilities=directional_abilities,
        damage_boost_tier=damage_boost_tier,
        flea_brew_jump_logic=flea_brew_jump_logic,
        sharpdart_logic=sharpdart_logic,
        red_tool_stall_tier=red_tool_stall_tier,
        smart_tool_usage_tier=smart_tool_usage_tier,
        smart_skill_usage_tier=smart_skill_usage_tier,
        silk_skill_stall_tier=silk_skill_stall_tier,
        shaman_scuttle_slide_tier=shaman_scuttle_slide_tier,
        voltvessel_water_pogo_tier=voltvessel_water_pogo_tier,
        silk_soar_cancel_tier=silk_soar_cancel_tier,
        crest_pogo_tier=crest_pogo_tier,
        naked_pogo_tier=naked_pogo_tier,
        needle_strike_tier=needle_strike_tier,
        enemy_pogo_tier=enemy_pogo_tier,
        drill_crystal_pogo_tier=drill_crystal_pogo_tier,
        heal_stall_tier=heal_stall_tier,
        hazard_respawn_tier=hazard_respawn_tier,
        scuttlebrace_tier=scuttlebrace_tier,
        bell_shrine_sanity=bell_shrine_sanity,
        steel_soul=steel_soul,
        steel_soul_sites=steel_soul_sites,
        silk_and_soul_points=silk_and_soul_points,
        silk_heart_logic=silk_heart_logic,
    )


def make_goal_rule(
    goal_key: str,
    player: int,
    split_dash_and_sprint: bool = False,
    flea_hunt_count: int = DEFAULT_FLEA_HUNT_GOAL_COUNT,
    allow_bellways_before_bell_beast: bool = False,
    skips_tier: int = 0,
    randomized_crest_slots_enabled: bool = True,
    starting_location: str = STARTING_LOCATION_VANILLA,
    pollip_heart_count: int = 0,
    trails_end_requirement: str = TRAILS_END_REQUIREMENT_SHAKRA_STOCK,
    scuttlebrace_logic_enabled: bool = True,
    spelling_bee_item_names: tuple[str, ...] | None = None,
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
    silk_heart_logic: bool = False,
):
    return make_requirements_rule(
        get_goal_requirements(
            goal_key,
            flea_hunt_count,
            pollip_heart_count,
            spelling_bee_item_names,
        ),
        player,
        split_dash_and_sprint,
        allow_bellways_before_bell_beast,
        skips_tier,
        randomized_crest_slots_enabled,
        starting_location,
        trails_end_requirement,
        scuttlebrace_logic_enabled,
        randomize_ledge_grab,
        randomize_swim,
        pollip_heart_count,
        proficient_combat=proficient_combat,
        platforming_capability=platforming_capability,
        directional_abilities=directional_abilities,
        damage_boost_tier=damage_boost_tier,
        flea_brew_jump_logic=flea_brew_jump_logic,
        sharpdart_logic=sharpdart_logic,
        red_tool_stall_tier=red_tool_stall_tier,
        smart_tool_usage_tier=smart_tool_usage_tier,
        smart_skill_usage_tier=smart_skill_usage_tier,
        silk_skill_stall_tier=silk_skill_stall_tier,
        shaman_scuttle_slide_tier=shaman_scuttle_slide_tier,
        voltvessel_water_pogo_tier=voltvessel_water_pogo_tier,
        silk_soar_cancel_tier=silk_soar_cancel_tier,
        crest_pogo_tier=crest_pogo_tier,
        naked_pogo_tier=naked_pogo_tier,
        needle_strike_tier=needle_strike_tier,
        enemy_pogo_tier=enemy_pogo_tier,
        drill_crystal_pogo_tier=drill_crystal_pogo_tier,
        heal_stall_tier=heal_stall_tier,
        hazard_respawn_tier=hazard_respawn_tier,
        scuttlebrace_tier=scuttlebrace_tier,
        bell_shrine_sanity=bell_shrine_sanity,
        steel_soul=steel_soul,
        steel_soul_sites=steel_soul_sites,
        silk_and_soul_points=silk_and_soul_points,
        silk_heart_logic=silk_heart_logic,
    )
