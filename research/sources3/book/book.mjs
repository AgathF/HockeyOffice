// Run from the sources3 directory. The private snapshot and workbook stay outside Git.
import fs from 'node:fs/promises'
import path from 'node:path'
import os from 'node:os'
import {createRequire} from 'node:module'
import assert from 'node:assert/strict'

// Use the managed runtime directly if a junction to its node_modules is unavailable.
const home = path.join(os.homedir(), '.cache/codex-runtimes/codex-primary-runtime/dependencies/node')
const dep = createRequire(path.join(home, 'package.json'))
const {Workbook, SpreadsheetFile} = dep('@oai/artifact-tool')
const JSZip = dep('jszip')
const input = JSON.parse((await fs.readFile('local/book.json', 'utf8')).replace(/^\uFEFF/, ''))
const wb = Workbook.create()
const navy = '#153553', slate = '#465D76', blue = '#164F78', cyan = '#08716C'
const font = (color, bold=false, size=10) => ({name:'Arial', size, color, bold})
const col = n => (n < 26 ? '' : col(Math.floor(n / 26) - 1)) + String.fromCharCode(65 + n % 26)
const fixText = v => typeof v === 'string' && v.startsWith('=') ? "'" + v : v
function dateValue(value) {
    if (!value) return null
    const iso = String(value).replace(/^(\d\d)\.(\d\d)\.(\d{4})$/, '$3-$2-$1')
    if (!/^\d{4}-\d\d-\d\d$/.test(iso)) return null
    const day = new Date(iso+'T00:00:00Z')
    // Excel date serials avoid ISO timestamps in the rendered table preview.
    return Number.isFinite(day.valueOf()) && day.toISOString().startsWith(iso) ? day.valueOf()/86400000+25569 : null
}

