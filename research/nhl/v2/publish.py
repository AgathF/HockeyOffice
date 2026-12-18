"""Finish the existing local G8.1.2 build without running the game."""
import sys
from pathlib import Path
from delivery.package import deliver

def package():
    import check
    import quality
    import tables
    import book
    quality.inputs()
    quality.metrics()
    print(check.audit(), flush=True)
    tables.make()
    book.create()
    deliver()

if __name__ == '__main__':
    folder = Path(__file__).resolve().parent
    if not all((folder / f).exists() for f in ('common.py','check.py','tables.py','quality.py','book.py')):
        sys.exit('Requires the local G8.1.2 builder. Use delivery/package.py --check with the completed snapshot.')
    package()
