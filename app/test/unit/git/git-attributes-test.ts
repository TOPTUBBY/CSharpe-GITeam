import { describe, it } from 'node:test'
import assert from 'node:assert'
import { readFile, writeFile } from 'fs/promises'
import * as Path from 'path'
import { exec } from 'dugite'

import { setupEmptyRepository } from '../../helpers/repositories'
import { writeGitAttributes } from '../../../src/ui/add-repository/git-attributes'

describe('git/git-attributes', () => {
  describe('writeGitAttributes', () => {
    it('initializes a .gitattributes file', async t => {
      const repo = await setupEmptyRepository(t)
      await writeGitAttributes(repo.path)
      const expectedPath = Path.join(repo.path, '.gitattributes')
      const contents = await readFile(expectedPath, 'utf8')
      assert(contents.includes('* -text'))
      assert(!contents.includes('text=auto'))
    })

    it('keeps LF and CRLF file bytes when files are added', async t => {
      const repo = await setupEmptyRepository(t)
      await writeGitAttributes(repo.path)

      for (const [name, contents] of [
        ['lf.txt', 'first\nsecond\n'],
        ['crlf.txt', 'first\r\nsecond\r\n'],
      ]) {
        await writeFile(Path.join(repo.path, name), contents)
        const result = await exec(
          ['-c', 'core.autocrlf=true', 'add', '--', name],
          repo.path
        )
        assert.equal(result.exitCode, 0)
        const staged = await exec(['show', `:${name}`], repo.path)
        assert.equal(staged.stdout, contents)
      }
    })

    it('normalizes CRLF text to LF when LF mode is selected', async t => {
      const repo = await setupEmptyRepository(t)
      await writeGitAttributes(repo.path, 'lf')
      const attributes = await readFile(
        Path.join(repo.path, '.gitattributes'),
        'utf8'
      )
      assert(attributes.includes('* text=auto eol=lf'))

      const name = 'crlf.txt'
      await writeFile(Path.join(repo.path, name), 'first\r\nsecond\r\n')
      const result = await exec(['add', '--', name], repo.path)
      assert.equal(result.exitCode, 0)
      const staged = await exec(['show', `:${name}`], repo.path)
      assert.equal(staged.stdout, 'first\nsecond\n')
    })
  })
})
