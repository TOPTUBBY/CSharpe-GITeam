import assert from 'node:assert/strict'
import { describe, it } from 'node:test'
import {
  getCloneAutoCRLFMode,
  setCloneAutoCRLFMode,
  setRepositoryAutoCRLFMode,
} from '../../../src/lib/git/line-endings'
import { getConfigValue } from '../../../src/lib/git/config'
import { setupEmptyRepository } from '../../helpers/repositories'

describe('clone line endings preference', () => {
  it('preserves committed bytes by default', () => {
    localStorage.clear()
    assert.equal(getCloneAutoCRLFMode(), 'false')
  })

  it('remembers a user-selected conversion mode', () => {
    localStorage.clear()
    setCloneAutoCRLFMode('true')
    assert.equal(getCloneAutoCRLFMode(), 'true')
    setCloneAutoCRLFMode('input')
    assert.equal(getCloneAutoCRLFMode(), 'input')
    localStorage.clear()
  })

  it('does not trust an unknown saved conversion mode', () => {
    localStorage.setItem('giteam/clone-autocrlf', 'unexpected')
    assert.equal(getCloneAutoCRLFMode(), 'false')
    localStorage.clear()
  })

  it('changes only the selected repository and can return to inherited settings', async t => {
    const repository = await setupEmptyRepository(t)
    assert.equal(await getConfigValue(repository, 'core.autocrlf', true), null)

    await setRepositoryAutoCRLFMode(repository, 'false')
    assert.equal(
      await getConfigValue(repository, 'core.autocrlf', true),
      'false'
    )

    await setRepositoryAutoCRLFMode(repository, 'true')
    assert.equal(
      await getConfigValue(repository, 'core.autocrlf', true),
      'true'
    )

    await setRepositoryAutoCRLFMode(repository, 'inherit')
    assert.equal(await getConfigValue(repository, 'core.autocrlf', true), null)
  })
})
