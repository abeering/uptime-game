"""Recover/share an Uptime journal as ordinary schema-4 JSON; requires only Python 3."""
import argparse
from pathlib import Path
from uptime_recording import export_journal


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('journal', type=Path)
    parser.add_argument('-o', '--output', type=Path)
    args = parser.parse_args()
    stem = args.journal.with_suffix('') if args.journal.suffix == '.gz' else args.journal
    output = args.output or stem.with_suffix('.json')
    result = export_journal(args.journal, output)
    print(f'{output}: {result["events"]} events, {result["snapshots"]} snapshots; '
          + ('normal end recorded' if result['ended'] else 'interrupted/open run (no end timestamp added)'))


if __name__ == '__main__':
    main()
