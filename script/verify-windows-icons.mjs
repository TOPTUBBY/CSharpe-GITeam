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
  'dist/GITeam-win32-x64/Squirrel.exe',
  'dist/GITeamSetup-x64.exe',
]) {
  const exe = NtExecutable.from(readFileSync(path))
  const resources = NtExecutableResource.from(exe)
  const groups = Resource.IconGroupEntry.fromEntries(resources.entries)
  assert.ok(groups.length > 0, `${path} has no icon group`)
  for (const group of groups) {
    const actual = group
      .getIconItemsFromEntries(resources.entries)
      .map(icon => hash(icon.generate()))
    const matches =
      actual.length === expected.size &&
      actual.every(item => expected.has(item))
    assert.ok(
      matches,
      `${path} icon group ${group.id} (${group.lang}) is not GITeam`
    )
  }
  process.stdout.write(
    `Verified all ${groups.length} GITeam icon groups in ${path}\n`
  )
}
