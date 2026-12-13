import json
from importlib.resources import files

from Options import OptionError


CATALOGUE = json.loads(files(__package__).joinpath('sea_of_sorrow.json').read_text(encoding='utf-8'))
ITEMS = {row['name']: row for row in CATALOGUE['items']}
FISH = {row['location']: row for row in CATALOGUE['fish']}
CONTENT_MAPPED = False


def validate_item(name):
    if not CONTENT_MAPPED and name in ITEMS:
        raise OptionError('Sea of Sorrow items are not available in seeds yet. Their routes are still being mapped.')


def validate_options(options):
    if CONTENT_MAPPED:
        return
    if options.include_sea_of_sorrow:
        raise OptionError('Sea of Sorrow is not available yet. Set include_sea_of_sorrow to false.')
    if options.fish_sanity:
        raise OptionError('Fish-sanity is not available yet. Fishing routes are still being mapped.')
    requested = set(options.start_inventory.value) | set(options.start_inventory_from_pool.value)
    if requested & ITEMS.keys():
        raise OptionError('Sea of Sorrow items are not available in seeds yet. Their routes are still being mapped.')

