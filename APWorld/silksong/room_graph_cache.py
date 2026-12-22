import hashlib
from importlib.resources import files
import json
import os
from pathlib import Path
import sys
import tempfile
from types import MappingProxyType
import zlib

import Utils

from .room_graph_logic import CompiledRoomClause, CompiledRoomGraph, compile_room_graph


def _source_key():
    digest = hashlib.sha256()
    digest.update(f"{sys.version_info[:2]}:{Utils.__version__}".encode())

    def visit(folder, prefix=""):
        for entry in sorted(folder.iterdir(), key=lambda entry: entry.name):
            name = prefix + entry.name
            if entry.is_dir():
                if entry.name != "__pycache__":
                    visit(entry, name + "/")
            elif entry.name.endswith((".py", ".pyc", ".json")):
                data = entry.read_bytes()
                digest.update(name.encode())
                digest.update(len(data).to_bytes(8, "big"))
                digest.update(data)

    visit(files(__package__))
    return digest.hexdigest()


def _encode(graph):
    result = {}
    for name in ("node_requirements", "event_requirements", "check_requirements"):
        result[name] = {owner: [
            [row.all_of, row.item_counts, row.require_silk_spear, row.minimum_skip_tier,
             row.silk_cost, row.rosary_prices, row.guides] for row in rows
        ] for owner, rows in getattr(graph, name).items()}
    result["check_source_ids"] = dict(graph.check_source_ids)
    for name in ("compiled_check_names", "quarantined_check_names",
                 "structurally_reachable_nodes", "semantically_reachable_nodes"):
        result[name] = sorted(getattr(graph, name))
    result["skipped_check_ids"] = graph.skipped_check_ids
    return result


def _decode(data):
    strings = {}
    clauses = {}

    def text(value):
        return strings.setdefault(value, value)

    def clause(row):
        value = CompiledRoomClause(
            tuple(map(text, row[0])), tuple((text(name), count) for name, count in row[1]),
            row[2], row[3], row[4], tuple(map(text, row[5])),
            tuple((text(name), text(link)) for name, link in row[6]))
        return clauses.setdefault(value, value)

    result = {}
    for name in ("node_requirements", "event_requirements", "check_requirements"):
        result[name] = MappingProxyType({text(owner): tuple(map(clause, rows))
                                        for owner, rows in data[name].items()})
    result["check_source_ids"] = MappingProxyType({text(owner): tuple(map(text, ids))
                                                  for owner, ids in data["check_source_ids"].items()})
    for name in ("compiled_check_names", "quarantined_check_names",
                 "structurally_reachable_nodes", "semantically_reachable_nodes"):
        result[name] = frozenset(map(text, data[name]))
    result["skipped_check_ids"] = tuple(map(text, data["skipped_check_ids"]))
    return CompiledRoomGraph(**result)


def load_compiled_room_graph():
    try:
        key = _source_key()
        version = f"{sys.version_info.major}.{sys.version_info.minor}"
        path = Path(Utils.cache_path("silksong", f"room-graph-{version}.json.zlib"))
    except (OSError, ImportError, AttributeError):
        return compile_room_graph()
    try:
        cached = json.loads(zlib.decompress(path.read_bytes()))
        if cached["source"] == key:
            return _decode(cached["graph"])
    except (OSError, ValueError, TypeError, KeyError, IndexError, AttributeError, zlib.error):
        pass

    graph = compile_room_graph()
    temporary = None
    try:
        data = json.dumps({"source": key, "graph": _encode(graph)}, separators=(",", ":")).encode()
        path.parent.mkdir(parents=True, exist_ok=True)
        with tempfile.NamedTemporaryFile(dir=path.parent, delete=False) as stream:
            temporary = Path(stream.name)
            stream.write(zlib.compress(data, level=1))
        os.replace(temporary, path)
    except OSError:
        pass
    finally:
        if temporary is not None:
            try:
                temporary.unlink(missing_ok=True)
            except OSError:
                pass
    return graph
