from __future__ import annotations

from .. import enemy_souls

from ..directional_abilities import requirements as directional_requirements, split_requirement_counts

from ..combat import SKILLS_BY_TIER, TOOLS_BY_TIER, build_requirements as build_combat_requirements
from ..eva import EVA_NODE, EVA_REWARDS, EVA_POINT, EVA_POINT_SOURCES, EVA_CREST_SLOTS, EVOLVED_HUNTER, YELLOW_VESTICREST, BLUE_VESTICREST

from collections import Counter, OrderedDict, deque
from dataclasses import dataclass, field, replace
from functools import lru_cache
from itertools import combinations, product
from types import MappingProxyType
from typing import Callable, Dict, Iterable, Mapping
from weakref import WeakKeyDictionary

from BaseClasses import CollectionState

from ..display_names import (
    FLEA_ITEM_NAMES,
    clean_item_display_name,
)
from ..minor_pickups import (
    ACTIVE_MINOR_PICKUP_LOCATION_NAMES,
    MINOR_PICKUP_SOURCE,
)
from ..lore_tablets import (
    LORE_TABLET_JUNK_ONLY_LOCATION_NAMES,
    LORE_TABLET_SOURCES,
)
from ..minor_caches import (
    ACTIVE_MINOR_CACHE_LOCATION_NAMES,
    MINOR_CACHE_SOURCE,
)
from ..locations import (
    COURIER_DELIVERY_WISH_LOCATION_NAMES,
    CARDINIUS_CYLINDER_ITEM_BY_TURN_IN_LOCATION,
    INDIVIDUAL_RELIC_TURN_IN_ITEM_NAMES,
    LOCATION_NAMES_BY_CATEGORY,
    MASK_SHARD_LOCATION_NAMES,
    NEEDLE_UPGRADE_LOCATION_NAMES,
    PINMASTER_OIL_QUEST_LOCATION,
    QUEST_LOCATION_NAMES,
    RETIRED_LOCATION_NAMES,
    SCROUNGE_RELIC_ITEM_BY_TURN_IN_LOCATION,
    SCROUNGE_RELIC_ITEM_NAMES,
    SILK_HEART_LOCATION_NAMES,
    SPOOL_FRAGMENT_LOCATION_NAMES,
    canonicalize_location_name,
    location_data_table,
)
from ..room_graph import load_room_graph
from ..room_graph_cache import load_compiled_room_graph
from ..room_graph_logic import (
    CompiledRoomClause,
    CompiledRoomGraph,
    SPOOL_FRAGMENT_COUNT_ITEM,
    room_event_name,
    room_node_name,
)
from ..wish_events import (
    SILK_AND_SOUL_LACE_DEFEATED_ITEM,
    SILK_AND_SOUL_MANDATORY_EVENTS,
    SILK_AND_SOUL_MANDATORY_WISH_ITEM,
    SILK_AND_SOUL_WISH_HALF_POINT_ITEM,
    SILK_AND_SOUL_WISH_POINT_ITEM,
    SONGCLAVE_BOARD_COMPLETION_ITEM,
    WISH_LOGIC_EVENTS,
    WISH_LOGIC_EVENT_ITEM_NAMES,
)

# Each location has an act, a nearby path and any extra requirements

from ..sea_of_sorrow import SEAFARER_ITEM

