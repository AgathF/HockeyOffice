"""Reproduce the training stage without access to the test answers.

Keep the published input, original predictions, and one-time evaluation intact.
An optional CatBoost run is a new, unscored experiment.
"""
import argparse
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parent


def digest(path):
    with path.open('rb') as f:
        return hashlib.file_digest(f,'sha256').hexdigest()


def run():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--catboost', action='store_true', help='Include CatBoost if installed in this interpreter')
    args = parser.parse_args()
    base = ROOT.parent
    audit = json.loads((ROOT/'audit.json').read_text('utf8'))
    plan = json.loads((ROOT/'preregistration.json').read_text('utf8'))
    archive = Path('outputs/skills6/HockeyOffice-PlayerSkills-v6.zip')
    assert digest(base/archive) == audit['before'] == plan['package']
    with tempfile.TemporaryDirectory(prefix='HO-Skills6-') as name:
        target = Path(name)/'research/skills6'
        lab = target/'experiment'
        for f in ('core.py', 'release.sha256',archive):
            (target/f).parent.mkdir(parents=True,exist_ok=True)
            shutil.copyfile(base/f,target/f)
        lab.mkdir()
        for f in ('models.py','net.py','fit.py','prepare.py','PLAN.md','check_models.py','local/lock.json',
                  'local/Inputs.jsonl','local/Labels_train.jsonl','local/Labels_val.jsonl',
                  'local/tables/Split.jsonl','local/tables/Design.jsonl'):
            (lab/f).parent.mkdir(parents=True,exist_ok=True)
            shutil.copyfile(ROOT/f,lab/f)
        assert not (lab/'local/Labels_test.jsonl').exists()
        if not args.catboost:
            (lab/'catboost.py').write_text('raise ImportError("Excluded to reproduce the original two methods")\n')
        else:
            subprocess.run([sys.executable,'-B','-c','import catboost;print(catboost.__version__)'],cwd=lab,check=True)
        for f in ('check_models.py','fit.py'):
            subprocess.run([sys.executable,'-B',f],cwd=lab,check=True,env={**os.environ,'PYTHONUTF8':'1'})
        result = json.loads((lab/'local/trained.json').read_text('utf8'))
        assert result['catboost'] == args.catboost
        if args.catboost:
            dest = ROOT/'local/catboost-validation'
            dest.mkdir(exist_ok=False)
            for f in ('trained.json','tables/Runs.jsonl'):
                shutil.copyfile(lab/'local'/f,dest/Path(f).name)
            print('Saved validation runs only. A new locked holdout is required for confirmation.')
        else:
            assert result['predictions'] == audit['locked'], 'Prediction bytes differ, check environment.'
            print('Identical predictions. No test answers in the training directory.')


if __name__ == '__main__':
    run()
