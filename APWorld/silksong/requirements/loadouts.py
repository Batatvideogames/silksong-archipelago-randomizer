from __future__ import annotations
from ..combat import SKILLS_BY_TIER, TOOLS_BY_TIER
from ..eva import BLUE_VESTICREST, YELLOW_VESTICREST
from collections import Counter
from itertools import combinations, product
from types import MappingProxyType
from typing import Mapping
from .graph import (
    COMPILED_ROOM_GRAPH,
)
from .items import (
    ALL_RANDOMIZED_TOOL_SLOT_ITEM_NAMES,
    BLUE_TOOL_SLOT,
    BROODFEAST_SEARED_TOOL_ITEMS,
    BROODFEAST_SHREDDED_TOOL_ITEMS,
    BROODFEAST_SKEWERED_TOOL_ITEMS,
    CREST_ITEMS,
    NATIVE_TOOL_SLOT_COUNTS_BY_CREST,
    NON_ARCHITECT_CREST_ITEMS,
    NON_SHAMAN_CREST_ITEMS,
    RANDOMIZED_TOOL_SLOT_ITEMS_BY_COLOR_AND_CREST,
    RED_TOOL_SLOT,
    TOOL_SLOT_COLORS,
    USABLE_CINDRIL_LOADOUT_REQUIREMENT,
    USABLE_FLEA_BREW_REQUIREMENT,
    USABLE_MAGMA_BELL_REQUIREMENT,
    USABLE_NEEDLE_PHIAL_REQUIREMENT,
    USABLE_RUNE_RAGE_REQUIREMENT,
    USABLE_SCUTTLEBRACE_REQUIREMENT,
    USABLE_SHARPDART_REQUIREMENT,
    USABLE_THREAD_STORM_REQUIREMENT,
    YELLOW_TOOL_SLOT,
)
from .types import (
    LocationRequirement,
    req,
)

EQUIPPED_SILK_SKILL_REQUIREMENTS: Mapping[
    str,
    tuple[LocationRequirement, ...],
] = {
    **{f'Usable {skill}': tuple(req(skill, crest, crest=False) for crest in sorted(NON_ARCHITECT_CREST_ITEMS))
       for skill in ('Silkspear', 'Cross Stitch')},
    **{f'Usable Skill: {skill}': tuple(req(skill, crest, crest=False) for crest in sorted(NON_ARCHITECT_CREST_ITEMS))
       for skill in ('Silkspear', 'Cross Stitch', 'Pale Nails', 'Sharpdart', 'Rune Rage', 'Thread Storm')},
    'Usable Pale Nails': tuple(
        req('Pale Nails', crest, crest=False)
        for crest in sorted(NON_ARCHITECT_CREST_ITEMS)
    ),
    # Architect cannot equip Silk Skills
    USABLE_SHARPDART_REQUIREMENT: tuple(
        req('Sharpdart', crest, crest=False)
        for crest in sorted(NON_ARCHITECT_CREST_ITEMS)
    ),
    USABLE_RUNE_RAGE_REQUIREMENT: tuple(
        req('Rune Rage', crest, crest=False)
        for crest in sorted(NON_ARCHITECT_CREST_ITEMS)
    ),
    USABLE_THREAD_STORM_REQUIREMENT: tuple(
        req('Thread Storm', crest, crest=False)
        for crest in sorted(NON_ARCHITECT_CREST_ITEMS)
    ),
}

def _build_equipped_colored_tool_requirements(
    *tool_items_with_colors: tuple[str, str],
    randomized_crest_slots_enabled: bool = True,
    additional_required_items: tuple[str, ...] = (),
) -> tuple[LocationRequirement, ...]:
    """Build tool loadouts that fit every item on one crest."""

    if not tool_items_with_colors:
        raise ValueError("A colored-tool loadout needs at least one tool.")

    tool_item_names = tuple(
        item_name for item_name, _slot_color in tool_items_with_colors
    ) + tuple(additional_required_items)
    if 'Tool: Rosary Cannon' in tool_item_names:
        tool_item_names += ('Renewable Rosaries',)
    required_colors = tuple(
        slot_color for _item_name, slot_color in tool_items_with_colors
    )
    unknown_colors = set(required_colors) - TOOL_SLOT_COLORS
    if unknown_colors:
        raise ValueError(
            f"Unknown tool slot colors: {sorted(unknown_colors)!r}"
        )
    required_slot_counts = Counter(required_colors)

    requirements = []
    extras = ((BLUE_TOOL_SLOT, BLUE_VESTICREST), (YELLOW_TOOL_SLOT, YELLOW_VESTICREST))
    for crest_item in sorted(NATIVE_TOOL_SLOT_COUNTS_BY_CREST):
        for size in range(3):
            for selected_extras in combinations(extras, size):
                extra_colors = {color for color, _ in selected_extras}
                missing = {
                    color: max(0, count - NATIVE_TOOL_SLOT_COUNTS_BY_CREST[crest_item].get(color, 0) - int(color in extra_colors))
                    for color, count in required_slot_counts.items()
                }
                choices = []
                for color, count in missing.items():
                    slots = RANDOMIZED_TOOL_SLOT_ITEMS_BY_COLOR_AND_CREST.get(color, {}).get(crest_item, ()) if randomized_crest_slots_enabled else ()
                    choices.append(tuple(combinations(slots, count)))
                for selected_slots in product(*choices):
                    requirements.append(req(
                        *tool_item_names, crest_item,
                        *(name for _, name in selected_extras),
                        *(slot for group in selected_slots for slot in group),
                        crest=False,
                    ))
    return tuple(requirements)


