import assert from 'node:assert/strict'
import { describe, it } from 'node:test'
import {
  createServer,
  IncomingMessage,
  Server,
  ServerResponse,
} from 'node:http'
import { AddressInfo } from 'node:net'
import {
  createGiteaRepository,
  getGiteaAvatarForAuthor,
  getGiteaAuthorEmail,
  getGiteaAccounts,
  isInsecureGiteaServer,
  listGiteaOrganizations,
  listGiteaRepositories,
  normalizeGiteaServer,
  signInToGitea,
  signOutGiteaAccount,
} from '../../src/lib/gitea-account'
import { getGenericPassword } from '../../src/lib/generic-git-auth'
import { findGenericTrampolineAccount } from '../../src/lib/trampoline/find-account'
import { TokenStore } from '../../src/lib/stores/token-store'

async function startServer(
  handler: (request: IncomingMessage, response: ServerResponse) => void
): Promise<{ server: Server; url: string }> {
  const server = createServer(handler)
  await new Promise<void>(resolve => server.listen(0, '127.0.0.1', resolve))
  const address = server.address() as AddressInfo
  return { server, url: `http://127.0.0.1:${address.port}` }
}

describe('Gitea account', () => {
  it('only accepts a server origin', () => {
    assert.equal(
      normalizeGiteaServer('http://10.216.159.44:8008/'),
      'http://10.216.159.44:8008'
    )
    assert.equal(
      normalizeGiteaServer('https://gitea.example.test:30008/'),
      'https://gitea.example.test:30008'
    )
    assert.throws(() => normalizeGiteaServer('file:///etc/passwd'))
    assert.throws(() => normalizeGiteaServer('https://example.com/other'))
    assert.throws(() => normalizeGiteaServer('http://user:pass@example.com'))
  })

  it('detects HTTP servers regardless of case or surrounding whitespace', () => {
    assert.equal(isInsecureGiteaServer('http://gitea.example'), true)
    assert.equal(isInsecureGiteaServer('  HTTP://gitea.example  '), true)
    assert.equal(isInsecureGiteaServer('https://gitea.example'), false)
    assert.equal(isInsecureGiteaServer('not a URL'), false)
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
    const requests: Array<{ path: string; authorization: string }> = []
    const { server, url } = await startServer((request, response) => {
      requests.push({
        path: request.url ?? '',
        authorization: request.headers.authorization ?? '',
      })
      response.setHeader('Content-Type', 'application/json')
      response.end(JSON.stringify({ login: 'alice', full_name: 'Alice' }))
    })
    t.after(() => server.close())

    const account = await signInToGitea(url, 'alice', 'secret', '')
    assert.equal(account.login, 'alice')
    assert.equal(getGiteaAccounts().length, 1)
    assert.deepEqual(requests, [
      {
        path: '/api/v1/user',
        authorization: `Basic ${Buffer.from('alice:secret').toString(
          'base64'
        )}`,
      },
    ])
    assert.equal(await getGenericPassword(`${url}/`, 'alice'), 'secret')
    assert.deepEqual(
      await findGenericTrampolineAccount(
        'gitea-test',
        `${url}/alice/project.git`
      ),
      {
        endpoint: `${url}/alice/project.git`,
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
    assert.equal(await getGenericPassword(`${url}/`, 'alice'), null)
    localStorage.clear()
  })

  it('does not save failed sign-ins', async t => {
    localStorage.clear()
    const { server, url } = await startServer((_request, response) => {
      response.statusCode = 403
      response.end()
    })
    t.after(() => server.close())
    await assert.rejects(() => signInToGitea(url, 'alice', 'bad', ''))
    assert.deepEqual(getGiteaAccounts(), [])
  })

  it('lists accessible repositories with the saved Gitea token', async t => {
    const authorizations: string[] = []
    const { server, url } = await startServer((request, response) => {
      const authorization = request.headers.authorization ?? ''
      authorizations.push(authorization)
      if (authorization !== 'token my-token') {
        response.statusCode = 401
        response.end()
        return
      }
      response.setHeader('Content-Type', 'application/json')
      if (request.url === '/api/v1/user') {
        response.end(JSON.stringify({ id: 7, login: 'alice' }))
      } else if (request.url?.startsWith('/api/v1/repos/search?')) {
        response.end(
          JSON.stringify({
            data: [
              {
                full_name: 'team/project',
                clone_url: 'http://old-host/team/project.git',
                default_branch: 'main',
              },
            ],
          })
        )
      } else {
        response.statusCode = 404
        response.end()
      }
    })
    t.after(() => server.close())
    t.mock.method(TokenStore, 'getItem', async () => 'my-token')

    const repositories = await listGiteaRepositories({
      server: url,
      login: 'alice',
      name: 'Alice',
    })
    assert.deepEqual(repositories, [
      {
        fullName: 'team/project',
        cloneURL: `${url}/team/project.git`,
        defaultBranch: 'main',
      },
    ])
    assert.equal(authorizations.length, 4)
    assert.equal(authorizations[1], 'token my-token')
    assert.equal(authorizations[3], 'token my-token')
  })

  it('reads an existing Gitea account email for Git author selection', async t => {
    const { server, url } = await startServer((request, response) => {
      assert.equal(request.url, '/api/v1/user')
      response.setHeader('Content-Type', 'application/json')
      response.end(
        JSON.stringify({ login: 'alice', email: 'alice@company.test' })
      )
    })
    t.after(() => server.close())
    t.mock.method(TokenStore, 'getItem', async () => 'password')

    assert.equal(
      await getGiteaAuthorEmail({ server: url, login: 'alice', name: 'Alice' }),
      'alice@company.test'
    )
  })

  it('uses the signed-in Gitea avatar only for its matching commit email', async t => {
    const { server, url } = await startServer((request, response) => {
      assert.equal(request.url, '/api/v1/user')
      response.setHeader('Content-Type', 'application/json')
      response.end(
        JSON.stringify({
          login: 'alice',
          email: 'Alice@company.test',
          avatar_url: `${url}/avatars/alice.png`,
        })
      )
    })
    t.after(() => server.close())
    t.mock.method(TokenStore, 'getItem', async () => 'password')
    const account = { server: url, login: 'alice', name: 'Alice' }

    assert.equal(
      await getGiteaAvatarForAuthor(account, 'alice@COMPANY.test'),
      `${url}/avatars/alice.png`
    )
    assert.equal(
      await getGiteaAvatarForAuthor(account, 'another@company.test'),
      null
    )
  })

  it('rejects avatar URLs outside the signed-in Gitea server', async t => {
    const { server, url } = await startServer((_request, response) => {
      response.setHeader('Content-Type', 'application/json')
      response.end(
        JSON.stringify({
          login: 'alice',
          email: 'alice@company.test',
          avatar_url: 'https://external.example/avatars/alice.png',
        })
      )
    })
    t.after(() => server.close())
    t.mock.method(TokenStore, 'getItem', async () => 'password')

    assert.equal(
      await getGiteaAvatarForAuthor(
        { server: url, login: 'alice', name: 'Alice' },
        'alice@company.test'
      ),
      null
    )
  })

  it('creates a personal repository with the saved Gitea token', async t => {
    const requests: Array<{ method: string; path: string; body: string }> = []
    const { server, url } = await startServer((request, response) => {
      if (request.headers.authorization !== 'token my-token') {
        response.statusCode = 401
        response.end()
        return
      }
      const chunks: Buffer[] = []
      request.on('data', (chunk: Buffer) => chunks.push(chunk))
      request.on('end', () => {
        requests.push({
          method: request.method ?? '',
          path: request.url ?? '',
          body: Buffer.concat(chunks).toString('utf8'),
        })
        response.statusCode = 201
        response.setHeader('Content-Type', 'application/json')
        response.end(
          JSON.stringify({ clone_url: 'http://old-host/alice/project.git' })
        )
      })
    })
    t.after(() => server.close())
    t.mock.method(TokenStore, 'getItem', async () => 'my-token')

    const cloneURL = await createGiteaRepository(
      { server: url, login: 'alice', name: 'Alice' },
      'project',
      'A test repository',
      true
    )
    assert.equal(cloneURL, `${url}/alice/project.git`)
    assert.deepEqual(requests, [
      {
        method: 'POST',
        path: '/api/v1/user/repos',
        body: JSON.stringify({
          name: 'project',
          description: 'A test repository',
          private: true,
        }),
      },
    ])
  })

  it('rejects unsafe repository and organization identifiers before a request', async t => {
    let requestCount = 0
    const { server, url } = await startServer((_request, response) => {
      requestCount++
      response.statusCode = 201
      response.end(
        JSON.stringify({ clone_url: 'http://old-host/alice/project.git' })
      )
    })
    t.after(() => server.close())
    t.mock.method(TokenStore, 'getItem', async () => 'my-token')
    const account = { server: url, login: 'alice', name: 'Alice' }

    await assert.rejects(
      createGiteaRepository(account, '--upload-pack=malicious', '', true),
      /repository name/i
    )
    await assert.rejects(
      createGiteaRepository(account, '../project', '', true),
      /repository name/i
    )
    await assert.rejects(
      createGiteaRepository(account, 'project', '', true, '../admin'),
      /organization/i
    )
    assert.equal(requestCount, 0)
  })

  it('rejects an unsafe clone URL returned by Gitea', async t => {
    const { server, url } = await startServer((_request, response) => {
      response.statusCode = 201
      response.end(
        JSON.stringify({ clone_url: 'https://user:password@old-host/repo.git' })
      )
    })
    t.after(() => server.close())
    t.mock.method(TokenStore, 'getItem', async () => 'my-token')

    await assert.rejects(
      createGiteaRepository(
        { server: url, login: 'alice', name: 'Alice' },
        'project',
        '',
        true
      ),
      /invalid clone URL/i
    )
  })

  it('lists organizations and publishes to the selected one', async t => {
    const paths: string[] = []
    const { server, url } = await startServer((request, response) => {
      paths.push(request.url ?? '')
      response.setHeader('Content-Type', 'application/json')
      if (request.url?.startsWith('/api/v1/user/orgs?')) {
        response.end(
          JSON.stringify([
            { username: 'team-b', full_name: 'Team B' },
            { username: 'team-a', full_name: 'Team A' },
          ])
        )
      } else {
        response.statusCode = 201
        response.end(
          JSON.stringify({ clone_url: 'http://old-host/team-b/project.git' })
        )
      }
    })
    t.after(() => server.close())
    t.mock.method(TokenStore, 'getItem', async () => 'my-token')
    const account = { server: url, login: 'alice', name: 'Alice' }

    assert.deepEqual(await listGiteaOrganizations(account), [
      { login: 'team-a', name: 'Team A' },
      { login: 'team-b', name: 'Team B' },
    ])
    assert.equal(
      await createGiteaRepository(account, 'project', '', true, 'team-b'),
      `${url}/team-b/project.git`
    )
    assert.deepEqual(paths, [
      '/api/v1/user/orgs?limit=50&page=1',
      '/api/v1/orgs/team-b/repos',
    ])
  })
})