from .items import (
    ACT_ORDER,
    ALL_RANDOMIZED_TOOL_SLOT_ITEM_NAMES,
    ARCHITECTS_KEY_ITEM,
    BLUE_TOOL_SLOT,
    BROODFEAST_SEARED_TOOL_ITEMS,
    BROODFEAST_SHREDDED_TOOL_ITEMS,
    BROODFEAST_SKEWERED_TOOL_ITEMS,
    CLOAK_REQUIRED_SKILL_ITEMS,
    CRAFTMETAL_ITEM,
    CRAFTMETAL_MAXIMUM_CONSUMPTION,
    CRAFTMETAL_PURCHASE_LOCATIONS,
    CRAWFATHER_LOCATION,
    CRAW_SUMMONS_ITEM,
    CREST_ITEMS,
    CREST_SLOT_LOCATION_NAMES,
    FLEA_ITEMS,
    JUDGE_BELL_ITEMS,
    KEY_OF_APOSTATE_ITEM,
    LOGIC_ITEM_DEPENDENCIES,
    MEMORY_LOCKET_ITEM,
    MOSSBERRY_ITEM,
    NATIVE_BLUE_SLOT_CREST_ITEMS,
    NATIVE_TOOL_SLOT_COLORS_BY_CREST,
    NATIVE_TOOL_SLOT_COUNTS_BY_CREST,
    NATIVE_YELLOW_SLOT_CREST_ITEMS,
    NON_ARCHITECT_CREST_ITEMS,
    NON_SHAMAN_CREST_ITEMS,
    OPTION_DEPENDENT_PROGRESSION_ITEM_NAMES,
    PALE_OIL_ITEM,
    PATH_ORDER,
    POLLIP_HEART_COUNT,
    POLLIP_HEART_ITEM,
    POLLIP_HEART_SOURCE_LOCATION_NAMES,
    PROGRESSIVE_NEEDLE_UPGRADE_ITEM,
    PROGRESSIVE_SWIFT_STEP_ITEM,
    RANDOMIZED_BLUE_SLOT_ITEMS_BY_CREST,
    RANDOMIZED_BLUE_SLOT_ITEM_NAMES,
    RANDOMIZED_TOOL_SLOT_ITEMS_BY_COLOR_AND_CREST,
    RANDOMIZED_YELLOW_SLOT_ITEMS_BY_CREST,
    RED_TOOL_SLOT,
    RITE_OF_REBIRTH_EVENT,
    ROSARY_BANK_GATED_LOCATIONS,
    RUINED_TOOL_ITEM,
    RUINED_TOOL_REPAIR_LOCATIONS,
    SHAKRA_MAP_ITEMS,
    SHAKRA_MAP_LOCATIONS,
    SHELLWOOD_LONGPIN_MOVEMENT_ITEMS,
    SILKEATER_ITEM,
    SILK_HEART_ITEM,
    SILK_HEART_TRAVERSAL_ITEMS,
    SILK_RECOVERY_REQUIREMENT,
    SIMPLE_KEY_DEEP_DOCKS,
    SIMPLE_KEY_GREEN_PRINCE,
    SIMPLE_KEY_ITEMS,
    SIMPLE_KEY_ROSARY_BANK,
    SIMPLE_KEY_WORMWAYS,
    SKILL_ITEMS,
    SPOOL_FRAGMENT_ITEM_NAMES,
    STATIC_MAP_ITEMS,
    SUPPORTED_TRAILS_END_REQUIREMENTS,
    SURGEONS_KEY_ITEM,
    SWIFT_STEP_ITEM,
    SWIFT_STEP_OR_SPRINT_ITEMS,
    THREEFOLD_MELODY_ITEMS,
    TOOL_SLOT_COLORS,
    TRAILS_END_REQUIREMENT_OWNED_MAPS,
    TRAILS_END_REQUIREMENT_SHAKRA_STOCK,
    USABLE_CINDRIL_LOADOUT_REQUIREMENT,
    USABLE_FLEA_BREW_REQUIREMENT,
    USABLE_MAGMA_BELL_REQUIREMENT,
    USABLE_NEEDLE_PHIAL_REQUIREMENT,
    USABLE_RUNE_RAGE_REQUIREMENT,
    USABLE_SCUTTLEBRACE_REQUIREMENT,
    USABLE_SHARPDART_REQUIREMENT,
    USABLE_THREAD_STORM_REQUIREMENT,
    WHITE_KEY_ITEM,
    YELLOW_TOOL_SLOT,
)

from .types import (
    ItemCountRequirement,
    LocationRequirement,
    area,
    item_count,
    req,
)

