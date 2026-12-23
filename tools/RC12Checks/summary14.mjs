import assert from 'node:assert/strict';
import { date } from './store.mjs';

export const passed14=(s,h)=>!s.provisional && s.atEnd && !s.issues && s.days===h.end &&
  s.through===date(h.end) && s.careerSeasons===h.years && s.seasonsConfirmed===3*h.years;

export function totals14(all,h){
  const ids=new Set();
  for(const s of all){
    assert(h.plans.some(p=>p.id===s.career) && !ids.has(s.career),'Unknown or duplicate career');
    assert(s.careerSeasons>=0 && s.careerSeasons<=h.years && Number.isInteger(s.careerSeasons));
    ids.add(s.career);
  }
  const careers=all.length;
  const seasons=all.reduce((a,s)=>a+s.careerSeasons,0);
  const target=h.years*h.plans.length;
  return {profile:h.name,until:date(h.end),daysPerCareer:h.end,careers,seasons,target,
    passed:careers===h.plans.length && seasons===target && all.every(s=>passed14(s,h))};
}