// Conservative widths for Arial 10 pt, with room for filter arrows in the header.
function wrapLines(value, px) {
    if (typeof value !== 'string') return 1
    let lines = 0
    for (const paragraph of value.split(/\r?\n/)) {
        let used = 0
        lines++
        for (const word of paragraph.split(/\s+/)) {
            let width = 0
            for (const c of word) width += /[il1.,:'!|тг]/.test(c) ? 4.7 :
                /[ШЩЖФЮЫМWшщюмф]/.test(c) ? 11.6 : /[А-ЯA-Z]/.test(c) ? 9.8 : 7.9
            if (used && used + width + 4 > px) { lines++; used = 0 }
            while (width > px) { lines++; width -= px }
            used += width + 4
        }
    }
    return lines
}
function prepare(s, order) {
    const {name, headers, title, rows} = s
    assert(name && name.length <= 31 && !/[:*?/\\[\]]/.test(name), 'Invalid sheet name ' + name)
    const n = headers.length, last = col(n-1), end = rows.length + 4
    assert(n > 0 && rows.length > 0 && rows.every(r => r.length === n), 'Empty or non-rectangular table ' + name)
    assert(new Set(headers.map(h => h.trim().toLowerCase())).size === n, 'Duplicate headers ' + name)
    const tableRange = 'A4:' + last + end
    const sheet = wb.worksheets.add(name)
    const r = addr => sheet.getRange(addr)
    const widths = headers.map((h,j) => Math.round(Math.max(
        94, s.widths?.[j] || 154, Math.min(256, Math.max(...h.split(/\s+/).map(w => w.length)) * 9 + 31)
    )))
    const dates = headers.map((h,j) => {
        const values = rows.map(row=>row[j]).filter(x => x!=null && x!=='')
        while (widths[j]<1420 && values.some(v => typeof v==='string' && v.length>150 &&
            wrapLines(v,widths[j]-16)>28)) widths[j]+=90
        if (values.length && values.every(v => dateValue(v))) {
            widths[j] = Math.max(widths[j],118)
            return true
        }
        return false
    })
    const span = widths.reduce((a,b) => a+b, 0)
    const split = span > 1180 && widths[0] <= 400 ? (n > 6 && widths[0]+widths[1] < 340 ? 2 : 1) : 0
    const primary = !order
    sheet.showGridLines = false
    if (primary || order < 3) sheet.tabColor = primary ? navy : blue
    widths.forEach((v,j) => { r(col(j)+'4').format.columnWidthPx = v })
    r('A1').format.rowHeightPx = 10
    for (const [i,v] of [title || name, s.subtitle || ''].entries()) {
        const row = i+2, range = r('A'+row+':'+last+row)
        r('A'+row).values = [[fixText(v)]]
        range.format = {font:font(i ? slate : navy, !i, i ? 10 : 15), verticalAlignment:'center',
            horizontalAlignment:'left', wrapText:false, rowHeightPx:v ? (i ? 36 : 39) : 10}
        if (!i) range.format.borders = {bottom:{style:'thin', color:'#8BAFCD'}}
    }

    r('A4:'+last+'4').values = [headers]
    for (let i=0; i<rows.length; i+=400) {
        const block = rows.slice(i,i+400).map(row => row.map((v,j) => dates[j] ? dateValue(v) : fixText(v)))
        sheet.getRangeByIndexes(i+4,0,block.length,n).values = block
    }
    const table = sheet.tables.add(tableRange,true,'PlayerSources_'+(order+1))
    table.style = 'TableStyleLight9'
    table.showFilterButton = true
    const hh = Math.max(...headers.map((v,j) => wrapLines(v,widths[j]-34)))
    r('A4:'+last+'4').format = {fill:primary ? navy : blue, font:font('#FFFFFF',true),
        verticalAlignment:'center', horizontalAlignment:'center', wrapText:true,
        rowHeightPx:Math.max(38,hh*18+10), borders:{insideVertical:{style:'thin',color:'#FFFFFF'}}}
    const data = r('A5:'+last+end)
    const baseline = Math.max(primary ? 38 : 28, s.height ?? 0)
    const heights = rows.map(row => Math.max(baseline, Math.max(...row.map((v,j)=>wrapLines(v,widths[j]-16))) * 18 + 10))
    const histogram = new Map()
    for (const h of heights) histogram.set(h,(histogram.get(h)||0)+1)
    const typical = [...histogram].sort((a,b)=>b[1]-a[1])[0][0]
    data.format = {verticalAlignment:'center',wrapText:true,font:font('#21364A'),rowHeightPx:typical}
    if (rows.length<400) data.format.borders={insideHorizontal:{style:'thin', color:'#DAE6EE'}}
    for (let j=0; j<n; j++) {
        const region = r(col(j)+'5:'+col(j)+end)
        const values = rows.map(row=>row[j]).filter(x => x!=null && x!=='')
        const numeric = values.length && values.every(v => typeof v==='number')
        if (dates[j]) {
            region.setNumberFormat('yyyy-mm-dd')
            region.format.horizontalAlignment = 'right'
        } else if (numeric) {
            region.format.horizontalAlignment = 'right'
            const integral = values.every(Number.isInteger)
            const unit = /^(год|сезон|id|№)/i.test(headers[j]) || Math.max(...values.map(Math.abs)) < 1000
            const precision = Math.min(6, Math.max(...values.map(x=>String(x).split('.')[1]?.length||0)))
            const format = (unit ? '0' : '#,##0') + (integral ? '' : '.'+'0'.repeat(precision||2))
            region.setNumberFormat(s.formats?.[j] || (format + '_0'))
        } else {
            region.format.horizontalAlignment = 'left'
            if (values.length && values.every(v=>/^https?:\/\//.test(v))) region.format.font = font('#105F92')
        }
        if (!j || (primary && numeric)) region.format.font = font(primary && numeric ? cyan : navy,true)
        if (!j && primary) region.format.fill = '#EDF4FA'
    }
    for (let i=0; i<heights.length;) {
        const h = heights[i]
        assert(h <= 530, name+'!'+(i+5)+': widen long text column before writing')
        let next = i+1
        while (heights[next] === h) next++
        if (h !== typical) r('A'+(i+5)+':A'+(next+4)).format.rowHeightPx = h
        i = next
    }
    sheet.freezePanes.freezeRows(4)
    if (split) sheet.freezePanes.freezeColumns(split)
    let cut = 0, w = 0
    while (cut < n && w < 1050 && w+widths[cut] < 1600) w += widths[cut++]
    let until = 4, h = 130
    while (until < end && h < (primary ? 790 : 335)) h += heights[until++-4]
    const range = 'A1:'+col(Math.max(0,cut-1))+until
    console.log(name,rows.length,n,tableRange)
    return {name, tableRange, split, range}
}
const pages = input.sheets.map(prepare)
wb.recalculate()
const check = await wb.inspect({kind:'table',sheetId:pages[0].name,range:pages[0].range,
    include:'values,formulas',tableMaxRows:5,tableMaxCols:4,maxChars:1100})
assert(check.ndjson, 'Missing overview')
const errors = await wb.inspect({kind:'match',searchTerm:'#REF!|#DIV/0!|#VALUE!|#NAME\\?|#NUM!|#NULL!|#SPILL!|#CALC!',
    options:{useRegex:true,maxResults:10},maxChars:1200})
assert(!/#REF!|#DIV\/0!|#VALUE!|#NAME\?|#NUM!|#NULL!|#SPILL!|#CALC!/.test(errors.ndjson), 'Excel error in source data')
const previews = []
for (const {name, range} of pages) {
    const preview = await wb.render({sheetName:name,range,format:'png',scale:1})
    previews.push(Buffer.from(await preview.arrayBuffer()))
}
if (process.argv.includes('--contact') && previews.length>1) {
    const sharp = dep('sharp')
    const dims = await Promise.all(previews.map(b => sharp(b).metadata()))
    const w = Math.max(...dims.map(d=>d.width))+12
    const bottoms = [0,0]
    const tiles = previews.map((input,i) => {
        const j = bottoms[0] <= bottoms[1] ? 0 : 1
        const top = bottoms[j]
        bottoms[j] += dims[i].height+12
        return {input,left:w*j,top}
    })
    await sharp({create:{width:w*2,height:Math.max(...bottoms),channels:3,background:'#DDE6EE'}})
        .composite(tiles).png().toFile('local/preview.png')
} else await fs.writeFile('local/preview.png',previews[0])
await fs.mkdir('outputs',{recursive:true})
const dest='outputs/HockeyOffice-PlayerSources-v3.xlsx'
const output = await SpreadsheetFile.exportXlsx(wb)
await output.save(dest)
const zip = await JSZip.loadAsync(await fs.readFile(dest))
for (const [i,p] of pages.entries()) {
    const table = await zip.file('xl/tables/table'+(i+1)+'.xml').async('string')
    const sheet = await zip.file('xl/worksheets/sheet'+(i+1)+'.xml').async('string')
    assert(table.includes('autoFilter ref="'+p.tableRange+'"'), p.name+': filters')
    assert(sheet.includes('ySplit="4"'),p.name+': rows')
    if(p.split) assert(sheet.includes('xSplit="'+p.split+'"'),p.name+': columns')
    assert(!sheet.includes(' t="e"'),p.name+': Excel error')
}
console.log('Verified',pages.length,'filtered tables')