from .graph import (
    ABYSS_ESCAPED_EVENT,
    BUGS_OF_PHARLOOM_REWARD_LOCATIONS,
    COMPILED_ROOM_GRAPH,
    MAPPER_GRAPH_ENABLED,
    POLLIP_RITE_ROOM_NODE,
    ROOM_CHECK_REQUIREMENTS,
    ROOM_EVENT_REQUIREMENTS,
    ROOM_GRAPH_CANONICAL_CHECK_NAMES,
    ROOM_GRAPH_QUARANTINED_CHECK_NAMES,
    ROOM_NODE_REQUIREMENTS,
    SINNER_MISSING_BROTHER_COMMUNITY_EVENT_COMPILED,
    SINNER_MISSING_BROTHER_LOCATION,
    SINNER_MISSING_COURIER_EVENT,
    SINNER_ROAD_EXACT_COMMUNITY_CHECK_NAMES,
    SINNER_ROAD_NON_COMMUNITY_FALLBACK_CHECK_NAMES,
    SINNER_ROAD_UNRESOLVED_COMMUNITY_CHECK_NAMES,
    _CANONICAL_ROOM_GRAPH_CHECK_REQUIREMENTS,
    _CANONICAL_ROOM_GRAPH_CHECK_SOURCE_IDS,
    _POLLIP_RITE_BASE_REQUIREMENTS,
    _SINNER_MISSING_BROTHER_COMMUNITY_CLAUSES,
    _SOURCE_COMPILED_ROOM_GRAPH,
    _canonicalize_compiled_checks,
    _compiled_room_clause_requirement,
    _eva_clauses,
    _get_pollip_rite_room_requirements,
    _quest_item_clauses,
    _quest_item_nodes,
)

from .coverage import (
    ALLOWED_DEAD_PATHS,
    ALWAYS_JUNK_ONLY_MISSABLE_LOCATIONS,
    HELD_MINOR_PICKUP_LOCATIONS,
    JUNK_ONLY_LOCATIONS,
    JUNK_ONLY_QUEST_LOCATIONS,
    LOGIC_PASS_A_LOCATIONS,
    LOGIC_PASS_A_PROGRESSION_LOCATIONS,
    LOGIC_PASS_A_QUEST_LOCATIONS,
    LOGIC_UNKNOWN_LOCATIONS,
    MANUALLY_VERIFIED_MINOR_CACHE_LOCATIONS,
    PLAYTEST_LOCATIONS,
    PROGRESSION_SAFE_CENSUS_LOCATIONS,
    PROGRESSION_SAFE_QUEST_LOCATIONS,
    ROOM_GRAPH_PROMOTED_FALLBACK_LOCATIONS,
    TEMPORARILY_UNVERIFIED_KEY_OR_QUEST_LOCATIONS,
    TEMPORARILY_UNVERIFIED_SHARED_CHECK_LOCATIONS,
    UNVERIFIED_PROGRESSION_LOCATIONS,
    VERIFIED_MINOR_PICKUP_LOCATIONS,
    _LOGIC_PASS_A_LOCATION_SOURCES,
    _LOGIC_PASS_A_PROGRESSION_CANDIDATES,
    _LOGIC_PASS_A_QUEST_LOCATION_SOURCES,
    _PLAYTEST_LOCATION_SOURCES,
    is_logic_unknown_location,
)

from .loadouts import (
    COLORED_TOOL_ACTIVATION_ITEMS,
    COLORED_TOOL_LOADOUTS,
    EQUIPPED_COLORED_TOOL_REQUIREMENTS,
    EQUIPPED_SILK_SKILL_REQUIREMENTS,
    OPTION_DEPENDENT_CREST_SLOT_ITEM_NAMES,
    VANILLA_CREST_SLOT_COLORED_TOOL_REQUIREMENTS,
    VANILLA_VOLT_SKILL_REQUIREMENTS,
    VOLT_SKILL_REQUIREMENTS,
    _build_equipped_colored_tool_requirements,
    _build_route_loadout_requirements,
)

