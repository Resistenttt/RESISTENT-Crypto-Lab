import {createBase58check,base58,bech32,bech32m} from '@scure/base'
import {sha256} from '@noble/hashes/sha2.js'
import {keccak_256} from '@noble/hashes/sha3.js'
import {bytesToHex,utf8ToBytes} from '@noble/hashes/utils.js'
export const b58=createBase58check(sha256)
export const networks={
 BTC:{name:'Bitcoin',id:'bitcoin',coin:0,version:[0,5],hrp:'bc',dec:8},
 ETH:{name:'Ethereum',id:'ethereum',coin:60,evm:true,dec:18,rpc:['ethereum-rpc.publicnode.com','eth.drpc.org'],scan:'eth.blockscout.com'},
 SOL:{name:'Solana',id:'solana',coin:501,dec:9,rpc:['api.mainnet-beta.solana.com','solana-rpc.publicnode.com']},
 TRX:{name:'TRON',id:'tron',coin:195,version:[65],dec:6},
 BNB:{name:'BNB Smart Chain',id:'binancecoin',coin:60,evm:true,dec:18,rpc:['bsc-rpc.publicnode.com','bsc-dataseed.bnbchain.org'],scan:'bsc.blockscout.com'},
 LTC:{name:'Litecoin',id:'litecoin',coin:2,version:[48,50,5],hrp:'ltc',dec:8},
 POL:{name:'Polygon',id:'polygon-ecosystem-token',coin:60,evm:true,dec:18,rpc:['polygon-bor-rpc.publicnode.com','polygon.drpc.org'],scan:'polygon.blockscout.com'},
 DOGE:{name:'Dogecoin',id:'dogecoin',coin:3,version:[30,22],dec:8}
}
export const symbols=Object.keys(networks)
export function checksum(hex){
 let a=hex.toLowerCase(), h=bytesToHex(keccak_256(utf8ToBytes(a)))
 return '0x'+[...a].map((c,i)=>parseInt(h[i],16)>7?c.toUpperCase():c).join('')
}
export function valid(k,a){
 if(!symbols.includes(k)||typeof a!=='string'||a.length>90||a.length<14||!/^[a-zA-Z0-9]+$/.test(a))return false
 try{
 let n=networks[k]
 if(n.evm)return /^0x[\da-fA-F]{40}$/.test(a)&&(!/[A-F]/.test(a)||!/[a-f]/.test(a)||checksum(a.slice(2))===a)
 if(k==='SOL')return a.length<=44&&base58.decode(a).length===32
 if(n.hrp&&a.toLowerCase().startsWith(n.hrp+'1')){
 let d=bech32.decodeUnsafe(a),m=!d
 if(!d)d=bech32m.decode(a)
 let [v,...w]=d.words,l=bech32.fromWords(w).length
 return d.prefix===n.hrp&&(m?v>0&&v<=16&&l>=2&&l<=40:v===0&&(l===20||l===32))
 }
 let b=b58.decode(a);return b.length===21&&n.version.includes(b[0])
 }catch{return false}
}
