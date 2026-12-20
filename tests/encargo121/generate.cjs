// Node 24. Run from the repository root with the Vodka 0.8.1 checkout as argument.
const fs = require('node:fs'), vm = require('node:vm'), assert = require('node:assert/strict')
const read = name => fs.readFileSync(process.argv[2]+'/'+name,'utf8').replaceAll('\r','')
const ts = name => require('node:module').stripTypeScriptTypes(read('launcher/src/'+name+'.ts'))
const data = (src, names) => vm.runInNewContext(src.replaceAll('export ','')+'\n;({'+names+'})',{}, {timeout:1000})
const sections = ts('pages/settings/sections')
const {groups} = data(sections.slice(sections.indexOf('export const groups'),sections.indexOf('export function settingsSections')),'groups')
delete groups.launcher
const {settingCopy} = data(ts('pages/settings/copy'),'settingCopy')
const controls = ts('controls')
const {launchFields,segmentedTitleControls,titleSwitchOff,promptStyleOptions,friendlyDescriptions,hdrSliderFields,percentageKeys,pathFields,advancedGroup,advancedGroups} =
 data(controls.slice(controls.indexOf('const requiredPaths')),'launchFields,segmentedTitleControls,titleSwitchOff,promptStyleOptions,friendlyDescriptions,hdrSliderFields,percentageKeys,pathFields,advancedGroup,advancedGroups')
const es = vm.runInNewContext('('+ts('locales/es').split('export default')[1].trim()+')')
const preset = ts('graphics-presets')
const {profiles} = data(preset.slice(preset.indexOf('const profiles'),preset.indexOf('const proDetail')),'profiles')
const config = read('launcher/src-tauri/src/config.rs').split('impl Default for LaunchOptions')[1].split('\n}')[0]
const defaults = {}
for (const [,key,value] of config.matchAll(/^\s+(\w+): ([^,]+),/gm))
 defaults[key.replace(/_(.)/g,(_,c)=>c.toUpperCase())] = ({None:'',DEFAULT:'default','PlayStationInput::Auto':'auto','PathBuf::new()':''})[value] ?? value.replace("DEFAULT","default").replace('.into()','').replaceAll('"','')