from .paths import (
    ABSTRACT_REQUIREMENTS,
    ACT_ONE_GOAL_EVENT,
    ACT_REQUIREMENTS,
    ACT_TWO_GOAL_EVENT,
    ADDITIONAL_START_NODES,
    BELLWAY_MENU_NODE,
    BELLWAY_RANDOMIZED_STATIONS_REQUIREMENTS,
    BONE_BOTTOM_BELLWAY_EVENT,
    BONE_BOTTOM_BELLWAY_NODE,
    BONE_BOTTOM_START_ROOT_REQUIREMENTS,
    CURSED_ENDING_GOAL_EVENT,
    DEFAULT_FLEA_HUNT_GOAL_COUNT,
    DONATION_CAPACITY_EVENTS,
    EVENT_REQUIREMENTS,
    FINAL_GOAL_EVENT,
    FLEA_HUNT_GOAL_KEY,
    GOAL_EVENT_BY_KEY,
    INNATE_CAPABILITY_REQUIREMENTS,
    LAST_JUDGE_ROOM_EVENT,
    LEDGE_GRAB_CAPABILITY_REQUIREMENT,
    MAPPER_UNRESOLVED_LEGACY_REFERENCES,
    MAX_FLEA_HUNT_GOAL_COUNT,
    MIN_FLEA_HUNT_GOAL_COUNT,
    MOSS_GROTTO_WITHOUT_START_ROOT_REQUIREMENTS,
    PATH_REQUIREMENTS,
    PROFICIENT_COMBAT_REQUIREMENT,
    PROFICIENT_COMBAT_REQUIREMENTS,
    RANDOMIZED_INNATE_CAPABILITY_REQUIREMENTS,
    SLAB_ENTRANCE_EVENT,
    STARTING_LOCATION_BONE_BOTTOM,
    STARTING_LOCATION_VANILLA,
    SUPPORTED_STARTING_LOCATIONS,
    SWIM_CAPABILITY_REQUIREMENT,
    WARDENFLY_OPEN_BELLWAY_REQUIREMENTS,
    _BLASTED_STEPS_ACCESS_PATHS,
    _VersionedRequirementMap,
    _verdania_shard_requirements,
    _void_mass_requirements,
    _volatile_flintbeetle_act_one_requirement,
    apply_additional_start,
    bone_bottom_bellway_requirements,
    combat_requirement_overrides,
    eva_point_requirements,
    get_abstract_requirements,
    get_silk_and_soul_requirements,
    get_trails_end_map_requirements,
    get_trails_end_requirements,
    grindle_access,
    normalize_starting_location_key,
    normalize_trails_end_requirement,
    technique_requirement_overrides,
)

from .location_data import (
    LAST_AUDIENCE_REQUIREMENTS,
    MINOR_CACHE_AREA_BY_MAP_REGION,
    MINOR_PICKUP_AREA_BY_SCENE,
    PINSTRESS_BATTLE_REQUIREMENT,
    REQUIREMENT_ROW_SOURCE,
    _minor_cache_requirement,
    _minor_pickup_requirement,
)

from .locations import (
    REQUIREMENTS,
    REQUIREMENT_ROWS,
    _CANONICAL_REQUIREMENT_ROW_SOURCE,
    _ESTABLISHED_REQUIREMENTS_BY_LOCATION,
    _ROOM_GRAPH_ESTABLISHED_ONLY_LOCATIONS,
    _ROOM_GRAPH_EXTERNAL_SOURCE_ALTERNATIVES,
    _ROOM_GRAPH_PRESERVED_LOCAL_GATES,
    _attach_preserved_local_gates,
    _authoritative_requirement_rows,
    _combine_room_graph_gate,
    _compile_requirements,
    _merge_item_count_requirements,
    _world_order,
    enemy_journal_requirements,
    get_crawfather_requirements,
    get_goal_requirements,
    get_location_requirements,
    get_pinmaster_oil_requirements,
    journal_graph,
    journal_requirements,
)

