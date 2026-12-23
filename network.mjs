import {networks,valid} from './registry.mjs'
const pause=ms=>new Promise(r=>setTimeout(r,ms)),last=new Map(),cache=new Map()
export function decimal(num,n){
 let b=BigInt(num);if(b<0n||!Number.isInteger(n)||n<0||n>36)throw Error()
 let s=String(b).padStart(n+1,'0')
 return n?s.slice(0,-n)+(('.'+s.slice(-n)).replace(/0+$/,'').replace(/\.$/,'')):s
}
export function client(transport=fetch){
 return async function request(url,body,ttl=20000){
 let key=url+JSON.stringify(body),now=Date.now(),h=new URL(url).hostname
 if(cache.get(key)?.until>now&&transport===fetch)return cache.get(key).value
 let wait=(last.get(h)||0)-now
 if(wait>3500)throw Error()
 last.set(h,Math.max(now,last.get(h)||0)+(h.includes('blockcypher')?1250:450))
 if(wait>0)await pause(wait)
 let r=await transport(url,{redirect:'error',signal:AbortSignal.timeout(10000),...(body?{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify(body)}:{})})
 if(r.status===429)last.set(h,Date.now()+1000*Math.max(60,Number(r.headers.get('retry-after'))||60))
 if(!r.ok)throw Error()
 let chunks=[],size=0
 for await(let b of r.body){if((size+=b.length)>3000000)throw Error();chunks.push(b)}
 let v=JSON.parse(Buffer.concat(chunks).toString(),(k,x,c)=>typeof x==='number'&&Number.isInteger(x)&&!Number.isSafeInteger(x)?c.source:x)
 if(v==null||v.error||v.Error||v.success===false)throw Error()
 if(cache.size>24)cache.delete(cache.keys().next().value)
 if(transport===fetch)cache.set(key,{until:Date.now()+ttl,value:v})
 return v
 }
}
const req=client()
async function fallback(list,f){
 for(let item of list)try{return await f(item)}catch{}
 throw Error('unavailable')
}
const optional=async(f,alt=[])=>{try{return await f()}catch{return alt}}
function int(x){if(!/^(0x[a-fA-F0-9]+|\d+)$/.test(String(x)))throw Error();return BigInt(x)}
const tx=(id,t,dir,amount='')=>{
 if(!/^[a-zA-Z0-9]{32,100}$/.test(id))throw Error()
 let ms=typeof t==='string'?Date.parse(t):Number(t)
 return {id,time:Number.isFinite(ms)&&ms>0?ms:0,dir,amount}
}
function amount(x,n){return decimal(int(x),n.dec)}
function rpc(n,method,params){
 return fallback(n.rpc,async host=>{
 let v=await req('https://'+host+'/',{jsonrpc:'2.0',id:1,method,params})
 if(v.result==null)throw Error();return v.result
 })
}
const safeName=s=>String(s||'').replace(/[^a-zA-Z0-9._-]/g,'').slice(0,14)
async function evm(n,a){
 let url='https://'+n.scan+'/api/v2/addresses/'+a
 let balance=await fallback([0,1],async i=>amount(i?(await req(url)).coin_balance:await rpc(n,'eth_getBalance',[a,'latest']),n))
 let rows=n.scan.startsWith('bsc')?null:await optional(async()=> (await req(url+'/transactions')).items.slice(0,15).map(x=>tx(x.hash,x.timestamp,x.from.hash.toLowerCase()===a.toLowerCase()?'OUT':'IN',amount(x.value,n))),null)
 if(!rows&&!n.scan.startsWith('polygon'))rows=await optional(async()=>{
 let d=await req('https://api.'+(n.scan.startsWith('bsc')?'binplorer.com':'ethplorer.io')+'/getAddressTransactions/'+a+'?apiKey=freekey')
 return d.slice(0,12).map(x=>tx(x.hash,x.timestamp*1000,x.from.toLowerCase()===a.toLowerCase()?'OUT':'IN',Number.isFinite(+x.value)?String(x.value):''))
 },null)
 if(!rows)rows=await optional(async()=>{
 let chain=n.coin===60&&n.scan.startsWith('bsc')?56:n.scan.startsWith('polygon')?137:1
 let data=await req('https://api.routescan.io/v2/network/mainnet/evm/'+chain+'/etherscan/api?module=account&action=txlist&address='+a+'&page=1&offset=10&sort=desc')
 return data.result.map(x=>tx(x.hash,x.timeStamp*1000,x.from.toLowerCase()===a.toLowerCase()?'OUT':'IN',amount(x.value,n)))
 },null)
 let tokens=n.scan.startsWith('bsc')?null:await optional(async()=> (await req(url+'/tokens?type=ERC-20')).items.slice(0,10).map(x=>safeName(x.token.symbol)+' · '+decimal(int(x.value),Number(x.token.decimals))+' · '+safeName(x.token.address_hash||x.token.address)),null)
 if(!tokens){
 let [code,contract,units]=n.scan.startsWith('bsc')?['USDT','0x55d398326f99059ff775485246999027b3197955',18]:n.scan.startsWith('polygon')?['USDC','0x3c499c542cef5e3811e1192ce70d8cc03d5c3359',6]:['USDC','0xa0b86991c6218b36c1d19d4a2e9eb0ce3606eb48',6]
 tokens=await optional(async()=>[code+' · '+decimal(int(await rpc(n,'eth_call',[{to:contract,data:'0x70a08231'+a.slice(2).padStart(64,'0')},'latest'])),units)],null)
 }
 return {balance,rows,tokens}
}
async function bitcoin(n,a){
 return fallback(['blockstream.info','mempool.space'],async host=>{
 let url='https://'+host+'/api/address/'+a
 let c=(await req(url)).chain_stats
 let balance=decimal(int(c.funded_txo_sum)-int(c.spent_txo_sum),8)
 let rows=await optional(async()=> (await req(url+'/txs/chain')).slice(0,15).map(x=>{
 let net=x.vout.filter(y=>y.scriptpubkey_address===a).reduce((s,y)=>s+int(y.value),0n)-x.vin.filter(y=>y.prevout?.scriptpubkey_address===a).reduce((s,y)=>s+int(y.prevout.value),0n)
 return tx(x.txid,x.status.block_time*1000,net<0?'OUT':net>0?'IN':'—',decimal(net<0?-net:net,8))
 }),null)
 return {balance,rows}
 })
}
async function utxo(k,n,a){
 return fallback(['cypher','chair'],async name=>{
 if(name==='chair'){
 let d=(await req('https://api.blockchair.com/'+n.id+'/dashboards/address/'+a+'?transaction_details=true&limit=10')).data[a]
 return {balance:amount(d.address.balance,n),rows:await optional(()=>d.transactions.map(x=>tx(x.hash,x.time.replace(' ','T')+'Z',x.balance_change<0?'OUT':'IN',decimal(BigInt(Math.abs(x.balance_change)),8))),null)}
 }
 let d=await req('https://api.blockcypher.com/v1/'+k.toLowerCase()+'/main/addrs/'+a+'?limit=30')
 let balance=amount(d.balance,n)
 let rows=await optional(()=>{
 if(d.n_tx===0)return []
 let sums=new Map()
 for(let x of d.txrefs){
 let old=sums.get(x.tx_hash)
 sums.set(x.tx_hash,{t:x.confirmed,v:(old?.v||0n)+(x.tx_input_n>=0?-1n:1n)*int(x.value)})
 }
 return [...sums].slice(0,12).map(([id,x])=>tx(id,x.t,x.v<0?'OUT':'IN',decimal(x.v<0?-x.v:x.v,8)))
 },null)
 return {balance,rows}
 })
}
async function sol(n,a){
 let balance=amount((await rpc(n,'getBalance',[a,{commitment:'finalized'}])).value,n)
 let rows=await optional(async()=>{
 let sig=await rpc(n,'getSignaturesForAddress',[a,{limit:6,commitment:'finalized'}])
 let list=[]
 for(let x of sig){
 let row=tx(x.signature,x.blockTime*1000,'—')
 if(list.length<3)await optional(async()=>{
 let d=await rpc(n,'getTransaction',[x.signature,{encoding:'jsonParsed',maxSupportedTransactionVersion:0}])
 let i=d.transaction.message.accountKeys.findIndex(y=>y.pubkey===a)
 let diff=int(d.meta.postBalances[i])-int(d.meta.preBalances[i])
 if(diff){row.dir=diff>0?'IN':'OUT';row.amount=decimal(diff<0?-diff:diff,9)}
 })
 list.push(row)
 }
 return list
 },null)
 let tokens=await optional(async()=> (await rpc(n,'getTokenAccountsByOwner',[a,{programId:'TokenkegQfeZyiNwAJbNbGKPFXCWuBvf9Ss623VQ5DA'},{encoding:'jsonParsed'}])).value.slice(0,10).map(z=>{let i=z.account.data.parsed.info;return safeName(i.mint)+'… · '+decimal(int(i.tokenAmount.amount),i.tokenAmount.decimals)}),null)
 return {balance,rows,tokens}
}
async function tron(n,a){
 let host='https://api.trongrid.io',url=host+'/v1/accounts/'+a
 let balance=await fallback([0,1],async i=>{
 let v=i?(await req(url)).data[0]:await req(host+'/wallet/getaccount',{address:a,visible:true})
 if(!v.address)throw Error()
 return amount(v.balance??0,n)
 })
 let rows=await optional(async()=> (await req(url+'/transactions?only_confirmed=true&limit=15')).data.map(x=>{
 let v=x.raw_data.contract[0],p=v.parameter.value
 return tx(x.txID,x.block_timestamp,v.type==='TransferContract'?(p.owner_address.toLowerCase()===Buffer.from(b58.decode(a)).toString('hex')?'OUT':'IN'):'—',v.type==='TransferContract'?amount(p.amount,n):'')
 }),null)
 let tokens=await optional(async()=> (await req(url)).data[0].trc20.slice(0,10).map(o=>safeName(Object.keys(o)[0])+'… · '+int(Object.values(o)[0])+' raw'),null)
 return {balance,rows,tokens}
}
import {b58} from './registry.mjs'
export async function inspect(k,a){
 if(!valid(k,a))throw Error('invalid')
 let n=networks[k],r=await (n.evm?evm(n,a):k==='SOL'?sol(n,a):k==='TRX'?tron(n,a):k==='BTC'?bitcoin(n,a):utxo(k,n,a))
 return {k,a,...r,stamp:Date.now()}
}
export async function prices(){
 let list=Object.entries(networks)
 return fallback([0,1],async i=>{
 let j=await req(i?'https://api.coinbase.com/v2/exchange-rates?currency=USD':'https://api.coingecko.com/api/v3/simple/price?ids='+list.map(x=>x[1].id).join(',')+'&vs_currencies=usd',null,120000)
 let p={}
 for(let [k,n] of list){let v=i?1/Number(j.data.rates[k]):Number(j[n.id]?.usd);if(v>0&&Number.isFinite(v))p[k]=v}
 if(!Object.keys(p).length)throw Error()
 return p
 })
}

