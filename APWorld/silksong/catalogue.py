import json
from pathlib import Path
import pkgutil


SECTIONS = {
    'enemies': ('enemies.json', None),
    'bosses': ('bosses.json', 'encounters'),
    'boss_journal': ('bosses.json', 'journal'),
    'drops': ('resources.json', 'drops'),
    'silk': ('resources.json', 'silk'),
    'native': ('native.json', None),
}


def read(section, source=None):
    filename, key = SECTIONS[section]
    path = 'catalogue/' + filename
    data = json.loads((Path(source) / path).read_bytes() if source is not None else pkgutil.get_data(__package__, path))
    return data if key is None else data[key]


def write(section, value, source):
    filename, key = SECTIONS[section]
    path = Path(source) / 'catalogue' / filename
    data = value
    if key is not None:
        data = json.loads(path.read_bytes())
        data[key] = value
    path.write_text(json.dumps(data, indent=2, ensure_ascii=False) + '\n', encoding='utf-8')