from .evaluation import (
    _ABSTRACT_VALUES_CACHE,
    _ABSTRACT_VALUES_CACHE_LIMIT,
    _AbstractValuesSnapshot,
    _AbstractWorklistPlan,
    _STATIC_ABSTRACT_REQUIREMENT_ITEMS,
    _STATIC_BELLWAY_ABSTRACT_REQUIREMENT_ITEMS,
    _STATIC_BELLWAY_VANILLA_CREST_SLOT_ABSTRACT_REQUIREMENT_ITEMS,
    _STATIC_VANILLA_CREST_SLOT_ABSTRACT_REQUIREMENT_ITEMS,
    _can_reach_required_location_with_values,
    _compile_abstract_worklist_plan,
    _compile_static_abstract_worklist_plan,
    _compute_abstract_values,
    _get_abstract_values_cache,
    _get_static_abstract_requirement_items,
    _has_named_requirement,
    _has_named_requirement_with_values,
    _iter_abstract_references_for_worklist,
    _matches_static_abstract_requirements,
    _player_inventory_signature,
    _satisfies_requirement,
    _satisfies_requirement_with_values,
    _store_abstract_values_cache,
    get_logic_item_dependencies,
    make_goal_rule,
    make_requirements_rule,
    make_rule,
)

from .exports import (
    _apply_scuttlebrace_logic_option,
    _export_requirement_group,
    _group_crest_alternatives,
    export_abstract_requirements,
    export_logic_item_dependencies,
    export_requirements,
    export_wish_logic_events,
)


class _AssumedMapperInventory:
    def __init__(self, unavailable_items):
        self.unavailable_items = unavailable_items
        self.prog_items = {1: Counter({'assumed inventory': 1})}

    def count(self, item, player):
        return 0 if clean_item_display_name(item) in self.unavailable_items else 1_000_000

    def has(self, item, player, count=1):
        return self.count(item, player) >= count


def get_mapper_option_quarantines(unavailable_items=frozenset(), vanilla_stations=(), **options) -> frozenset[str]:
    if not MAPPER_GRAPH_ENABLED:
        return frozenset()
    pending = dict(vanilla_stations)
    while True:
        state = _AssumedMapperInventory(unavailable_items | frozenset(pending.values()))
        reached = [name for name in pending
                   if make_requirements_rule(get_location_requirements(name), 1, **options)(state)]
        if not reached:
            break
        for name in reached:
            del pending[name]
    return frozenset(
        name for name in ROOM_GRAPH_CANONICAL_CHECK_NAMES | enemy_journal_requirements().keys()
        if not make_requirements_rule(get_location_requirements(name), 1, **options)(state)
    )


def _iter_named_references(requirements: Iterable[LocationRequirement]) -> Iterable[str]:
    for requirement in requirements:
        yield from requirement.all_of
        yield from requirement.any_of
        for count_requirement in requirement.item_counts:
            yield from count_requirement.item_names


def _all_requirement_groups() -> tuple[tuple[LocationRequirement, ...], ...]:
    return tuple(REQUIREMENTS.values()) + tuple(ABSTRACT_REQUIREMENTS.values())


def _get_abstract_dependency_closure(
    requirements: Iterable[LocationRequirement],
) -> frozenset[str]:
    abstract_names = frozenset(ABSTRACT_REQUIREMENTS)
    pending = [
        name
        for requirement in requirements
        for name in _iter_abstract_references_for_worklist(
            requirement,
            abstract_names,
        )
    ]
    dependencies: set[str] = set()
    while pending:
        name = pending.pop()
        if name in dependencies:
            continue
        dependencies.add(name)
        pending.extend(
            reference
            for requirement in ABSTRACT_REQUIREMENTS[name]
            for reference in _iter_abstract_references_for_worklist(
                requirement,
                abstract_names,
            )
        )
    return frozenset(dependencies)


def _get_dead_paths() -> frozenset[str]:
    referenced_names = {
        reference
        for requirement_group in _all_requirement_groups()
        for reference in _iter_named_references(requirement_group)
    }
    unused_paths = set(PATH_REQUIREMENTS) - referenced_names

    abstract_values = {name: False for name in ABSTRACT_REQUIREMENTS}
    changed = True
    while changed:
        changed = False
        for name, alternatives in ABSTRACT_REQUIREMENTS.items():
            if abstract_values[name]:
                continue
            if any(
                _satisfies_requirement_with_values(
                    alternative,
                    abstract_values,
                    lambda _name: True,
                    lambda _name: 1_000_000,
                    True,
                    True,
                    skips_tier=3,
                )
                for alternative in alternatives
            ):
                abstract_values[name] = True
                changed = True
    unreachable_paths = {
        name
        for name in PATH_REQUIREMENTS
        if not abstract_values[name]
    }
    return frozenset(unused_paths | unreachable_paths)


