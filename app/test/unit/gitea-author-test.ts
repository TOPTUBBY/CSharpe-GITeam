import assert from 'node:assert/strict'
import { createServer } from 'node:http'
import { AddressInfo } from 'node:net'
import { mkdtemp, rm } from 'node:fs/promises'
import { tmpdir } from 'node:os'
import { join } from 'node:path'
import { describe, it } from 'node:test'
import { syncGiteaAuthorIfNeeded } from '../../src/lib/gitea-author'
import {
  getGlobalConfigValue,
  setGlobalConfigValue,
} from '../../src/lib/git/config'
import { TokenStore } from '../../src/lib/stores/token-store'

describe('Gitea Git author', () => {
  it('updates the global author when the Gitea login changes', async t => {
    const home = await mkdtemp(join(tmpdir(), 'giteam-author-'))
    t.after(() => rm(home, { recursive: true, force: true }))
    const env = { HOME: home }
    const server = createServer((request, response) => {
      const authorization = request.headers.authorization ?? ''
      const login = Buffer.from(authorization.slice('Basic '.length), 'base64')
        .toString('utf8')
        .split(':')[0]
      response.setHeader('Content-Type', 'application/json')
      response.end(JSON.stringify({ email: `${login}@company.test` }))
    })
    await new Promise<void>(resolve => server.listen(0, '127.0.0.1', resolve))
    t.after(() => server.close())
    const address = server.address() as AddressInfo
    const url = `http://127.0.0.1:${address.port}`
    t.mock.method(TokenStore, 'getItem', async () => 'password')
    const key = 'giteam/gitea/author-account'
    const previous = localStorage.getItem(key)
    localStorage.removeItem(key)
    t.after(() => {
      if (previous === null) {
        localStorage.removeItem(key)
      } else {
        localStorage.setItem(key, previous)
      }
    })

    const alice = { server: url, login: 'alice', name: 'Alice' }
    const admin = { server: url, login: 'admin', name: 'admin' }
    assert.equal(await syncGiteaAuthorIfNeeded(alice, env), true)
    assert.equal(await getGlobalConfigValue('user.name', env), 'Alice')
    assert.equal(
      await getGlobalConfigValue('user.email', env),
      'alice@company.test'
    )

    await setGlobalConfigValue('user.name', 'Custom', env)
    assert.equal(await syncGiteaAuthorIfNeeded(alice, env), false)
    assert.equal(await getGlobalConfigValue('user.name', env), 'Custom')

    assert.equal(await syncGiteaAuthorIfNeeded(admin, env), true)
    assert.equal(await getGlobalConfigValue('user.name', env), 'admin')
    assert.equal(
      await getGlobalConfigValue('user.email', env),
      'admin@company.test'
    )
  })
})
