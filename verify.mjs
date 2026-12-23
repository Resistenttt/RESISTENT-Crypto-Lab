import assert from 'node:assert/strict'
import fs from 'node:fs'
import {check,first,slip10,create} from './wallet.mjs'
import {networks,valid,checksum,symbols} from './registry.mjs'
import {client,decimal} from './network.mjs'
import {wordlist} from '@scure/bip39/wordlists/english.js'
import {entropyToMnemonic,mnemonicToSeedSync,mnemonicToEntropy} from '@scure/bip39'
import {HDKey} from '@scure/bip32'
const vectors=JSON.parse(fs.readFileSync('tests.json'))
assert.equal(vectors.length,24)
for(let [entropy,phrase,seed] of vectors){
 assert.equal(entropyToMnemonic(Buffer.from(entropy,'hex'),wordlist),phrase)
 assert(check(phrase));assert.equal(Buffer.from(mnemonicToSeedSync(phrase,'TREZOR')).toString('hex'),seed)
}
console.log('24 BIP39 English entropy + seed vectors OK')
assert(!check('abandon '.repeat(11)+'abandon'))
let bytes=Buffer.from('000102030405060708090a0b0c0d0e0f','hex')
assert.equal(HDKey.fromMasterSeed(bytes).publicExtendedKey,'xpub661MyMwAqRbcFtXgS5sYJABqqG9YLmC4Q1Rdap9gSE8NqtwybGhePY2gZ29ESFjqJoCu1Rupje8YtGqsefD265TMg7usUDFdp6W1EGMcet8')
assert.equal(Buffer.from(slip10(bytes,[0])).toString('hex'),'68e0fe46dfb67e368c75379acec591dad19df3cde26e63b93a8e704f1dade7a38b59aa11380b624e81507a27fedda59fea6d0b779a778918a2fd3590e16e9c69')
const seed=mnemonicToSeedSync(vectors[0][1])
assert.equal(first(seed,'BTC',84).address,'bc1qcr8te4kr609gcawutmrza0j4xv80jy8z306fyu')
assert.equal(first(seed,'BTC',44).address,'1LqBGSKuX5yYUonjxT5qGfpUsXKYYWeabA')
assert.equal(first(seed,'ETH',44).address,'0x9858EfFD232B4033E47d90003D41EC34EcaEda94')
let btc=networks.BTC
networks.BTC={...btc,coin:1,version:[111,196]}
assert.equal(first(seed,'BTC',49).address,'2Mww8dCYPUpKHofjgcXcBCEGmniw9CoaiD2')
networks.BTC=btc
assert.equal(checksum('52908400098527886e0f7030069857d2e4169ee7'),'0x52908400098527886E0F7030069857D2E4169EE7')
console.log('BIP32, 44, 49 testnet, 84, SLIP10, EIP55 OK')
for(let k of symbols){
 for(let n of [12,15,18,21,24]){
  let x=create(k,n,44)
  assert.equal(mnemonicToEntropy(x.phrase,wordlist).length,n/3*4)
  assert(valid(k,x.address));assert(!valid(k,x.phrase));assert(!valid(k,'9'.repeat(64)))
 }
}
assert(!valid('ETH','0x9858EffD232B4033E47d90003D41EC34EcaEda94'))
assert(!valid('BTC','bc1qcr8te4kr609gcawutmrza0j4xv80jy8z306fyv'))
assert.equal(decimal('123456789012345678901',18),'123.456789012345678901')
let mode=0
let http=client(async()=>{if(mode===0)throw Error('offline');return new Response(mode===1?'not json':mode===2?'{"error":"fail"}':'{"value":10000000000000000001}')})
for(;mode<3;mode++)await assert.rejects(http('https://'+mode+'.invalid/'))
assert.equal((await http('https://ok.invalid/')).value,'10000000000000000001')
console.log('40 generation cases, validation, exact amount, injected offline, malformed, error, recovery OK')
