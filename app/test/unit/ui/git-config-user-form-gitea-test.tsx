import assert from 'node:assert/strict'
import { createServer } from 'node:http'
import { AddressInfo } from 'node:net'
import { describe, it } from 'node:test'
import * as React from 'react'
import { Account } from '../../../src/models/account'
import { TokenStore } from '../../../src/lib/stores/token-store'
import { GitConfigUserForm } from '../../../src/ui/lib/git-config-user-form'
import { render, screen, waitFor } from '../../helpers/ui/render'

describe('Git author emails with both services', () => {
  it('offers the existing Gitea account email alongside GitHub', async t => {
    const server = createServer((_request, response) => {
      response.setHeader('Content-Type', 'application/json')
      response.end(JSON.stringify({ email: 'alice@company.test' }))
    })
    await new Promise<void>(resolve => server.listen(0, '127.0.0.1', resolve))
    t.after(() => server.close())
    const address = server.address() as AddressInfo
    const url = `http://127.0.0.1:${address.port}`
    const previous = localStorage.getItem('giteam/gitea/accounts')
    localStorage.setItem(
      'giteam/gitea/accounts',
      JSON.stringify([{ server: url, login: 'alice', name: 'Alice' }])
    )
    t.after(() => {
      if (previous === null) {
        localStorage.removeItem('giteam/gitea/accounts')
      } else {
        localStorage.setItem('giteam/gitea/accounts', previous)
      }
    })
    t.mock.method(TokenStore, 'getItem', async () => 'password')
    const github = new Account(
      'octocat',
      'https://api.github.com',
      'token',
      [],
      '',
      1,
      'Octocat'
    )

    render(
      <GitConfigUserForm
        name="Alice"
        email="alice@company.test"
        accounts={[github]}
        includeGiteaAccounts={true}
        isLoadingGitConfig={false}
        onNameChanged={() => {}}
        onEmailChanged={() => {}}
      />
    )

    await waitFor(() =>
      assert.ok(
        screen.getByRole('option', {
          name: `alice@company.test (Gitea ${url})`,
        })
      )
    )
    assert.ok(screen.getByRole('option', { name: /GitHub\.com/ }))
  })
})