COLORED_TOOL_LOADOUTS: Mapping[
    str,
    tuple[tuple[str, str], ...],
] = MappingProxyType({
    **{
        f"Usable {name.removeprefix('Tool: ')}": ((name, RED_TOOL_SLOT),)
        for name in (
            *BROODFEAST_SEARED_TOOL_ITEMS,
            *BROODFEAST_SHREDDED_TOOL_ITEMS,
            *BROODFEAST_SKEWERED_TOOL_ITEMS,
            *('Tool: ' + name for tools in TOOLS_BY_TIER.values() for name in tools
              if name not in ('Curveclaw', 'Curvesickle')),
        )
        if name.startswith('Tool: ')
    },
    USABLE_FLEA_BREW_REQUIREMENT: (
        ('Tool: Flea Brew', RED_TOOL_SLOT),
    ),
    USABLE_NEEDLE_PHIAL_REQUIREMENT: (
        ('Tool: Needle Phial', RED_TOOL_SLOT),
    ),
    USABLE_MAGMA_BELL_REQUIREMENT: (
        ('Magma Bell', BLUE_TOOL_SLOT),
    ),
    USABLE_SCUTTLEBRACE_REQUIREMENT: (
        ('Tool: Scuttlebrace', YELLOW_TOOL_SLOT),
    ),
    'Usable Shaman Scuttle Slide': (('Tool: Scuttlebrace', YELLOW_TOOL_SLOT),),
    'Usable Shell Satchel': (('Tool: Shell Satchel', YELLOW_TOOL_SLOT),),
    'Usable Curveclaw': (('Progressive Curveclaw', RED_TOOL_SLOT),),
    'Usable Curvesickle': (('Progressive Curveclaw', RED_TOOL_SLOT),),
    'Usable Plasmium Phial': (('Tool: Plasmium Phial', RED_TOOL_SLOT),),
    'Usable Silkspeed Anklets': (('Tool: Silkspeed Anklets', YELLOW_TOOL_SLOT),),
    'Usable Longclaw': (('Tool: Longclaw', BLUE_TOOL_SLOT),),
    'Usable Pin Badge': (('Tool: Pin Badge', BLUE_TOOL_SLOT),),
    'Usable Weavelight': (('Tool: Weavelight', BLUE_TOOL_SLOT),),
    'Usable Reserve Bind': (('Tool: Reserve Bind', BLUE_TOOL_SLOT),),
    'Usable Drill Crystal Pogo Loadout': (
        ("Tool: Delver's Drill", RED_TOOL_SLOT),
        ('Tool: Memory Crystal', BLUE_TOOL_SLOT),
    ),
    USABLE_CINDRIL_LOADOUT_REQUIREMENT: (
        ('Tool: Flea Brew', RED_TOOL_SLOT),
        ('Tool: Silkspeed Anklets', YELLOW_TOOL_SLOT),
    ),
})

VOLT_SKILL_REQUIREMENTS = {
    'Volt Skill: ' + skill: tuple(
        alternative
        for alternative in _build_equipped_colored_tool_requirements(
            ('Tool: Volt Filament', BLUE_TOOL_SLOT),
            additional_required_items=(skill,),
        )
        if any(crest in alternative.all_of for crest in NON_ARCHITECT_CREST_ITEMS)
    )
    for skills in SKILLS_BY_TIER.values() for skill in skills
}
VANILLA_VOLT_SKILL_REQUIREMENTS = {
    'Volt Skill: ' + skill: tuple(
        alternative
        for alternative in _build_equipped_colored_tool_requirements(
            ('Tool: Volt Filament', BLUE_TOOL_SLOT),
            randomized_crest_slots_enabled=False,
            additional_required_items=(skill,),
        )
        if any(crest in alternative.all_of for crest in NON_ARCHITECT_CREST_ITEMS)
    )
    for skills in SKILLS_BY_TIER.values() for skill in skills
}


