import assert from 'node:assert/strict'
import { createServer } from 'node:http'
import { AddressInfo } from 'node:net'
import * as Path from 'node:path'
import { describe, it } from 'node:test'
import * as React from 'react'
import { CloneRepositoryTab } from '../../../src/models/clone-repository-tab'
import { CloneRepository } from '../../../src/ui/clone-repository/clone-repository'
import { TokenStore } from '../../../src/lib/stores/token-store'
import type { Dispatcher } from '../../../src/ui/dispatcher'
import { getDefaultDir, setDefaultDir } from '../../../src/ui/lib/default-dir'
import { createTempDirectory } from '../../helpers/temp'
import { fireEvent, render, screen, waitFor } from '../../helpers/ui/render'

describe('Clone Gitea repository', () => {
  it('lists Gitea repositories separately and clones the selected one', async t => {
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
                default_branch: 'main',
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

    const previousAccounts = localStorage.getItem('giteam/gitea/accounts')
    const previousDir = localStorage.getItem('last-clone-location')
    const previousGiteaDir = localStorage.getItem('last-gitea-clone-location')
    localStorage.setItem(
      'giteam/gitea/accounts',
      JSON.stringify([{ server: url, login: 'alice', name: 'Alice' }])
    )
    t.after(() => {
      if (previousAccounts === null) {
        localStorage.removeItem('giteam/gitea/accounts')
      } else {
        localStorage.setItem('giteam/gitea/accounts', previousAccounts)
      }
      if (previousDir === null) {
        localStorage.removeItem('last-clone-location')
      } else {
        localStorage.setItem('last-clone-location', previousDir)
      }
      if (previousGiteaDir === null) {
        localStorage.removeItem('last-gitea-clone-location')
      } else {
        localStorage.setItem('last-gitea-clone-location', previousGiteaDir)
      }
    })
    t.mock.method(TokenStore, 'getItem', async () => 'password')
    const electron = await import('electron')
    const previousSend = electron.ipcRenderer.send
    electron.ipcRenderer.send = () => {}
    t.after(() => {
      electron.ipcRenderer.send = previousSend
    })

    const githubDirectory = await createTempDirectory(t)
    const giteaDirectory = await createTempDirectory(t)
    setDefaultDir(githubDirectory)
    setDefaultDir(giteaDirectory, 'gitea')
    const clone = t.mock.fn<Dispatcher['clone']>()
    const dispatcher: Pick<Dispatcher, 'clone' | 'closeFoldout'> = {
      clone,
      closeFoldout: t.mock.fn<Dispatcher['closeFoldout']>(),
    }
    render(
      <CloneRepository
        dispatcher={dispatcher as Dispatcher}
        onDismissed={t.mock.fn()}
        accounts={[]}
        initialURL={null}
        selectedTab={CloneRepositoryTab.Gitea}
        selectedAccount={null}
        onTabSelected={t.mock.fn()}
        apiRepositories={new Map()}
        onRefreshRepositories={t.mock.fn()}
        isTopMost={true}
      />
    )

    const repository = await waitFor(() =>
      screen.getByRole('option', { name: 'team/project', hidden: true })
    )
    assert.ok(screen.getByText('Gitea', { exact: true }))
    assert.equal(screen.queryByText('GitHub', { exact: true }), null)
    fireEvent.click(repository)
    const pathInput = screen.getByRole('textbox', {
      name: /Local path/i,
      hidden: true,
    })
    assert.ok(pathInput instanceof HTMLInputElement)
    assert.ok(screen.getByText('Gitea local path'))
    await waitFor(() =>
      assert.equal(pathInput.value, Path.join(giteaDirectory, 'project'))
    )
    const cloneButton = screen.getByRole('button', {
      name: 'Clone',
      hidden: true,
    })
    await waitFor(() =>
      assert.equal(cloneButton.getAttribute('aria-disabled'), null)
    )
    fireEvent.click(cloneButton)
    await waitFor(() => assert.equal(clone.mock.callCount(), 1))
    assert.equal(clone.mock.calls[0].arguments[0], `${url}/team/project.git`)
    assert.equal(await getDefaultDir(), giteaDirectory)
    assert.equal(await getDefaultDir('gitea'), giteaDirectory)
  })
})
