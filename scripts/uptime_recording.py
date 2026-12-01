"""Read schema JSON (including historical .json.gz), or recover a version-1 run journal.
Offline analysis may materialize a log; export_journal itself streams both history arrays.
"""
import gzip
import json
import os
from pathlib import Path
import shutil
import tempfile


def journal_records(path):
    """A newline commits a record. Ignore only an unterminated final line, even torn UTF-8."""
    opener = gzip.open if Path(path).suffix == '.gz' else open
    with opener(path, 'rb') as source:
        for number, raw in enumerate(source, 1):
            if not raw.endswith(b'\n'):
                return
            try:
                record = json.loads(raw)
            except (ValueError, UnicodeDecodeError) as exc:
                raise ValueError(f'{path}:{number}: invalid complete journal line') from exc
            if record.get('journalVersion') != 1 or set(record) != {'journalVersion', 'kind', 'data'}:
                raise ValueError(f'{path}:{number}: unsupported journal envelope')
            yield record['kind'], record['data']


def export_journal(source, destination):
    """O(largest record + run metadata) memory; never synthesize shift/end outcomes."""
    source, destination = Path(source), Path(destination)
    if source.resolve() == destination.resolve():
        raise ValueError('Source and destination must differ')
    destination.parent.mkdir(parents=True, exist_ok=True)
    run = None
    saved = ended = ''
    event_count = snapshot_count = 0
    with tempfile.TemporaryFile(mode='w+', encoding='utf-8') as events, tempfile.TemporaryFile(mode='w+', encoding='utf-8') as snapshots:
        for kind, data in journal_records(source):
            if kind == 'run':
                if not isinstance(data, dict) or (run is not None and run['runId'] != data['runId']):
                    raise ValueError('Invalid or mixed run metadata')
                run = data
            elif kind == 'saved':
                if not isinstance(data, str): raise ValueError('Invalid checkpoint timestamp')
                saved = data
            elif kind == 'end':
                if not isinstance(data, str) or not data or ended: raise ValueError('Invalid or repeated end record')
                ended = data
            elif kind in ('event', 'snapshot'):
                if run is None or not isinstance(data, dict): raise ValueError('History before run metadata')
                if kind == 'event':
                    event_count += 1
                    if data.get('sequence') != event_count: raise ValueError('Noncontiguous event sequence')
                    if data.get('type') == 'marker' and not 0 <= data.get('snapshotIndex', -1) < snapshot_count:
                        raise ValueError('Marker references an unavailable snapshot')
                    target, count = events, event_count
                else:
                    snapshot_count += 1
                    target, count = snapshots, snapshot_count
                if count > 1: target.write(',\n')
                json.dump(data, target, ensure_ascii=False, separators=(',', ':'), allow_nan=False)
            else:
                raise ValueError(f'Unknown journal kind: {kind}')
        if run is None: raise ValueError('Journal has no complete run metadata')
        run['lastSavedUtc'], run['endedUtc'] = saved, ended
        fd, temp = tempfile.mkstemp(prefix=destination.name+'.', suffix='.tmp', dir=destination.parent)
        try:
            with os.fdopen(fd, 'w', encoding='utf-8', newline='\n') as output:
                output.write('{\n"schemaVersion":4,\n"run":')
                json.dump(run, output, ensure_ascii=False, separators=(',', ':'), allow_nan=False)
                for name, spool in (('events', events), ('snapshots', snapshots)):
                    output.write(',\n"'+name+'":[\n')
                    spool.seek(0)
                    shutil.copyfileobj(spool, output, length=64*1024)
                    output.write('\n]')
                output.write('\n}\n')
            os.replace(temp, destination)
        finally:
            if os.path.exists(temp): os.unlink(temp)
    return {'events': event_count, 'snapshots': snapshot_count, 'ended': bool(ended)}


def load_recording(path):
    """Convenience for offline analyses that already expect a complete Python object."""
    path = Path(path)
    if '.ndjson' in path.suffixes:
        with tempfile.TemporaryDirectory() as directory:
            output = Path(directory) / 'run.json'
            export_journal(path, output)
            return json.loads(output.read_text(encoding='utf-8'))
    opener = gzip.open if path.suffix == '.gz' else open
    with opener(path, 'rt', encoding='utf-8') as source:
        return json.load(source)