def _get_vanilla_reward_name(location_name: str) -> str:
    # Local import avoids the items.py cycle
    from ..items import get_vanilla_reward_name
    from ..locations import location_data_table

    try:
        category = location_data_table[location_name].category
        return get_vanilla_reward_name(location_name, category)
    except (KeyError, ValueError):
        return ''


def _get_location_self_dependencies(
    location_names: Iterable[str],
    item_names: Iterable[str],
    player: int = 1,
) -> frozenset[str]:
    # Local import avoids the items.py cycle
    # Remove just one copy when checking whether a repeatable item locks itself
    from ..items import ITEM_POOL_COUNTS, REPEATED_CATEGORY_ITEM_COUNTS

    item_name_set = frozenset(item_names)
    maximum_item_counts = dict(ITEM_POOL_COUNTS)
    for category_counts in REPEATED_CATEGORY_ITEM_COUNTS.values():
        for item_name, count in category_counts.items():
            maximum_item_counts[item_name] = max(
                maximum_item_counts.get(item_name, 1),
                count,
            )

    class ValidationState:
        def __init__(self, missing_item: str | None):
            self.missing_item = missing_item
            self.missing_item_count = (
                0
                if missing_item is None
                else max(0, maximum_item_counts.get(missing_item, 1) - 1)
            )
            self._silksong_inventory_signature = (
                'validation',
                item_name_set,
                missing_item,
                self.missing_item_count,
            )

        def has(self, item_name: str, _player: int) -> bool:
            if item_name not in item_name_set:
                return False
            if item_name != self.missing_item:
                return True
            return self.missing_item_count > 0

        def count(self, item_name: str, _player: int) -> int:
            if item_name not in item_name_set:
                return 0
            if item_name != self.missing_item:
                return 1_000_000
            return self.missing_item_count

    full_inventory_state = ValidationState(None)
    missing_item_states: dict[str, ValidationState] = {}

    def missing_item_state(item_name: str) -> ValidationState:
        state = missing_item_states.get(item_name)
        if state is None:
            state = ValidationState(item_name)
            missing_item_states[item_name] = state
        return state

    logic_item_references = get_logic_item_references()
    dependencies = {
        f"{location_name} -> {reward_name}"
        for location_name in location_names
        if (
            location_name in REQUIREMENTS
            and location_name not in LOGIC_UNKNOWN_LOCATIONS
        )
        for reward_name in (_get_vanilla_reward_name(location_name),)
        if reward_name in logic_item_references
        for access_rule in (make_rule(location_name, player, skips_tier=3),)
        if (
            reward_name in item_name_set
            and access_rule(full_inventory_state)
            and not access_rule(missing_item_state(reward_name))
        )
    }
    return frozenset(dependencies)


def get_logic_item_references() -> frozenset[str]:
    """Collect logic items, including crest and Silk Spear flags but excluding Act and Path names"""
    all_requirements = tuple(
        requirement
        for requirement_groups in _all_requirement_groups()
        for requirement in requirement_groups
    ) + tuple(
        requirement
        for requirement_groups
        in RANDOMIZED_INNATE_CAPABILITY_REQUIREMENTS.values()
        for requirement in requirement_groups
    ) + get_trails_end_map_requirements(
        TRAILS_END_REQUIREMENT_OWNED_MAPS
    )
    references = {
        clean_item_display_name(name)
        for name in _iter_named_references(all_requirements)
        if name not in ABSTRACT_REQUIREMENTS
    }
    all_logic_item_dependencies = get_logic_item_dependencies(True, silk_heart_logic=True)
    references.update(
        dependency_name
        for item_name in tuple(references)
        for dependency_name in all_logic_item_dependencies.get(item_name, ())
        if dependency_name not in ABSTRACT_REQUIREMENTS
    )
    if any(requirement.require_any_crest for requirement in all_requirements):
        references.update(CREST_ITEMS)
    if any(requirement.require_silk_spear for requirement in all_requirements):
        references.add('Silkspear')
    return frozenset(references)


