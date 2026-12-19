// Generate / verify the audit table for the opening pick assignments. No game dependency.
import assert from "node:assert/strict";
import {createRequire} from "node:module";
import {readFileSync,writeFileSync,mkdirSync} from "node:fs";
import {resolve,join} from "node:path";
import {pathToFileURL} from "node:url";
import {createHash} from "node:crypto";
import {zstdCompressSync,zstdDecompressSync} from "node:zlib";

const require=createRequire(join(resolve(process.env.HO_PARQUET_DEPS||"."),"package.json"));
const {parquetWriteBuffer,schemaFromColumnData}=await import(pathToFileURL(require.resolve("hyparquet-writer")));
const {parquetReadObjects,parquetMetadata}=await import(pathToFileURL(require.resolve("hyparquet")));
const cutoff="2026-08-01";
const sources={
  "trade23": "https://www.nhl.com/news/2023-24-nhl-trades-344953916",
  "trade24": "https://www.nhl.com/news/topic/trade-coverage/2024-25-nhl-trades",
  "trade25": "https://www.nhl.com/news/topic/catching-up-with/2025-26-nhl-trades",
  "trade26": "https://www.nhl.com/news/topic/trade-coverage/2026-27-nhl-trades",
  "Borgen": "https://www.nhl.com/rangers/news/rangers-acquire-2027-second-round-draft-pick-and-2028-conditional-third-round-draft-pick-in-exchange-for-will-borgen",
  "Tkachuk": "https://www.nhl.com/panthers/news/florida-panthers-acquire-forward-brady-tkachuk",
  "Bourque": "https://www.nhl.com/stars/news/dallas-stars-acquire-drafts-picks-from-nashville-predators-070126",
  "Sherwood": "https://www.nhl.com/canucks/news/canucks-acquire-cole-clayton-and-2nd-round-picks-in-2026-and-2027-from-san-jose",
  "Mikheyev": "https://www.nhl.com/canucks/news/canucks-acquire-4th-round-pick-in-2027-from-chicago",
  "Hague": "https://www.nhl.com/predators/news/predators-acquire-nicolas-hague-conditional-third-round-pick-in-2027-nhl-draft-from-vegas-2025-06-29",
  "Final": "https://www.nhl.com/news/2026-stanley-cup-final-schedule-television-results",
  "Peeke": "https://www.nhl.com/bruins/news/bruins-acquire-andrew-peeke-from-columbus-blue-jackets",
  "Nichushkin": "https://www.nhl.com/bluejackets/news/blue-jackets-acquire-valeri-nichushkin-from-colorado",
  "Rantanen": "https://www.nhl.com/stars/news/topic/press-releases/dallas-stars-acquire-forward-mikko-rantanen-from-the-carolina-hurricanes-sign-to-eight-year-contract-extension-030725",
  "Coleman": "https://www.nhl.com/wild/news/minnesota-wild-acquires-forward-blake-coleman-and-defenseman-olli-maatta-from-calgary-070226",
  "Lapierre": "https://www.nhl.com/penguins/news/penguins-acquire-forward-hendrix-lapierre-from-the-washington-capitals-in-exchange-for-a-2027-third-round-pick-and-2028-fifth-round-pick",
  "Tuch": "https://www.nhl.com/capitals/news/capitals-acquire-alex-tuch-from-the-buffalo-sabres",
  "Chinakhov": "https://www.nhl.com/bluejackets/news/cbj-trade-chinakhov-for-two-draft-picks-and-danton-heinen",
  "Kadri": "https://www.nhl.com/flames/news/flames-acquire-victor-olofsson-max-curran-picks-from-colorado",
  "Utah": "https://www.nhl.com/utah/news/nhl-bog-approves-establishment-of-new-franchise-in-utah-x8485",
  "Tomasino": "https://www.nhl.com/predators/news/predators-acquire-ny-rangers-fourth-round-pick-in-2027-nhl-draft-from-pittsburgh-2024-11-25",
  "Draft111": "https://www.nhl.com/penguins/news/penguins-draft-five-players-on-day-two-of-the-2026-nhl-draft",
  "Masters": "https://www.nhl.com/sharks/news/sharks-acquire-draft-selection-from-the-carolina-hurricanes",
  "Blankenburg": "https://www.nhl.com/predators/news/topic/press-releases/predators-acquire-fifth-round-pick-in-2027-nhl-draft-from-colorado-2026-03-04",
  "Draft161": "https://puckpedia.com/trade/1172",
  "Ersson": "https://www.nhl.com/senators/news/ottawa-senators-acquire-samuel-ersson-from-toronto-in-exchange-for-a-fifth-round-draft-pick",
  "Andersson": "https://www.nhl.com/flames/news/topic/transactions/flames-acquire-whitecloud-wiebe-picks-from-vegas",
  "Korpisalo": "https://www.nhl.com/rangers/news/rangers-acquire-joonas-korpisalo-in-exchange-for-2028-fourth-round-draft-pick-and-kalle-vaisanen",
  "Draft101": "https://www.nhl.com/capitals/news/caps-add-trio-of-prospects-on-day-two-of-nhl-draft",
  "Hoglander": "https://www.nhl.com/predators/news/topic/press-releases/predators-acquire-nils-hoglander-from-vancouver-2026-06-29",
  "Dowd": "https://www.nhl.com/capitals/news/capitals-acquire-2029-second-round-pick-2027-third-round-pick-and-goaltender-jesper-vikman-from-vegas-for-nic-dowd",
  "Myers": "https://www.nhl.com/canucks/news/canucks-acquire-2nd-and-4th-round-picks-from-dallas",
  "Kolesar": "https://www.nhl.com/goldenknights/news/topic/lawless/golden-knights-acquire-two-picks-from-red-wings-for-kolesar",
  "Dickinson": "https://www.nhl.com/news/topic/trade-coverage/chicago-blackhawks-trade-jason-dickinson-colton-dach-to-edmonton-oilers-for-andrew-mangiapane",
  "Gourde": "https://www.nhl.com/kraken/news/seattle-kraken-acquire-2026-2027-first-round-picks-a-2025-second-round-pick-and-forward-michael-eyssimont-in-exchange-for-forwards-oliver-bjorkstrand-yanni-gourde-and-a-2026-fifth-round-pick-pr",
  "Nemec": "https://www.nhl.com/flames/news/flames-acquire-simon-nemec-maxim-tsyplakov",
  "Nemec2": "https://www.nhl.com/devils/news/topic/press-releases/devils-acquire-picks-prospect-from-calgary-release-6-23-26",
  "Roy": "https://www.nhl.com/mapleleafs/news/maple-leafs-complete-trade-with-colorado",
  "Dorofeyev": "https://www.nhl.com/news/new-york-rangers-are-younger-faster-gm-chris-drury-says",
  "Peterka": "https://www.nhl.com/bruins/news/bruins-acquire-jj-peterka-from-utah-mammoth",
  "Pettersson": "https://www.nhl.com/news/marcus-pettersson-traded-to-new-york-rangers-by-vancouver-canucks",
  "McMann": "https://www.nhl.com/kraken/news/seattle-kraken-acquire-bobby-mcmann-pr",
  "Samoskevich": "https://www.nhl.com/kraken/news/seattle-kraken-acquire-forward-mackie-samoskevich-from-florida-in-exchange-for-a-2026-first-round-pick-and-2027-second-round-pick",
  "Trocheck": "https://www.nhl.com/utah/news/utah-s-free-agency-moves-live-blog-7-1-26",
  "Deslauriers": "https://www.nhl.com/flyers/news/flyers-acquire-2027-conditional-seventh-round-pick-from-carolina-in-exchange-for-nicolas-deslauriers",
  "Nelson": "https://www.nhl.com/avalanche/news/avalanche-acquire-nelson-dufour-from-new-york",
  "Laughton": "https://www.nhl.com/news/topic/trade-coverage/scott-laughton-traded-to-toronto-maple-leafs-by-philadelphia-flyers",
  "Coyle": "https://www.nhl.com/bluejackets/news/blue-jackets-acquire-forwards-charlie-coyle-miles-wood-colorado",
  "Maccelli": "https://www.nhl.com/mapleleafs/news/maple-leafs-acquire-maccelli-from-utah",
  "Toronto": "https://www.nhl.com/news/toronto-maple-leafs-roster-changes-for-2026-27-season",
  "Colton": "https://www.nhl.com/predators/news/topic/trade-deadline/predators-acquire-forward-ross-colton-and-goaltender-isak-posch-from-colorado-2026-06-16",
  "Carlo": "https://www.nhl.com/mapleleafs/news/maple-leafs-acquire-defenceman-brandon-carlo-from-boston"
};
const records=[];
const slots=new Set();
function append(year,round,original,receiver,date,deal,rule="fixed") {
    const key=[year,round,original].join("-");
    assert(!slots.has(key) && date<=cutoff && year>=2027 && round>=1 && round<=7,key);
    slots.add(key);
    const season=Number(date.slice(0,4))-(date.slice(5,7)<"07"?1:0);
    const idx="trade"+(season-2000);
    const tags=deal.split("+");
    if (deal==="Draft161") tags.push("Ersson");
    const refs=[sources[idx], ...tags.map(tag=>sources[tag]).filter(Boolean)];
    if (date==="2025-07-01") refs.push(sources.trade24);
    if (date==="2026-07-01") refs.push(sources.trade25);
    assert(refs[0]);
    records.push({year:+year,round:+round,original,receiver,rule,deal,event_date:date,
        cutoff,reviewed:"2026-12-19",source_urls:refs.join(" ")});
}
const input=readFileSync("PickOwners84.cs","utf8").replace(/\r\n/g,"\n");
for (const m of input.matchAll(/Set\((\d{4}), (\d), "([A-Z]+)", "([A-Z]+)"\); \/\/ ([\d-]+) (\S+)/g))
    append(...m.slice(1));
