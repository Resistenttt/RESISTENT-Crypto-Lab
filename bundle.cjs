const fs=require('fs'),build=require('esbuild').build
fs.mkdirSync('app',{recursive:true})
;(async()=>{for(let name of ['bridge','studio']){
let r=await build({plugins:[{name:'files',setup(b){b.onResolve({filter:/.*/},x=>x.path.startsWith('node:')?{external:true,path:x.path}:{namespace:'virtual',path:require.resolve(x.kind==='entry-point'?'./'+x.path:x.path.startsWith('.')?require('path').resolve(require('path').dirname(x.importer),x.path):x.path)});b.onLoad({filter:/.*/,namespace:'virtual'},x=>({contents:fs.readFileSync(x.path,'utf8'),loader:'js'}))}}],entryPoints:[name+'.mjs'],platform:'node',target:'node24',bundle:true,format:'esm',outfile:'app/'+name+'.mjs',metafile:true})
let modules=Object.keys(r.metafile.inputs)
if(name==='bridge'&&modules.some(s=>s.includes('wallet')||s.includes('bip39')||s.includes('bip32')))throw Error('isolation')
if(name==='studio'&&modules.some(s=>s.includes('network')))throw Error('isolation')
}
let notices=fs.readFileSync('node-license.txt','utf8')
for(let x of ['@scure/base','@scure/bip32','@scure/bip39','@noble/hashes','@noble/curves'])notices+='\n'+x+'\n'+fs.readFileSync('node_modules/'+x+'/LICENSE','utf8')
fs.writeFileSync('app/NOTICE.txt',notices)
fs.copyFileSync('node.exe','app/node.exe')
})()
