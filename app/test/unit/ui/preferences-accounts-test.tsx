import assert from 'node:assert/strict'
import { describe, it } from 'node:test'
import * as React from 'react'
import { Accounts } from '../../../src/ui/preferences/accounts'
import { fireEvent, render, screen } from '../../helpers/ui/render'

describe('Gitea account preferences', () => {
  it('shows only signed-in Gitea accounts and offers another sign-in', () => {
    const key = 'giteam/gitea/accounts'
    const previous = localStorage.getItem(key)
    localStorage.setItem(
      key,
      JSON.stringify([
        {
          server: 'http://10.216.159.44:8008',
          login: 'admin',
          name: 'Admin',
        },
      ])
    )
    try {
      let signIns = 0
      render(<Accounts onGiteaSignIn={() => signIns++} />)
      assert.ok(screen.getByText('Admin'))
      assert.equal(screen.queryByText('GitHub.com'), null)
      fireEvent.click(screen.getByRole('button', { name: 'Add Gitea account' }))
      assert.equal(signIns, 1)
    } finally {
      if (previous === null) {
        localStorage.removeItem(key)
      } else {
        localStorage.setItem(key, previous)
      }
    }
  })
})
