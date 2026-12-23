import {createInterface} from 'node:readline'
import {inspect,prices} from './network.mjs'
import {valid} from './registry.mjs'
for await(let line of createInterface({input:process.stdin})){
 try{
 if(line.length>120)throw Error('invalid')
 let [k,a]=line.split(' ')
 if(k==='prices'){console.log(JSON.stringify({quotes:await prices()}));continue}
 if(!valid(k,a))throw Error('invalid')
 let r
 try{r=await inspect(k,a)}catch{await new Promise(r=>setTimeout(r,1600));r=await inspect(k,a)}
 console.log(JSON.stringify(r))
 }catch(e){console.log(JSON.stringify({error:e.message==='invalid'?'invalid':'network'}))}
}
