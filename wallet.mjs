import {networks,b58,checksum,valid} from './registry.mjs'
import {wordlist} from '@scure/bip39/wordlists/english.js'
import {generateMnemonic,validateMnemonic,mnemonicToSeedSync} from '@scure/bip39'
import {HDKey} from '@scure/bip32'
import {ed25519} from '@noble/curves/ed25519.js'
import {secp256k1} from '@noble/curves/secp256k1.js'
import {hmac} from '@noble/hashes/hmac.js'
import {sha256,sha512} from '@noble/hashes/sha2.js'
import {ripemd160} from '@noble/hashes/legacy.js'
import {keccak_256} from '@noble/hashes/sha3.js'
import {bytesToHex,utf8ToBytes,concatBytes} from '@noble/hashes/utils.js'
import {base58,bech32} from '@scure/base'
const hash160=b=>ripemd160(sha256(b))
export const check=s=>validateMnemonic(s,wordlist)
export function slip10(seed,path){
 let I=hmac(sha512,utf8ToBytes('ed25519 seed'),seed)
 for(const i of path){
 let msg=new Uint8Array(37);msg.set(I.subarray(0,32),1);new DataView(msg.buffer).setUint32(33,i+0x80000000)
 let next=hmac(sha512,I.subarray(32),msg);I.fill(0);msg.fill(0);I=next
 }
 return I
}
export function first(seed,k,purpose){
 const n=networks[k]
 let path="m/"+purpose+"'/"+n.coin+"'/0'/0/0",address
 if(k==='SOL'){
 path="m/44'/501'/0'/0'"
 let data=slip10(seed,[44,501,0,0]);try{address=base58.encode(ed25519.getPublicKey(data.subarray(0,32)))}finally{data.fill(0)}
 }else{
 const root=HDKey.fromMasterSeed(seed),leaf=root.derive(path)
 try{
 if(n.evm||k==='TRX'){
 const bytes=keccak_256(secp256k1.Point.fromBytes(leaf.publicKey).toBytes(false).slice(1)).slice(-20)
 address=n.evm?checksum(bytesToHex(bytes)):b58.encode(new Uint8Array([65,...bytes]))
 }else{
 const hash=hash160(leaf.publicKey)
 if(purpose===84)address=bech32.encode(n.hrp,[0,...bech32.toWords(hash)])
 else if(purpose===49)address=b58.encode(new Uint8Array([n.version[1],...hash160(new Uint8Array([0,20,...hash]))]))
 else address=b58.encode(new Uint8Array([n.version[0],...hash]))
 }
 }finally{root.wipePrivateData();leaf.wipePrivateData()}
 }
 if(!valid(k,address))throw Error('format')
 return {path,address}
}
export function create(k,count,purpose){
 if(![12,15,18,21,24].includes(count)||!(networks[k].hrp?[44,49,84]:[44]).includes(purpose))throw Error()
 const phrase=generateMnemonic(wordlist,count/3*32)
 if(!check(phrase))throw Error()
 const seed=mnemonicToSeedSync(phrase)
 try{return {phrase,...first(seed,k,purpose)}}finally{seed.fill(0)}
}
