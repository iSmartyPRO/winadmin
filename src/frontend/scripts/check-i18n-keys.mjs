import fs from 'node:fs'
import path from 'node:path'
import { fileURLToPath } from 'node:url'

const root = path.join(path.dirname(fileURLToPath(import.meta.url)), '..', 'src', 'i18n', 'locales')
const langs = ['en', 'ru']
const namespaces = ['common', 'pages', 'logs']

function flatten(obj, prefix = '') {
  const out = []
  for (const [k, v] of Object.entries(obj)) {
    const key = prefix ? `${prefix}.${k}` : k
    if (v && typeof v === 'object') out.push(...flatten(v, key))
    else out.push(key)
  }
  return out.sort()
}

function load(lang, ns) {
  const p = path.join(root, lang, `${ns}.json`)
  if (!fs.existsSync(p)) throw new Error(`Missing locale file: ${p}`)
  return JSON.parse(fs.readFileSync(p, 'utf8'))
}

let failed = false
for (const ns of namespaces) {
  const enKeys = flatten(load('en', ns))
  const ruKeys = flatten(load('ru', ns))
  const missingInRu = enKeys.filter((k) => !ruKeys.includes(k))
  const missingInEn = ruKeys.filter((k) => !enKeys.includes(k))
  if (missingInRu.length || missingInEn.length) {
    failed = true
    console.error(`Namespace "${ns}" key mismatch:`)
    if (missingInRu.length) console.error('  missing in ru:', missingInRu.join(', '))
    if (missingInEn.length) console.error('  missing in en:', missingInEn.join(', '))
  }
}
if (failed) process.exit(1)
console.log('i18n key parity OK')
