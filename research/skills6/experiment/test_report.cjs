// Offline logic/markup smoke test with a tiny DOM substitute. No browser or network.
const fs = require('node:fs')
const path = require('node:path')
const vm = require('node:vm')
const assert = require('node:assert/strict')
const html = fs.readFileSync(path.join(__dirname,'outputs','HockeyOffice-Experiment-v6.html'),'utf8')
const nodes = {}
function make(id) {
  return {id,value:'',textContent:'',innerHTML:'',append(el){ nodes[el.id]=el }}
}
for(const [,id] of html.matchAll(/ id="([^"]+)"/g)) {
  assert(!nodes[id])
  nodes[id]=make(id)
}
nodes.source.textContent=html.match(/<script type="application\/json" id="source">([\s\S]+?)<\/script>/)[1]
const ctx = vm.createContext({document:{getElementById:id=>nodes[id],createElement:()=>make('')}})
vm.runInContext(html.match(/<script>([\s\S]+?)<\/script>/)[1],ctx,{timeout:10000})
const data = JSON.parse(nodes.source.textContent)
assert.equal(data.cells.length,125)
assert.equal(nodes.pos.value,'F')
assert.equal(nodes.metric.value,'blocks')
assert.equal(nodes.mask.value,'rich')
let count=0
for(const cell of data.cells) {
  for(const k of ['task','league','pos','metric','mask']) nodes[k].value=cell.d[k]
  nodes.task.onchange()
  assert.equal(vm.runInContext('current.d.fields',ctx),cell.d.fields)
  assert.equal(nodes.errors.innerHTML.match(/<tr/g).length,cell.m.length+1)
  assert(nodes.errors.innerHTML.includes('class="chosen"'))
  assert(!['errors','scope','groups','spread','examples','extra'].some(id=>/undefined|NaN|Infinity/.test(nodes[id].innerHTML)))
  for(const row of cell.x) assert.equal(row.length,6)
  count+=cell.x.length
  if(cell.x.length>8) {
    nodes.next.onclick()
    assert(!nodes.prev.disabled)
    nodes.prev.onclick()
  }
  nodes.query.value='___absent___'
  nodes.query.oninput()
  assert(nodes.next.disabled&&nodes.prev.disabled)
  nodes.query.value=cell.x[0][0]
  nodes.query.oninput()
  assert(nodes.examples.innerHTML.includes(cell.x[0][0]))
}
assert.equal(count,10782)
assert.equal(data.skills.length,41)
assert.equal(data.players.length,5)
console.log(data.cells.length,'scenarios,',count,'examples,',data.pairs.length,'pairs. Search, pagination and tables OK.')
