// Static checks only. The actual probe and all careers require the approved integration.
import {strict as assert} from 'node:assert';
import {execFileSync} from 'node:child_process';
import {join} from 'node:path';
import {day,here,schedule,repo,digest} from '../RC12Checks/store.mjs';
import {totals14} from '../RC12Checks/summary14.mjs';
const exec=(...args)=>execFileSync(process.execPath,[join(here,'rc12.mjs'),...args],{encoding:'utf8',windowsHide:true});
const h=schedule('four');
assert.deepEqual(JSON.parse(exec('plan','--profile=four')),{...h,until:'2030-08-01',mode:'delegated',careerSeasons:36});
assert.equal(day('2029-08-01'),1096);
assert.equal(day('2030-08-01'),1461);
assert.deepEqual(h.plans.map(p=>p.id),['K1','K2','K3','V1','V2','V3','N1','N2','N3']);
assert.equal(digest(join(here,'runs-four.csv')),'4354014881696aa2d416b50550f2ee698e244db764bce301e29da7fd51baf86e');
assert.equal(totals14([],h).passed,false);
execFileSync('git',['-C',repo,'diff','--exit-code','ee505bd9360e974a8df81381bb8758beff86a658','--','tools/RC12Checks/runs-four.csv'],{windowsHide:true});
console.log('PASS nine original seeds, clubs, dynamic flags, dates and CRLF CSV. No careers counted.');
