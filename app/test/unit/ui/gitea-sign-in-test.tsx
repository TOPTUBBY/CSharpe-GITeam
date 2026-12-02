import assert from 'node:assert/strict'
import { afterEach, beforeEach, describe, it } from 'node:test'
import * as React from 'react'
// eslint-disable-next-line no-restricted-imports
import * as electron from 'electron'
import { GiteaSignIn } from '../../../src/ui/gitea-sign-in/gitea-sign-in'
import { fireEvent, render, screen } from '../../helpers/ui/render'

const originalSend = electron.ipcRenderer.send

beforeEach(() => {
  electron.ipcRenderer.send = () => {}
})

afterEach(() => {
  electron.ipcRenderer.send = originalSend
})

describe('Gitea sign in security controls', () => {
  it('requires explicit acknowledgement before HTTP sign in', () => {
    render(<GiteaSignIn onDismissed={() => {}} />)

    fireEvent.change(screen.getByLabelText('Username'), {
      target: { value: 'alice' },
    })
    fireEvent.change(screen.getByLabelText('Password or access token'), {
      target: { value: 'secret' },
    })

    const signIn = screen.getByText('Sign in').closest('button')
    assert.notEqual(signIn, null)
    assert.equal(signIn!.getAttribute('aria-disabled'), 'true')

    fireEvent.click(
      screen.getByLabelText('I understand and want to sign in over HTTP')
    )
    assert.equal(signIn!.hasAttribute('aria-disabled'), false)
  })

  it('recognizes uppercase HTTP and does not require acknowledgement for HTTPS', () => {
    render(<GiteaSignIn onDismissed={() => {}} />)
    const server = screen.getByLabelText('Gitea server')

    fireEvent.change(server, { target: { value: 'HTTP://gitea.example' } })
    assert.notEqual(
      screen.queryByLabelText('I understand and want to sign in over HTTP'),
      null
    )

    fireEvent.change(server, { target: { value: 'https://gitea.example' } })
    assert.equal(
      screen.queryByLabelText('I understand and want to sign in over HTTP'),
      null
    )
  })
})