COLORED_TOOL_ACTIVATION_ITEMS: Mapping[str, tuple[str, ...]] = (
    MappingProxyType({
        USABLE_SCUTTLEBRACE_REQUIREMENT: (
            'Ancestral Art: Swift Step',
        ),
    })
)

def _build_route_loadout_requirements(randomized_crest_slots_enabled: bool):
    from ..journal_randomization import enemy_graph
    names = {name for table in (COMPILED_ROOM_GRAPH.node_requirements,
                               COMPILED_ROOM_GRAPH.event_requirements,
                               COMPILED_ROOM_GRAPH.check_requirements,
                               enemy_graph())
             for clauses in table.values() for clause in clauses for name in clause.all_of
             if name.startswith("Loadout: ")}
    result = {}
    for name in sorted(names):
        parts = name.removeprefix("Loadout: ").split(" + ")
        tools = {}
        allowed_crests = set(CREST_ITEMS)
        extras = set()
        for part in parts:
            if part in CREST_ITEMS:
                allowed_crests.intersection_update((part,))
            elif part == 'Usable Air Bind':
                allowed_crests.intersection_update(NON_SHAMAN_CREST_ITEMS)
            elif part in COLORED_TOOL_LOADOUTS:
                tools.update(COLORED_TOOL_LOADOUTS[part])
                extras.update(COLORED_TOOL_ACTIVATION_ITEMS.get(part, ()))
                if part == 'Usable Shaman Scuttle Slide':
                    allowed_crests.intersection_update(('Crest: Shaman',))
                    extras.update(('Yellow Vesticrest', 'Ancestral Art: Swift Step'))
            elif part in EQUIPPED_SILK_SKILL_REQUIREMENTS:
                allowed_crests.intersection_update(NON_ARCHITECT_CREST_ITEMS)
                extras.add(part.removeprefix("Usable Skill: ").removeprefix("Usable "))
            else:
                raise ValueError(f"Unknown route equipment requirement: {part}")
        alternatives = (_build_equipped_colored_tool_requirements(
            *sorted(tools.items()),
            randomized_crest_slots_enabled=randomized_crest_slots_enabled,
            additional_required_items=tuple(sorted(extras)),
        ) if tools else tuple(req(*sorted(extras), crest, crest=False)
                              for crest in sorted(allowed_crests)))
        result[name] = tuple(alternative for alternative in alternatives
                             if set(alternative.all_of) & allowed_crests)
    return result


EQUIPPED_COLORED_TOOL_REQUIREMENTS: Mapping[
    str,
    tuple[LocationRequirement, ...],
] = MappingProxyType({
    'Usable Air Bind': tuple(req(crest, crest=False) for crest in sorted(NON_SHAMAN_CREST_ITEMS)),
    **VOLT_SKILL_REQUIREMENTS,
    **_build_route_loadout_requirements(True),
    **{requirement_name: _build_equipped_colored_tool_requirements(
        *loadout,
        additional_required_items=(
            COLORED_TOOL_ACTIVATION_ITEMS.get(requirement_name, ())
        ),
    )
    for requirement_name, loadout in COLORED_TOOL_LOADOUTS.items()}
})

VANILLA_CREST_SLOT_COLORED_TOOL_REQUIREMENTS: Mapping[
    str,
    tuple[LocationRequirement, ...],
] = MappingProxyType({
    'Usable Air Bind': tuple(req(crest, crest=False) for crest in sorted(NON_SHAMAN_CREST_ITEMS)),
    **VANILLA_VOLT_SKILL_REQUIREMENTS,
    **_build_route_loadout_requirements(False),
    **{requirement_name: _build_equipped_colored_tool_requirements(
        *loadout,
        randomized_crest_slots_enabled=False,
        additional_required_items=(
            COLORED_TOOL_ACTIVATION_ITEMS.get(requirement_name, ())
        ),
    )
    for requirement_name, loadout in COLORED_TOOL_LOADOUTS.items()}
})

OPTION_DEPENDENT_CREST_SLOT_ITEM_NAMES: frozenset[str] = frozenset(
    item_name
    for alternatives in EQUIPPED_COLORED_TOOL_REQUIREMENTS.values()
    for alternative in alternatives
    for item_name in alternative.all_of
    if item_name in ALL_RANDOMIZED_TOOL_SLOT_ITEM_NAMES
)
