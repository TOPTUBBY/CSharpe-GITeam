import assert from 'node:assert/strict'
import { describe, it } from 'node:test'
import { sanitizeLogMessage } from '../../src/lib/logging/sanitize-log-message'

describe('sanitizeLogMessage', () => {
  it('redacts credentials embedded in URLs without hiding the destination', () => {
    assert.equal(
      sanitizeLogMessage(
        'fetch failed for https://alice:super-secret@gitea.example/team/repo.git'
      ),
      'fetch failed for https://[REDACTED]@gitea.example/team/repo.git'
    )
  })

  it('redacts authorization headers and common secret fields', () => {
    const message = [
      'Authorization: Bearer abc.def.ghi',
      'authorization=token top-secret',
      'password="open-sesame"',
      'access_token=secret-token',
      'client_secret: secret-value',
    ].join('\n')

    const sanitized = sanitizeLogMessage(message)
    assert.equal(sanitized.includes('abc.def.ghi'), false)
    assert.equal(sanitized.includes('top-secret'), false)
    assert.equal(sanitized.includes('open-sesame'), false)
    assert.equal(sanitized.includes('secret-token'), false)
    assert.equal(sanitized.includes('secret-value'), false)
    assert.equal((sanitized.match(/\[REDACTED\]/g) ?? []).length, 5)
  })

  it('keeps non-secret diagnostics readable', () => {
    assert.equal(
      sanitizeLogMessage(
        'Gitea token expired while cloning https://gitea.example/team/repo.git'
      ),
      'Gitea token expired while cloning https://gitea.example/team/repo.git'
    )
  })
})
