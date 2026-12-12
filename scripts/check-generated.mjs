import { execFileSync } from 'node:child_process'

const generatedPaths = ['contract/openapi', 'frontend/src/api/generated']

let status

try {
  status = execFileSync('git', ['status', '--porcelain', '--', ...generatedPaths], {
    encoding: 'utf8',
  })
} catch (error) {
  console.error('Не удалось проверить сгенерированные артефакты через git.')
  console.error(error)
  process.exit(1)
}

if (status.trim() !== '') {
  console.error('Сгенерированные артефакты расходятся с контрактом:')
  console.error(status.trimEnd())
  console.error('Запустите `mise run generate` и закоммитьте изменения.')
  process.exit(1)
}

console.log('Сгенерированные артефакты совпадают с контрактом.')
