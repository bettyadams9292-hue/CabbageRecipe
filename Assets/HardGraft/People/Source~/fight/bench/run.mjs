import {readFileSync,readdirSync,writeFileSync,existsSync,copyFileSync} from 'node:fs';import {spawnSync} from 'node:child_process';
const out=import.meta.dirname.replace(/\\/g,'/'),v=readFileSync('ProjectSettings/ProjectVersion.txt','utf8').match(/m_EditorVersion: (\S+)/)[1],D=`C:/Program Files/Unity/Hub/Editor/${v}/Editor/Data/DotNetSdk`;
const sdk=readdirSync(D+'/sdk').find(d=>existsSync(`${D}/sdk/${d}/Roslyn/bincore/csc.dll`)),rt=readdirSync(D+'/shared/Microsoft.NETCore.App')[0],R=`${D}/shared/Microsoft.NETCore.App/${rt}`;
const pc=readdirSync('Library/PackageCache').find(d=>d.startsWith('com.unity.nuget.newtonsoft-json'));const nj=`Library/PackageCache/${pc}/Runtime/Newtonsoft.Json.dll`;copyFileSync(nj,out+'/Newtonsoft.Json.dll');
const refs=readdirSync(R).filter(f=>/^(System|Microsoft|mscorlib|netstandard).*\.dll$/.test(f)&&!/Native/.test(f)).map(f=>`-r:"${R}/${f}"`);
writeFileSync(out+'/a.rsp',[...refs,`-r:"${nj}"`,'-langversion:9','-optimize+','-nowarn:1701,1702','-out:"'+out+'/t.dll"',...['Sim','Anim'].flatMap(d=>readdirSync('Assets/HardGraft/Scripts/'+d).filter(f=>f.endsWith('.cs')).map(f=>`"Assets/HardGraft/Scripts/${d}/${f}"`)),`"${out}/Main.cs"`].join('\n'));
let r=spawnSync(D+'/dotnet.exe',[`${D}/sdk/${sdk}/Roslyn/bincore/csc.dll`,'-noconfig','@'+out+'/a.rsp'],{encoding:'utf8'});if(r.status){console.log(r.stdout.split('\n').filter(l=>/error/.test(l)).join('\n'));process.exit(1)}
writeFileSync(out+'/t.runtimeconfig.json',JSON.stringify({runtimeOptions:{tfm:'net'+rt.split('.').slice(0,2).join('.'),framework:{name:'Microsoft.NETCore.App',version:rt}}}));
r=spawnSync(D+'/dotnet.exe',[out+'/t.dll',process.cwd(),...process.argv.slice(2)],{encoding:'utf8',timeout:400000});console.log(r.stdout+r.stderr);
