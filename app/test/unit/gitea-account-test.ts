import assert from 'node:assert/strict'
import { describe, it } from 'node:test'
import {
  getGiteaAccounts,
  normalizeGiteaServer,
  signInToGitea,
  signOutGiteaAccount,
} from '../../src/lib/gitea-account'
import { getGenericPassword } from '../../src/lib/generic-git-auth'
import { findGenericTrampolineAccount } from '../../src/lib/trampoline/find-account'
import { TokenStore } from '../../src/lib/stores/token-store'

describe('Gitea account', () => {
  it('only accepts a server origin', () => {
    assert.equal(
      normalizeGiteaServer('http://10.216.159.44:8008/'),
      'http://10.216.159.44:8008'
    )
    assert.throws(() => normalizeGiteaServer('file:///etc/passwd'))
    assert.throws(() => normalizeGiteaServer('https://example.com/other'))
    assert.throws(() => normalizeGiteaServer('http://user:pass@example.com'))
  })

  it('keeps Gitea credentials scoped to the matching server', async t => {
    localStorage.clear()
    const passwords = new Map<string, string>()
    t.mock.method(
      TokenStore,
      'setItem',
      async (key: string, login: string, password: string) => {
        passwords.set(`${key}/${login}`, password)
      }
    )
    t.mock.method(
      TokenStore,
      'getItem',
      async (key: string, login: string) =>
        passwords.get(`${key}/${login}`) ?? null
    )
    t.mock.method(
      TokenStore,
      'deleteItem',
      async (key: string, login: string) => passwords.delete(`${key}/${login}`)
    )
    const fetchMock = t.mock.method(globalThis, 'fetch', async () =>
      Response.json({ login: 'alice', full_name: 'Alice' })
    )

    const account = await signInToGitea(
      'http://10.216.159.44:8008',
      'alice',
      'secret',
      ''
    )
    assert.equal(account.login, 'alice')
    assert.equal(getGiteaAccounts().length, 1)
    assert.equal(
      fetchMock.mock.calls[0].arguments[0],
      'http://10.216.159.44:8008/api/v1/user'
    )
    assert.equal(
      await getGenericPassword('http://10.216.159.44:8008/', 'alice'),
      'secret'
    )
    assert.deepEqual(
      await findGenericTrampolineAccount(
        'gitea-test',
        'http://10.216.159.44:8008/alice/project.git'
      ),
      {
        endpoint: 'http://10.216.159.44:8008/alice/project.git',
        login: 'alice',
        token: 'secret',
      }
    )
    assert.equal(
      await findGenericTrampolineAccount(
        'gitea-test',
        'http://other.example.com/alice/project.git'
      ),
      undefined
    )

    await signOutGiteaAccount(account)
    assert.equal(getGiteaAccounts().length, 0)
    assert.equal(
      await getGenericPassword('http://10.216.159.44:8008/', 'alice'),
      null
    )
    localStorage.clear()
  })

  it('does not save failed sign-ins', async t => {
    localStorage.clear()
    t.mock.method(
      globalThis,
      'fetch',
      async () => new Response('', { status: 403 })
    )
    await assert.rejects(() =>
      signInToGitea('https://gitea.test', 'alice', 'bad', '')
    )
    assert.deepEqual(getGiteaAccounts(), [])
  })
})
