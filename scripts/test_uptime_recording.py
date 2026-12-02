"""Recovery edge cases. Actual Unity-export equality is recorded in the review evidence."""
import json
import gzip
from pathlib import Path
import tempfile
import unittest
from uptime_recording import export_journal, load_recording


class RecoveryTests(unittest.TestCase):
    def setUp(self):
        self.folder = tempfile.TemporaryDirectory()
        self.addCleanup(self.folder.cleanup)
        self.source = Path(self.folder.name) / 'run.ndjson'
        self.output = self.source.with_suffix('.json')

    def write(self, records, tail=b''):
        self.source.write_bytes(b''.join(json.dumps({'journalVersion': 1, 'kind': kind, 'data': data}, ensure_ascii=False).encode()+b'\n'
                                        for kind, data in records)+tail)

    def base(self):
        return [('run', {'runId': 'test', 'companyShift': {'events': [{'instanceId': 'business'}]}}),
                ('snapshot', {'timeSeconds': 4, 'connections': [{'completedWork': 3}]}),
                ('event', {'sequence': 1, 'type': 'marker', 'snapshotIndex': 0, 'note': '  exact λ\n note  '})]

    def test_torn_utf8_preserves_prefix_without_end(self):
        self.write(self.base(), b'{"kind":"end","data":"\xf0\x9f')
        result = export_journal(self.source, self.output)
        log = load_recording(self.output)
        self.assertEqual(result, {'events': 1, 'snapshots': 1, 'ended': False})
        self.assertEqual(log['run']['endedUtc'], '')
        self.assertEqual(log['events'][0]['note'], '  exact λ\n note  ')
        self.assertEqual(load_recording(self.source), log)

    def test_compressed_journal(self):
        self.write(self.base())
        compressed = self.source.with_suffix('.ndjson.gz')
        with gzip.open(compressed, 'wb') as output: output.write(self.source.read_bytes())
        self.assertEqual(load_recording(compressed), load_recording(self.source))

    def test_metadata_updates_flushes_and_end(self):
        records = self.base()+[('saved', 'one'), ('saved', 'two'),
                                ('run', {'runId': 'test', 'companyShift': {'events': [1, 2]}, 'finalShift': {'ending': 'Fired'}}),
                                ('end', 'ended'), ('saved', 'three')]
        self.write(records)
        export_journal(self.source, self.output)
        log = load_recording(self.output)
        self.assertEqual(log['run']['lastSavedUtc'], 'three')
        self.assertEqual(log['run']['endedUtc'], 'ended')
        self.assertEqual(log['run']['finalShift']['ending'], 'Fired')
        self.assertEqual(log['run']['companyShift']['events'], [1, 2])
        self.assertEqual(len(log['events']), 1)

    def test_corrupt_complete_line_fails_and_preserves_existing_export(self):
        self.output.write_text('previous export')
        self.write(self.base(), b'invalid\n')
        with self.assertRaises(ValueError): export_journal(self.source, self.output)
        self.assertEqual(self.output.read_text(), 'previous export')

    def test_missing_metadata_sequence_gap_and_invalid_reference(self):
        cases = [[('event', {'sequence': 1})], self.base()+[('event', {'sequence': 3})],
                 [('run', {'runId': 'test'}), ('event', {'sequence': 1, 'type': 'marker', 'snapshotIndex': 0})]]
        for records in cases:
            with self.subTest(records=records):
                self.write(records)
                with self.assertRaises(ValueError): export_journal(self.source, self.output)

    def test_historical_json_readback(self):
        path = Path(__file__).resolve().parents[1] / 'Docs/Connections/examples/connections-run-recorder-example.json'
        log = load_recording(path)
        self.assertIn('run', log)
        self.assertGreater(len(log['events']), 0)


if __name__ == '__main__': unittest.main()
