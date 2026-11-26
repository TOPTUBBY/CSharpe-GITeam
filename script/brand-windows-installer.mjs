import assert from 'node:assert/strict'
import { createHash } from 'node:crypto'
import { readFileSync, renameSync, writeFileSync } from 'node:fs'
import { Data, NtExecutable, NtExecutableResource, Resource } from 'resedit'

// Squirrel's Setup.exe template contains icon groups 107 and 108. Its
// --setupIcon option adds another group without removing these originals.
// Windows Explorer may display either original group, so brand the template
// before electron-winstaller copies it into the finished installer.
const path =
  process.argv[2] ?? 'node_modules/electron-winstaller/vendor/Setup.exe'
const source = Data.IconFile.from(
  readFileSync('app/static/logos/prod/icon-logo.ico')
)
const icons = source.icons.map(item => item.data)
const expected = new Set(
  icons.map(icon =>
    createHash('sha256').update(Buffer.from(icon.generate())).digest('hex')
  )
)
const exe = NtExecutable.from(readFileSync(path))
const resources = NtExecutableResource.from(exe)
const groups = Resource.IconGroupEntry.fromEntries(resources.entries)
assert.ok(groups.length > 0, `${path} has no installer icon groups`)

for (const group of groups) {
  Resource.IconGroupEntry.replaceIconsForResource(
    resources.entries,
    group.id,
    group.lang,
    icons
  )
}

for (const group of Resource.IconGroupEntry.fromEntries(resources.entries)) {
  const actual = group.getIconItemsFromEntries(resources.entries)
  assert.equal(actual.length, expected.size)
  for (const icon of actual) {
    const hash = createHash('sha256')
      .update(Buffer.from(icon.generate()))
      .digest('hex')
    assert.ok(expected.has(hash), `${path} retains an old installer icon`)
  }
}

resources.outputResource(exe)
const temporaryPath = `${path}.giteam`
writeFileSync(temporaryPath, Buffer.from(exe.generate()))
renameSync(temporaryPath, path)
process.stdout.write(`Branded ${groups.length} installer template icon groups\n`)
