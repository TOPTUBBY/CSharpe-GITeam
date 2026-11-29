import assert from 'node:assert/strict'
import { describe, it } from 'node:test'
import { createGiteaHttpsAgent } from '../../src/lib/gitea-https-agent'

describe('Gitea HTTPS certificate trust', () => {
  it('uses Node defaults and Windows CAs without disabling verification', () => {
    const sources: string[] = []
    const agent = createGiteaHttpsAgent(true, source => {
      sources.push(source)
      return source === 'default'
        ? ['public root', 'shared root']
        : ['shared root', 'organization root']
    })

    assert.deepEqual(sources, ['default', 'system'])
    assert.deepEqual(agent?.options.ca, [
      'public root',
      'shared root',
      'organization root',
    ])
    assert.notEqual(agent?.options.rejectUnauthorized, false)
    agent?.destroy()
  })

  it('leaves non-Windows certificate trust unchanged', () => {
    const agent = createGiteaHttpsAgent(false, () => {
      throw new Error('CA store should not be read')
    })
    assert.equal(agent, undefined)
  })
})
