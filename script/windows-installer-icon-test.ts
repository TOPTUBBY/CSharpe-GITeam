import assert from 'node:assert/strict'
import { describe, it } from 'node:test'
import { getWindowsInstallerIconUrl } from './windows-installer-icon'

describe('Windows installer icon URL', () => {
  it('uses the current repository and an immutable commit', () => {
    const commit = '3b98e1eb09dd710def93a9c57f5a7e0c32e36595'
    assert.equal(
      getWindowsInstallerIconUrl(commit),
      `https://raw.githubusercontent.com/TOPTUBBY/CSharpe-GITeam/${commit}/app/static/logos/prod/icon-logo.ico`
    )
  })

  it('rejects branch names and abbreviated commits', () => {
    assert.throws(() => getWindowsInstallerIconUrl('main'))
    assert.throws(() => getWindowsInstallerIconUrl('3b98e1e'))
  })
})
