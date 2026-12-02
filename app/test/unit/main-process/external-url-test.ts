import assert from 'node:assert/strict'
import { describe, it } from 'node:test'
import { isAllowedExternalURL } from '../../../src/main-process/external-url'

describe('external URL policy', () => {
  it('allows HTTP and HTTPS browser URLs', () => {
    assert.equal(isAllowedExternalURL('https://gitea.example/repository'), true)
    assert.equal(isAllowedExternalURL('http://10.216.159.44:8008/'), true)
  })

  it('rejects operating-system protocols and embedded credentials', () => {
    assert.equal(isAllowedExternalURL('file:///C:/Windows/System32'), false)
    assert.equal(isAllowedExternalURL('javascript:alert(1)'), false)
    assert.equal(isAllowedExternalURL('custom-protocol:payload'), false)
    assert.equal(
      isAllowedExternalURL('https://user:password@gitea.example/'),
      false
    )
    assert.equal(isAllowedExternalURL('not a URL'), false)
  })
})