_REQUIREMENTS_VALIDATION_CACHE_LIMIT = 8
_REQUIREMENTS_VALIDATION_CACHE: OrderedDict[tuple[object, ...], None] = (
    OrderedDict()
)


def _requirements_validation_signature(
    location_names: frozenset[str],
    item_names: frozenset[str],
    progression_item_names: frozenset[str] | None,
) -> tuple[object, ...]:
    from ..items import ITEM_POOL_COUNTS

    return (
        location_names,
        item_names,
        progression_item_names,
        tuple(REQUIREMENTS.items()),
        tuple(ABSTRACT_REQUIREMENTS.items()),
        tuple(RANDOMIZED_INNATE_CAPABILITY_REQUIREMENTS.items()),
        tuple(PATH_REQUIREMENTS.items()),
        PATH_ORDER,
        LOGIC_UNKNOWN_LOCATIONS,
        ALLOWED_DEAD_PATHS,
        tuple(sorted(ITEM_POOL_COUNTS.items())),
        tuple(sorted(get_logic_item_dependencies(True, silk_heart_logic=True).items())),
        CREST_ITEMS,
        OPTION_DEPENDENT_PROGRESSION_ITEM_NAMES,
        get_trails_end_map_requirements(TRAILS_END_REQUIREMENT_OWNED_MAPS),
        FINAL_GOAL_EVENT,
        tuple(sorted(
            (location_name, _get_vanilla_reward_name(location_name))
            for location_name in location_names
        )),
    )