const rust = read('crates/larp-game/src/settings.rs').replace(/\/\/.*$/gm,'')
const constants = Object.fromEntries([...rust.matchAll(/const (\w+): &\[Choice\] = ([^;]+);/g)].map(m=>m.slice(1)))
const defs = {}
function define(key,label,description,raw,advanced=false) {
 const src = constants[raw.trim()] ?? raw
 const values = src.includes('numbers!') ? src.match(/\d+/g) : [...src.matchAll(/c\("([^"]+)"/g)].map(m=>m[1])
 assert(values?.length,key+' '+src)
 defs[key]={label,description,values,advanced}
}
const settings=rust.split('pub const SETTINGS:')[1].split('\n];')[0]
for (const [,key,label,about,choices] of settings.matchAll(/Setting \{\s*key: "(.*?)",\s*page: .*?,\s*label: "(.*?)",\s*about: "(.*?)",[\s\S]*?choices: ([\s\S]*?),\s*when:/g))
 define(key,label,about,choices)
const overrides=[]
for (const [,key,label,about,choices] of settings.matchAll(/untested\("([^"]+)", "(.*?)", "(.*?)", .*?, Kind::\w+, (.*?), When::/g)) {
 define(key,label,about,choices,true)
 overrides.push(key)
}
for(const label of advancedGroups) groups.advanced.push([label,overrides.filter(key=>advancedGroup({key})===label)])
assert.equal(groups.advanced.slice(-advancedGroups.length).flatMap(g=>g[1]).length,overrides.length)
assert.equal(Object.keys(defs).length,settings.match(/untested\(|Setting \{/g).length)
const bindings = new Set('keybinds nativeAim aimSensitivity sensitivity invertY menuMouse wheelWeaponSwitch nativeActions autoPadLayout keyboardDriving vehicleAutoCenter sprintMode'.split(' '))
// Native defaultDetail drives the switch positions and slider readouts.
const detail = {}
for(const [,targets,value] of rust.split('pub const fn layer_default')[1].split('    }')[0].matchAll(/((?:Target::\w+(?:\(_\))?\s*\|?\s*)+)=> Some\("([^"]+)"\)/g))
 for(const [,target] of targets.matchAll(/Target::(\w+)/g)) detail[target]=value
for(const [,key,target] of settings.matchAll(/Setting \{\s*key: "(.*?)",[^]*?target: (?:Target::)?(\w+)/g))
 defs[key].detail=detail[target]??''
const fixes = require('./es.json')
const tr = s => fixes[s] ?? es[s] ?? s
const quote = JSON.stringify
const lines = []
const special = {preset:'preset',experimental:'fold',driverProfile:'action',shaderReplace:'folder',prompts:'select'}
const caps = {streamBudget:String((2n**64n-1n)>>20n),cardBudget:String((2n**64n-1n)>>20n),dstorageCacheGb:String((2n**64n-1n)>>30n),keptMipsMb:String(2n**64n-1n)}
for (const [page,sections] of Object.entries(groups)) for (const [group,keys] of sections) for (const key of keys) {
 const launch=launchFields.find(f=>f.key===key), def=defs[key], copy=settingCopy[key]??{}
 const target=bindings.has(key)?'bindings':special[key] && !['prompts','shaderReplace'].includes(key)?'ui':launch||['resolution','display_mode','frame_rate','prompts','shaderReplace'].includes(key)?'launch':'F10'
 assert(launch||def||special[key]||bindings.has(key),key)
 const label=copy.label??launch?.label??def?.label??key
 const desc=copy.description||launch?.description||friendlyDescriptions[key]||def?.description||pathFields.find(f=>f.key===key)?.help||({
   gameLanguage:'Selects the language used in the game.',skipIntro:'Skips the videos at startup.',
   dsTriggerStrength:'Controls the resistance of the adaptive triggers.'
 })[key]||""
 const baseline=defaults[key]??({prompts:'auto',shaderReplace:'',preset:'custom',display_mode:'borderless',frame_rate:'60'})[key]??'default'
 const slider=percentageKeys.has(key)||hdrSliderFields.includes(key)||['gamma','upscaler_sharpening','first_person_fov'].includes(key)
 const binary=def?.values.join('|')==='off|on' && ['on','off'].includes(def.detail)
 const type=special[key]??launch?.control??(bindings.has(key)?'bindings':slider?'slider':(titleSwitchOff[key]||binary)?'switch':'select')
 const seg=segmentedTitleControls[key]??(key==='prompts'?promptStyleOptions:[])
 let vals=launch?.choices?.map(o=>o[0])??def?.values??[]
 const labels=Object.fromEntries(launch?.choices??seg.map(o=>[o.value,o.label]))
 if(type==='toggle') vals=['false','true']
 if(key==='preset'){vals=profiles.map(o=>o.id).concat('custom'); for(const o of profiles)labels[o.id]=o.label}
 if(key==='prompts'){vals=seg.map(o=>o.value);Object.assign(labels,{auto:'Auto',keys:'Keyboard'})}
 if(target==='F10'||key==='resolution') vals=['default',...vals.filter(v=>v!=='default')]
 if(key==='upscaler') labels.off='TAAU'
 if(key==='reflex') labels.boost='On + Boost'
 if(key==='display_mode') labels.borderless='Borderless'
 if(key==='frame_rate') labels['60']='60 (Auto)'
 for(const item of seg) for(const match of item.matches??[]) labels[match]=item.label
 if(key==='display_mode')labels.borderless='Borderless'
 if(key==='perf_alerts')labels.default='Auto'
 if(key==='frame_warp_reach')labels.default='Auto ('+def.detail+')'
 if(key==='hdr_paper_white')labels.default='Auto ('+def.detail+')'
 if(key==='gamma')labels.default='Auto (2.40)'
 if(key==='upscaler_sharpening')labels.default='Auto ('+def.detail+')'
 const zero=slider&&(percentageKeys.has(key)||['upscaler_sharpening','gamma'].includes(key))?1:0
 const names=vals.map(v=>labels[v]??(v==='default'?(def?.advanced?'Console':'Auto'):v==='native'?'DLAA':v.replace(/\b\w/g,c=>c.toUpperCase())))
 const args=[page,group,tr(group),key,target,type,baseline,vals.join('|'),names.join('|'),names.map(tr).join('|'),String(launch?.min??(slider?0:'')),caps[key]??(slider?String(vals.length-1-zero):''),slider||type==='integer'?'1':'',label,tr(label),desc,tr(desc),launch?.unit??'',def?.detail??'',String(zero),def?.advanced===true]
 if(process.argv.includes('--missing')&&target!=='bindings') for(const x of [group,label,desc,...names]) if(x&&!es[x]&&!fixes[x]&&/[a-z]{2}/.test(x)) console.log(x)
 lines.push('            new VodkaOption('+args.map(x=>quote(x)).join(', ')+'),')
}
const result = '// Generated by tests/encargo121/generate.cjs from Vodka 0.8.1 (GPL-3.0).\nnamespace Pasttelito\n{\n    internal static class VodkaOptions\n    {\n        internal static readonly VodkaOption[] All = {\n'+lines.join('\n')+'\n        };\n        internal static readonly string[][] Presets = {\n'+profiles.map(o=>'            new[] { '+[o.id,o.mode,o.draw,o.density].map(x=>quote(x)).join(', ')+' },').join('\n')+'\n        };\n    }\n}\n'
const file='launcher-pasttelito/VodkaOptions.cs'
if(process.argv.includes('--check')) assert.equal(fs.readFileSync(file,'utf8').replaceAll('\r',''),result)
else fs.writeFileSync(file,result)
const table=fs.readFileSync(file,'utf8')
for(const [page,groupsForPage] of Object.entries(groups)) for(const [,keys] of groupsForPage) for(const key of keys)
 assert(table.split('\n').some(line=>line.startsWith('            new VodkaOption("'+page+'"')&&line.split('", "')[3]===key),key)
console.log(lines.length+' keys including '+overrides.length+' engine overrides')
