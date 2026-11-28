import assert from 'node:assert/strict'
import { createServer } from 'node:http'
import { AddressInfo } from 'node:net'
import { describe, it, TestContext } from 'node:test'
import * as React from 'react'
import { TokenStore } from '../../../src/lib/stores/token-store'
import { Repository } from '../../../src/models/repository'
import type { Dispatcher } from '../../../src/ui/dispatcher'
import { Publish } from '../../../src/ui/publish-repository/publish'
import { fireEvent, render, screen, waitFor } from '../../helpers/ui/render'

async function setupGitea(t: TestContext, organizations: string[]) {
  const server = createServer((_request, response) => {
    response.setHeader('Content-Type', 'application/json')
    response.end(JSON.stringify(organizations.map(username => ({ username }))))
  })
  await new Promise<void>(resolve => server.listen(0, '127.0.0.1', resolve))
  const address = server.address() as AddressInfo
  const url = `http://127.0.0.1:${address.port}`
  t.after(() => server.close())
  t.mock.method(TokenStore, 'getItem', async () => 'my-token')
  const key = 'giteam/gitea/accounts'
  const previous = localStorage.getItem(key)
  localStorage.setItem(
    key,
    JSON.stringify([{ server: url, login: 'alice', name: 'Alice' }])
  )
  t.after(() => {
    if (previous === null) {
      localStorage.removeItem(key)
    } else {
      localStorage.setItem(key, previous)
    }
  })
  return url
}

async function renderPublish(
  t: TestContext,
  dispatcher: Partial<Dispatcher> = {}
) {
  const electron = await import('electron')
  const originalSend = electron.ipcRenderer.send
  electron.ipcRenderer.send = () => {}
  t.after(() => {
    electron.ipcRenderer.send = originalSend
  })
  return render(
    <Publish
      dispatcher={dispatcher as Dispatcher}
      repository={new Repository('/does-not-exist', 1, null, false)}
      onDismissed={() => {}}
    />
  )
}

describe('Publish repository to Gitea', () => {
  it('asks for Gitea sign-in when no account exists', async t => {
    const showPopup = async () => {}
    await renderPublish(t, { showPopup } as Partial<Dispatcher>)
    assert.ok(screen.getByText('Sign in to Gitea to publish your repository.'))
    assert.equal(
      screen.queryByRole('button', {
        name: 'Publish repository',
        hidden: true,
      }),
      null
    )
  })

  it('publishes to the personal account', async t => {
    const url = await setupGitea(t, [])
    const publishGiteaRepository = t.mock.fn<
      Dispatcher['publishGiteaRepository']
    >(async () => {})
    const view = await renderPublish(t, { publishGiteaRepository })
    assert.equal(screen.queryByText('GitHub'), null)
    await waitFor(() =>
      assert.equal(
        screen
          .getByRole('button', { name: 'Publish repository', hidden: true })
          .getAttribute('aria-disabled'),
        null
      )
    )
    const form = view.container.querySelector('form')
    assert.ok(form)
    fireEvent.submit(form)
    await waitFor(() =>
      assert.equal(publishGiteaRepository.mock.callCount(), 1)
    )
    assert.deepEqual(publishGiteaRepository.mock.calls[0].arguments[4], {
      server: url,
      login: 'alice',
      name: 'Alice',
    })
    assert.equal(publishGiteaRepository.mock.calls[0].arguments[5], null)
  })

  it('lists organizations and publishes to the selected owner', async t => {
    await setupGitea(t, ['team-b', 'team-a'])
    const publishGiteaRepository = t.mock.fn<
      Dispatcher['publishGiteaRepository']
    >(async () => {})
    const view = await renderPublish(t, { publishGiteaRepository })
    const owner = await waitFor(() =>
      screen.getByRole<HTMLSelectElement>('combobox', {
        name: 'Owner',
        hidden: true,
      })
    )
    await waitFor(() => assert.equal(owner.options.length, 3))
    assert.deepEqual(
      [...owner.options].map(option => option.value),
      ['', 'team-a', 'team-b']
    )
    fireEvent.change(owner, { target: { value: 'team-b' } })
    const form = view.container.querySelector('form')
    assert.ok(form)
    fireEvent.submit(form)
    await waitFor(() =>
      assert.equal(publishGiteaRepository.mock.callCount(), 1)
    )
    assert.equal(publishGiteaRepository.mock.calls[0].arguments[5], 'team-b')
  })
})
