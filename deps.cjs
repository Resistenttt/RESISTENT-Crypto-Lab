const fs=require('fs'),hash=b=>require('crypto').createHash('sha256').update(b).digest('hex')
async function load(url){for(let i=0;i<4;i++)try{let r=await fetch(url,{signal:AbortSignal.timeout(140000)});if(r.ok)return Buffer.from(await r.arrayBuffer())}catch{}throw Error(url)}
async function get(file,url,h){if(fs.existsSync(file)&&hash(fs.readFileSync(file))===h)return
let b=await load(url);if(hash(b)!==h)throw Error('Hash '+file);fs.writeFileSync(file,b)}
;(async()=>{
let base='https://nodejs.org/dist/v24.24.0/'
let h='48d1892809ac34d21aed7b21b3fbf6d6a4273b34a6637215e02f2d8fcefcb38e'
console.log(h)
await get('node.exe',base+'win-x64/node.exe',h)
if(!fs.existsSync('node-license.txt'))fs.writeFileSync('node-license.txt',await load('https://raw.githubusercontent.com/nodejs/node/v24.24.0/LICENSE'))
})()


