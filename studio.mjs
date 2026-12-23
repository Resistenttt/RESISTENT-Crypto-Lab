import {create} from './wallet.mjs'
const [k,count,mode]=process.argv.slice(2)
process.stdout.write(JSON.stringify(create(k,+count,+mode)))
