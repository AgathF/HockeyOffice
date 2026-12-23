import assert from 'node:assert/strict';
import { forfeit14 } from './analyze.mjs';

for (const [a,b,flag,expected] of [[4,5,1,'56'],[4,5,0,null],[0,5,1,'56'],[5,0,1,'67'],[0,0,1,'-1'],[0,5,0,null]]) {
  const result=forfeit14(['game',861,'НХЛ',1,56,67,a,b,flag].map(String));
  assert.equal(result && result[1],expected);
}
console.log('PASS technical flag and losing side');