def validate_requirements(
    location_names: Iterable[str],
    item_names: Iterable[str],
    progression_item_names: Iterable[str] | None = None,
    *,
    check_vanilla_self_locks: bool = True,
) -> None:
    location_name_set = frozenset(location_names)
    item_name_set = frozenset(item_names) | WISH_LOGIC_EVENT_ITEM_NAMES
    progression_item_name_set = (
        None
        if progression_item_names is None
        else (
            frozenset(progression_item_names)
            | WISH_LOGIC_EVENT_ITEM_NAMES
        )
    )
    validation_signature = _requirements_validation_signature(
        location_name_set,
        item_name_set,
        progression_item_name_set,
    ) + (check_vanilla_self_locks,)
    if validation_signature in _REQUIREMENTS_VALIDATION_CACHE:
        _REQUIREMENTS_VALIDATION_CACHE.move_to_end(validation_signature)
        return

    requirement_location_names = set(REQUIREMENTS)
    logic_item_references = get_logic_item_references()
    path_order_names = tuple(f"Path: {name}" for name in PATH_ORDER)

    missing_locations = (
        location_name_set
        - requirement_location_names
        - LOGIC_UNKNOWN_LOCATIONS
    )
    extra_locations = requirement_location_names - location_name_set
    unknown_items = logic_item_references - item_name_set
    missing_paths_from_order = set(PATH_REQUIREMENTS) - set(path_order_names)
    extra_paths_in_order = set(path_order_names) - set(PATH_REQUIREMENTS)
    duplicate_paths_in_order = {
        name
        for name in path_order_names
        if path_order_names.count(name) > 1
    }
    direct_self_dependencies = {
        requirement_name
        for requirement_name, alternatives in ABSTRACT_REQUIREMENTS.items()
        if any(
            requirement_name in (*alternative.all_of, *alternative.any_of)
            for alternative in alternatives
        )
    }
    location_self_dependencies = (
        _get_location_self_dependencies(location_name_set, item_name_set)
        if check_vanilla_self_locks
        else frozenset()
    )
    dead_paths = frozenset() if MAPPER_GRAPH_ENABLED else _get_dead_paths()
    unexpected_dead_paths = frozenset() if MAPPER_GRAPH_ENABLED else dead_paths - ALLOWED_DEAD_PATHS
    stale_dead_path_allowlist = frozenset() if MAPPER_GRAPH_ENABLED else ALLOWED_DEAD_PATHS - dead_paths
    unknown_quarantined_locations = (
        LOGIC_UNKNOWN_LOCATIONS - location_name_set
    )
    unknown_required_locations = {
        location_name
        for alternatives in (
            *REQUIREMENTS.values(),
            *ABSTRACT_REQUIREMENTS.values(),
        )
        for alternative in alternatives
        for location_name in alternative.required_locations
        if location_name not in requirement_location_names
    }
    invalid_item_counts = {
        f"{owner}:{count_requirement.minimum}:{','.join(count_requirement.item_names)}"
        for owner, alternatives in (
            *REQUIREMENTS.items(),
            *ABSTRACT_REQUIREMENTS.items(),
        )
        for alternative in alternatives
        for count_requirement in alternative.item_counts
        if (
            count_requirement.minimum < 1
            or not count_requirement.item_names
            or len(count_requirement.item_names)
            != len(set(count_requirement.item_names))
        )
    }
    goal_dependencies = (
        _get_abstract_dependency_closure(REQUIREMENTS["Goal"])
        if "Goal" in REQUIREMENTS
        else frozenset()
    )
    missing_goal_dependencies = (
        {'Act: 3', FINAL_GOAL_EVENT} - goal_dependencies
    )
    goal_direct_references = (
        set(_iter_named_references(REQUIREMENTS["Goal"]))
        if "Goal" in REQUIREMENTS
        else set()
    )
    missing_direct_goal_event = (
        set()
        if FINAL_GOAL_EVENT in goal_direct_references
        else {FINAL_GOAL_EVENT}
    )
    non_progression_logic_items: set[str] = set()
    if progression_item_name_set is not None:
        non_progression_logic_items = (
            logic_item_references
            & item_name_set
            - progression_item_name_set
            - OPTION_DEPENDENT_PROGRESSION_ITEM_NAMES
        )

    if (
        missing_locations
        or extra_locations
        or unknown_items
        or non_progression_logic_items
        or missing_paths_from_order
        or extra_paths_in_order
        or duplicate_paths_in_order
        or direct_self_dependencies
        or location_self_dependencies
        or unexpected_dead_paths
        or stale_dead_path_allowlist
        or unknown_quarantined_locations
        or unknown_required_locations
        or invalid_item_counts
        or missing_goal_dependencies
        or missing_direct_goal_event
    ):
        raise ValueError(
            "Invalid Silksong requirement table: "
            f"missing_locations={sorted(missing_locations)}, "
            f"extra_locations={sorted(extra_locations)}, "
            f"unknown_items={sorted(unknown_items)}, "
            f"non_progression_logic_items={sorted(non_progression_logic_items)}, "
            f"missing_paths_from_order={sorted(missing_paths_from_order)}, "
            f"extra_paths_in_order={sorted(extra_paths_in_order)}, "
            f"duplicate_paths_in_order={sorted(duplicate_paths_in_order)}, "
            f"direct_self_dependencies={sorted(direct_self_dependencies)}, "
            f"location_self_dependencies={sorted(location_self_dependencies)}, "
            f"unexpected_dead_paths={sorted(unexpected_dead_paths)}, "
            f"stale_dead_path_allowlist={sorted(stale_dead_path_allowlist)}, "
            f"unknown_quarantined_locations={sorted(unknown_quarantined_locations)}, "
            f"unknown_required_locations={sorted(unknown_required_locations)}, "
            f"invalid_item_counts={sorted(invalid_item_counts)}, "
            f"missing_goal_dependencies={sorted(missing_goal_dependencies)}, "
            f"missing_direct_goal_event={sorted(missing_direct_goal_event)}"
        )

    _REQUIREMENTS_VALIDATION_CACHE[validation_signature] = None
    _REQUIREMENTS_VALIDATION_CACHE.move_to_end(validation_signature)
    while (
        len(_REQUIREMENTS_VALIDATION_CACHE)
        > _REQUIREMENTS_VALIDATION_CACHE_LIMIT
    ):
        _REQUIREMENTS_VALIDATION_CACHE.popitem(last=False)
