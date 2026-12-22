from __future__ import annotations
from ..directional_abilities import split_requirement_counts
from ..locations import PINMASTER_OIL_QUEST_LOCATION, SCROUNGE_RELIC_ITEM_NAMES, canonicalize_location_name
from ..room_graph import load_room_graph
from ..room_graph_logic import room_event_name
from ..wish_events import WISH_LOGIC_EVENTS
from dataclasses import replace
from typing import Iterable, Mapping
from .coverage import (
    LOGIC_UNKNOWN_LOCATIONS,
)
from .evaluation import (
    get_logic_item_dependencies,
)
from .items import (
    CRAWFATHER_LOCATION,
    CREST_ITEMS,
    PROGRESSIVE_NEEDLE_UPGRADE_ITEM,
    TRAILS_END_REQUIREMENT_SHAKRA_STOCK,
    USABLE_SCUTTLEBRACE_REQUIREMENT,
)
from .locations import (
    REQUIREMENTS,
    _merge_item_count_requirements,
    get_crawfather_requirements,
    get_goal_requirements,
    get_location_requirements,
    get_pinmaster_oil_requirements,
)
from .paths import (
    DEFAULT_FLEA_HUNT_GOAL_COUNT,
    LAST_JUDGE_ROOM_EVENT,
    STARTING_LOCATION_VANILLA,
    get_abstract_requirements,
)
from .types import (
    LocationRequirement,
    item_count,
    req,
)

def _group_crest_alternatives(requirements: tuple[LocationRequirement, ...]) -> tuple[LocationRequirement, ...]:
    groups = {}
    for index, requirement in enumerate(requirements):
        crests = tuple(name for name in requirement.all_of if name in CREST_ITEMS)
        if len(crests) != 1 or requirement.any_of or requirement.minimum_any_of != 1:
            continue
        shared = replace(requirement, all_of=tuple(name for name in requirement.all_of if name != crests[0]))
        groups.setdefault(shared, []).append((index, crests[0]))
    replacements, removed = {}, set()
    for shared, rows in groups.items():
        crests = tuple(dict.fromkeys(crest for _, crest in rows))
        if len(crests) < 2:
            continue
        replacements[rows[0][0]] = replace(shared, any_of=crests)
        removed.update(index for index, _ in rows[1:])
    return tuple(replacements.get(index, requirement) for index, requirement in enumerate(requirements)
                 if index not in removed)


def _export_requirement_group(requirements: tuple[LocationRequirement, ...]) -> dict[str, object]:
    return {
        'alternatives': [
            requirement.as_slot_data()
            for requirement in _group_crest_alternatives(requirements)
        ],
    }


def _apply_scuttlebrace_logic_option(
    requirements: tuple[LocationRequirement, ...],
    enabled: bool,
) -> tuple[LocationRequirement, ...]:
    """Prune Scuttlebrace-only route alternatives when its logic is off."""

    if enabled:
        return requirements

    adjusted: list[LocationRequirement] = []
    for requirement in requirements:
        if USABLE_SCUTTLEBRACE_REQUIREMENT in requirement.all_of:
            continue
        any_of = tuple(
            name
            for name in requirement.any_of
            if name != USABLE_SCUTTLEBRACE_REQUIREMENT
        )
        if requirement.any_of and not any_of:
            continue
        adjusted.append(replace(requirement, any_of=any_of))
    return tuple(adjusted)