assert.equal(records.length,79);
const conditions=`2027 1 COL TOR 2026-03-05 Roy top10:COL,2028:TOR
2027 1 EDM CHI 2026-03-04 Dickinson top12:EDM,2028:CHI
2027 1 VGK NJD 2026-06-23 Nemec+Nemec2 top10:VGK,2028:NJD
2027 1 TBL SEA 2025-03-05 Gourde top10:TBL,2028:SEA+R3
2027 2 CBJ FLA/TOR 2026-06-21 Samoskevich+McMann earlier:FLA,later:TOR
2027 2 WPG FLA/TOR 2026-06-21 Samoskevich+McMann earlier:FLA,later:TOR
2028 1 DAL CAR 2025-03-07 Rantanen top10:DAL,2029:CAR
2028 1 FLA UTA 2026-06-26 Peterka top10:BOS,2029:BOS>UTA
2028 1 COL NJD 2026-06-23 Nemec+Nemec2 top10_or_owed_TOR:2029
2028 1 NYR VGK 2026-06-26 Dorofeyev top10:NYR,rollover_unmodeled
2029 1 FLA OTT 2026-06-21 Tkachuk top10:FLA,rollover_unmodeled
2030 1 NYR VAN 2026-07-01 Pettersson top10:NYR,2031:VAN`;
for (const line of conditions.split("\n")) append(...line.split(" "));
const columnData=Object.keys(records[0]).map(name=>({name,data:records.map(r=>r[name]),
    type:["year","round"].includes(name)?"INT32":"STRING"}));
