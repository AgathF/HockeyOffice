"""One local research pipeline. No game, Git operations or automatic downloads."""
import argparse
from shared import *
import check, integrate, storage, delivery

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    mode=parser.add_mutually_exclusive_group()
    mode.add_argument('--only',nargs='+',choices=(*PARTS,'integration'),help='Refresh selected modules on a prepared v3 workspace')
    mode.add_argument('--package',action='store_true',help='Repackage already validated tables and workbook')
    mode.add_argument('--verify',action='store_true',help='Read archives, manifests and workbook again without changing outputs')
    a=parser.parse_args()
    if a.verify:
        delivery.verify_release()
        return
    if not a.package:
        selected=set(a.only or PARTS)
        if 'roster' in selected:selected.update(('finance','skills'))
        if 'stats' in selected:selected.update(('scale','skills'))
        if a.only and not (CSV/'Version.csv').exists():
            parser.error('An incremental build requires the existing v3 workspace')
        initialize()
        parts(selected)
        integrate.decisions()
        integrate.metrics()
        check.check()
        storage.build()
        delivery.workbook()
    delivery.deliver()

if __name__=='__main__':main()
