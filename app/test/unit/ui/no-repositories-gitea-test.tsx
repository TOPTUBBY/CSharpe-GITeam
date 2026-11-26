import assert from 'node:assert/strict'
import { createServer } from 'node:http'
import { AddressInfo } from 'node:net'
import { describe, it } from 'node:test'
import * as React from 'react'
import { NoRepositoriesView } from '../../../src/ui/no-repositories/no-repositories-view'
import { TokenStore } from '../../../src/lib/stores/token-store'
import { Account } from '../../../src/models/account'
import { createMockAPIRepository } from '../../helpers/mock-api'
import { fireEvent, render, screen, waitFor } from '../../helpers/ui/render'

describe('No repositories view with Gitea account', () => {
  it('shows Gitea repositories and opens the selected clone URL', async t => {
    const server = createServer((request, response) => {
      response.setHeader('Content-Type', 'application/json')
      if (request.url === '/api/v1/user') {
        response.end(JSON.stringify({ id: 7, login: 'alice' }))
      } else {
        response.end(
          JSON.stringify({
            data: [
              {
                full_name: 'team/project',
                clone_url: 'http://gitea.local/team/project.git',
              },
            ],
          })
        )
      }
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
    const onClone = t.mock.fn()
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
      <NoRepositoriesView
        accounts={[github]}
        onCreate={() => {}}
        onClone={onClone}
        onAdd={() => {}}
        onCreateTutorialRepository={() => {}}
        onResumeTutorialRepository={() => {}}
        tutorialPaused={false}
        apiRepositories={
          new Map([
            [
              github,
              {
                repositories: [
                  createMockAPIRepository({ name: 'github-project' }),
                ],
                loading: false,
              },
            ],
          ])
        }
        onRefreshRepositories={() => {}}
      />
    )

    assert.ok(screen.getByRole('heading', { name: 'Gitea' }))
    assert.ok(screen.getByRole('heading', { name: 'GitHub' }))
    const refresh = screen.getByRole('button', {
      name: 'Refresh Gitea repositories',
    })
    assert.ok(refresh.querySelector('svg'))
    const repository = await waitFor(() =>
      screen.getByRole('option', { name: 'team/project' })
    )
    fireEvent.click(repository)
    const clone = screen.getByRole('button', { name: 'Clone team/project' })
    assert.equal(clone.getAttribute('type'), 'submit')
    fireEvent.click(clone)
    assert.equal(onClone.mock.calls[0].arguments[0], `${url}/team/project.git`)
  })
})
