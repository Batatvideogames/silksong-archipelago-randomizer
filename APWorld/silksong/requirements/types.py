from __future__ import annotations
from ..display_names import clean_item_display_name
from ..locations import canonicalize_location_name
from dataclasses import dataclass, field
from typing import Iterable

@dataclass(frozen=True)
class ItemCountRequirement:
    """Require a minimum total across one or more interchangeable AP items."""

    item_names: tuple[str, ...]
    minimum: int

    def as_slot_data(self) -> dict[str, object]:
        return {
            "items": [
                clean_item_display_name(item_name)
                for item_name in self.item_names
            ],
            "minimum": self.minimum,
        }


@dataclass(frozen=True)
class LocationRequirement:
    all_of: tuple[str, ...] = field(default_factory=tuple)
    any_of: tuple[str, ...] = field(default_factory=tuple)
    minimum_any_of: int = 1
    required_locations: tuple[str, ...] = field(default_factory=tuple)
    require_any_crest: bool = True
    require_silk_spear: bool = False
    minimum_skip_tier: int = 0
    act: str = ""
    path_name: str = ""
    item_counts: tuple[ItemCountRequirement, ...] = field(default_factory=tuple)
    rosary_prices: tuple[str, ...] = ()
    guides: tuple[tuple[str, str], ...] = ()

    def as_slot_data(self) -> dict[str, object]:
        return {
            "all_of": [
                clean_item_display_name(item_name)
                for item_name in self.all_of
            ],
            "any_of": [
                clean_item_display_name(item_name)
                for item_name in self.any_of
            ],
            **({"minimum_any_of": self.minimum_any_of} if self.minimum_any_of != 1 else {}),
            "required_locations": list(self.required_locations),
            "require_any_crest": self.require_any_crest,
            "require_silk_spear": self.require_silk_spear,
            "minimum_skip_tier": self.minimum_skip_tier,
            "act": self.act,
            "path": self.path_name,
            "item_counts": [
                count_requirement.as_slot_data()
                for count_requirement in self.item_counts
            ],
        }


def item_count(minimum: int, *item_names: str) -> ItemCountRequirement:
    return ItemCountRequirement(tuple(item_names), minimum)


def req(
    *all_of: str,
    any_of: Iterable[str] = (),
    minimum_any_of: int = 1,
    required_locations: Iterable[str] = (),
    crest: bool = True,
    silk_spear: bool = False,
    skip_tier: int = 0,
    act: str = "",
    path_name: str = "",
    item_counts: Iterable[ItemCountRequirement] = (),
    rosary_prices: Iterable[str] = (),
    guides: Iterable[tuple[str, str]] = (),
) -> LocationRequirement:
    return LocationRequirement(
        all_of=tuple(all_of),
        any_of=tuple(any_of),
        minimum_any_of=minimum_any_of,
        required_locations=tuple(
            canonicalize_location_name(location_name)
            for location_name in required_locations
        ),
        require_any_crest=crest,
        require_silk_spear=silk_spear,
        minimum_skip_tier=skip_tier,
        act=act,
        path_name=path_name,
        item_counts=tuple(item_counts),
        rosary_prices=tuple(rosary_prices),
        guides=tuple(guides),
    )


def area(
    act_number: int,
    path_name: str,
    *all_of: str,
    any_of: Iterable[str] = (),
    required_locations: Iterable[str] = (),
    crest: bool = True,
    silk_spear: bool = False,
    item_counts: Iterable[ItemCountRequirement] = (),
) -> LocationRequirement:
    act_name = f"Act {act_number}"
    return req(
        f"Act: {act_number}",
        f"Path: {path_name}",
        *all_of,
        any_of=any_of,
        required_locations=required_locations,
        crest=crest,
        silk_spear=silk_spear,
        act=act_name,
        path_name=path_name,
        item_counts=item_counts,
    )