const schema=schemaFromColumnData({columnData});
const fingerprint=createHash("sha256").update(input).update(JSON.stringify(records)).digest("hex");
const out="research/g84/PickOwners84.parquet";
if (process.argv[2]==="--build") {
    mkdirSync("research/g84",{recursive:true});
    const bytes=parquetWriteBuffer({columnData:columnData.map(({name,data})=>({name,data})),schema,
        codec:"ZSTD",compressors:{ZSTD:b=>zstdCompressSync(b)},
        createdBy:"HockeyOffice G8.4 / hyparquet-writer",
        kvMetadata:[{key:"snapshot",value:cutoff},{key:"source_sha256",value:fingerprint}]});
    writeFileSync(out,Buffer.from(bytes));
}
const bytes=readFileSync(out);
const file=bytes.buffer.slice(bytes.byteOffset,bytes.byteOffset+bytes.byteLength);
const meta=parquetMetadata(file);
assert(meta.row_groups.every(g=>g.columns.every(c=>c.meta_data.codec==="ZSTD")));
assert.equal(meta.key_value_metadata.find(k=>k.key==="source_sha256").value,fingerprint);
const rows=await parquetReadObjects({file,compressors:{ZSTD:b=>zstdDecompressSync(b)}});
assert.deepEqual(rows,records);
console.log("PASS",rows.length,"pick records, Parquet ZSTD, source",fingerprint);
