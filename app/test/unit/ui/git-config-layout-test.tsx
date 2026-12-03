import assert from 'node:assert/strict'
import { describe, it } from 'node:test'
import * as React from 'react'
import {
  GitConfig,
  GitConfigLocation,
} from '../../../src/ui/repository-settings/git-config'
import { render, screen } from '../../helpers/ui/render'

describe('repository Git config layout', () => {
  it('groups line-ending controls in their own spaced section', () => {
    render(
      <GitConfig
        account={null}
        gitConfigLocation={GitConfigLocation.Global}
        name="Local User"
        email="local@example.invalid"
        globalName="Global User"
        globalEmail="global@example.invalid"
        isLoadingGitConfig={false}
        lineEndingMode="false"
        onGitConfigLocationChanged={() => {}}
        onNameChanged={() => {}}
        onEmailChanged={() => {}}
        onLineEndingModeChanged={() => {}}
      />
    )

    const heading = screen.getByRole('heading', { name: 'Line endings' })
    const section = heading.closest('.line-endings-settings')
    assert.ok(section)
    assert.ok(
      section.contains(
        screen.getByLabelText('Line endings for this repository')
      )
    )
  })
})