def export_requirements(
    goal_key: str = 'act_3',
    flea_hunt_count: int = DEFAULT_FLEA_HUNT_GOAL_COUNT,
    allow_bellways_before_bell_beast: bool = False,
    crest_slot_memory_locket_count: int = 0,
    pollip_heart_count: int = 0,
    bone_bottom_statue_tool_pouch_count: int = 0,
    randomize_needle_upgrades: bool = False,
    randomize_pale_oils: bool = False,
    scuttlebrace_logic_enabled: bool = True,
    spelling_bee_item_names: tuple[str, ...] | None = None,
    randomized_relics: bool = False,
    directional_abilities: tuple[str, ...] = (),
) -> Mapping[str, dict[str, object]]:
    exported: dict[str, dict[str, object]] = {}
    for name, requirements in REQUIREMENTS.items():
        resolved_requirements = (
            get_goal_requirements(
                goal_key,
                flea_hunt_count,
                pollip_heart_count,
                spelling_bee_item_names,
            )
            if name == 'Goal'
            else get_crawfather_requirements(
                randomize_needle_upgrades,
                randomize_pale_oils,
            )
            if name == CRAWFATHER_LOCATION
            else get_pinmaster_oil_requirements(
                randomize_pale_oils
            )
            if name == PINMASTER_OIL_QUEST_LOCATION
            else get_location_requirements(
                name,
                crest_slot_memory_locket_count,
                pollip_heart_count,
            )
        )
        if (
            bone_bottom_statue_tool_pouch_count > 0
            and name in {
                'Wish: An Icon of Hope',
                'Bone Bottom - Shell Shard Cache',
            }
        ):
            resolved_requirements = tuple(
                replace(
                    requirement,
                    item_counts=_merge_item_count_requirements(
                        requirement.item_counts,
                        (
                            item_count(
                                bone_bottom_statue_tool_pouch_count,
                                'Progressive Tool Pouch',
                            ),
                        ),
                    ),
                )
                for requirement in resolved_requirements
            )
        if name == 'Quest Completion: Belltown House Start':
            if randomize_needle_upgrades:
                resolved_requirements = tuple(
                    replace(
                        requirement,
                        item_counts=_merge_item_count_requirements(
                            requirement.item_counts,
                            (
                                item_count(
                                    1,
                                    PROGRESSIVE_NEEDLE_UPGRADE_ITEM,
                                ),
                            ),
                        ),
                    )
                    for requirement in resolved_requirements
                )
            if randomized_relics:
                resolved_requirements = tuple(
                    replace(
                        requirement,
                        any_of=SCROUNGE_RELIC_ITEM_NAMES,
                    )
                    for requirement in resolved_requirements
                )
        group = _export_requirement_group(
            _apply_scuttlebrace_logic_option(
                split_requirement_counts(resolved_requirements, directional_abilities),
                scuttlebrace_logic_enabled,
            )
        )
        if name in LOGIC_UNKNOWN_LOCATIONS:
            group['logic_unknown'] = True
        exported[name] = group
    for name in sorted(LOGIC_UNKNOWN_LOCATIONS - set(exported)):
        group = _export_requirement_group(())
        group['logic_unknown'] = True
        exported[name] = group
    return exported


def export_wish_logic_events(
    exported_requirements: Mapping[str, dict[str, object]],
    active_event_names: Iterable[str] | None = None,
) -> list[dict[str, object]]:
    """Export the same hidden event sources used by the AP region graph."""

    active_names = (
        None
        if active_event_names is None
        else frozenset(active_event_names)
    )
    exported_events: list[dict[str, object]] = []
    for event in WISH_LOGIC_EVENTS:
        if active_names is not None and event.location_name not in active_names:
            continue
        if event.source_location:
            source_name = canonicalize_location_name(
                event.source_location
            )
            source_group = exported_requirements[source_name]
        else:
            source_group = _export_requirement_group((
                req(event.source_region, crest=False),
            ))
        exported_events.append({
            'location': event.location_name,
            'item': event.item_name,
            'checked_source': (
                source_name if event.requires_checked_source else ''
            ),
            'requirement': source_group,
        })
    return exported_events


def export_abstract_requirements(
    allow_bellways_before_bell_beast: bool = False,
    randomized_crest_slots_enabled: bool = True,
    starting_location: str = STARTING_LOCATION_VANILLA,
    trails_end_requirement: str = TRAILS_END_REQUIREMENT_SHAKRA_STOCK,
    scuttlebrace_logic_enabled: bool = True,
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
) -> Mapping[str, dict[str, object]]:
    """Expose the option-adjusted fixed-point graph to external logic tools."""

    exported = {
        name: _export_requirement_group(
            _apply_scuttlebrace_logic_option(
                requirements,
                scuttlebrace_logic_enabled,
            )
        )
        for name, requirements in get_abstract_requirements(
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
            donation_tool_pouch_requirements=donation_tool_pouch_requirements,
            room_node_overrides=room_node_overrides,
            entrance_randomizer=entrance_randomizer,
        ).items()
        if (
            scuttlebrace_logic_enabled
            or name != USABLE_SCUTTLEBRACE_REQUIREMENT
        )
    }

    for event, source in {
        LAST_JUDGE_ROOM_EVENT: 'Boss: Last Judge',
        'Event: Last Judge Defeated': 'Boss: Last Judge',
        'Event: Widow Defeated': 'Boss: Widow',
        'Room Event: event:mapper/reviewed:phantom-defeated': 'Boss: Phantom',
        'Room Event: event:mapper/1cd7e543-0d4b-4ece-9b48-48d57b8112b4': 'Boss: Phantom',
        'Event: Act 2 Started': 'Act: 2',
    }.items():
        if event in exported:
            exported[event]['checked_source'] = source
        for target in load_room_graph().assumptions.get('event_aliases', {}).get(event, ()):
            target_name = room_event_name('event:mapper/' + target)
            if target_name in exported:
                exported[target_name]['checked_source'] = source
    return exported



def export_logic_item_dependencies(
    split_dash_and_sprint: bool = False,
    silk_heart_logic: bool = False,
) -> Mapping[str, list[str]]:
    """Expose implicit item dependencies to diagnostics and external logic tools."""

    return {
        item_name: list(dependencies)
        for item_name, dependencies in get_logic_item_dependencies(
            split_dash_and_sprint,
            silk_heart_logic=silk_heart_logic,
        ).items()
    }
