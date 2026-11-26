import assert from 'node:assert/strict'
import { readFileSync } from 'node:fs'
import { createHash } from 'node:crypto'
import { Data, NtExecutable, NtExecutableResource, Resource } from 'resedit'

const source = Data.IconFile.from(
  readFileSync('app/static/logos/dev/icon-logo.ico')
)
const hash = data =>
  createHash('sha256').update(Buffer.from(data)).digest('hex')
const expected = new Set(source.icons.map(icon => hash(icon.data.generate())))
assert.ok(expected.size >= 7, 'GITeam icon is missing expected sizes')

for (const path of [
  'dist/GITeam-win32-x64/GITeam.exe',
  'dist/GITeamSetup-x64.exe',
]) {
  const exe = NtExecutable.from(readFileSync(path))
  const resources = NtExecutableResource.from(exe)
  const groups = Resource.IconGroupEntry.fromEntries(resources.entries)
  assert.ok(groups.length > 0, `${path} has no icon group`)
  const matches = groups.some(group => {
    const actual = group
      .getIconItemsFromEntries(resources.entries)
      .map(icon => hash(icon.generate()))
    return (
      actual.length === expected.size &&
      actual.every(item => expected.has(item))
    )
  })
  assert.ok(matches, `${path} does not contain the GITeam icon`)
  process.stdout.write(`Verified GITeam icon in ${path}\n`)
}
