import * as React from 'react'
import { DialogContent } from '../dialog'
import { Account } from '../../models/account'
import { GitConfigUserForm } from '../lib/git-config-user-form'
import { Row } from '../lib/row'
import { RadioGroup } from '../lib/radio-group'
import { assertNever } from '../../lib/fatal-error'
import memoizeOne from 'memoize-one'
import { Select } from '../lib/select'
import { RepositoryAutoCRLFMode } from '../../lib/git/line-endings'

interface IGitConfigProps {
  readonly account: Account | null

  readonly gitConfigLocation: GitConfigLocation
  readonly name: string
  readonly email: string
  readonly globalName: string
  readonly globalEmail: string
  readonly isLoadingGitConfig: boolean
  readonly lineEndingMode: RepositoryAutoCRLFMode

  readonly onGitConfigLocationChanged: (value: GitConfigLocation) => void
  readonly onNameChanged: (name: string) => void
  readonly onEmailChanged: (email: string) => void
  readonly onLineEndingModeChanged: (mode: RepositoryAutoCRLFMode) => void
}

export enum GitConfigLocation {
  Global = 'Global',
  Local = 'Local',
}

/** A view for creating or modifying the repository's gitignore file */
export class GitConfig extends React.Component<IGitConfigProps> {
  // To avoid recreating the accounts array on every render
  private getAccounts = memoizeOne((account: Account | null) =>
    account ? [account] : []
  )

  private onGitConfigLocationChanged = (value: GitConfigLocation) => {
    this.props.onGitConfigLocationChanged(value)
  }

  private onLineEndingModeChanged = (
    event: React.FormEvent<HTMLSelectElement>
  ) => {
    this.props.onLineEndingModeChanged(
      event.currentTarget.value as RepositoryAutoCRLFMode
    )
  }
  private renderConfigOptionLabel = (key: GitConfigLocation) => {
    switch (key) {
      case GitConfigLocation.Global:
        return 'Use my global Git config'
      case GitConfigLocation.Local:
        return 'Use a local Git config'
      default:
        return assertNever(key, `Unknown git config location: ${key}`)
    }
  }

  public render() {
    const configOptions = [GitConfigLocation.Global, GitConfigLocation.Local]
    const selectionOption =
      configOptions.find(o => o === this.props.gitConfigLocation) ??
      GitConfigLocation.Global

    return (
      <DialogContent>
        <div className="advanced-section">
          <h2 id="git-config-heading">For this repository I wish to</h2>
          <Row>
            <RadioGroup<GitConfigLocation>
              ariaLabelledBy="git-config-heading"
              selectedKey={selectionOption}
              radioButtonKeys={configOptions}
              onSelectionChanged={this.onGitConfigLocationChanged}
              renderRadioButtonLabelContents={this.renderConfigOptionLabel}
            />
          </Row>
          <GitConfigUserForm
            email={
              this.props.gitConfigLocation === GitConfigLocation.Global
                ? this.props.globalEmail
                : this.props.email
            }
            name={
              this.props.gitConfigLocation === GitConfigLocation.Global
                ? this.props.globalName
                : this.props.name
            }
            accounts={this.getAccounts(this.props.account)}
            disabled={this.props.gitConfigLocation === GitConfigLocation.Global}
            onEmailChanged={this.props.onEmailChanged}
            onNameChanged={this.props.onNameChanged}
            isLoadingGitConfig={this.props.isLoadingGitConfig}
          />
          <section className="line-endings-settings">
            <h2>Line endings</h2>
            <Select
              label="Line endings for this repository"
              value={this.props.lineEndingMode}
              onChange={this.onLineEndingModeChanged}
              disabled={this.props.isLoadingGitConfig}
            >
              <option value="inherit">Use existing Git configuration</option>
              <option value="false">Disable automatic CRLF conversion</option>
              <option value="input">Keep LF on checkout</option>
              <option value="true">Convert to Windows CRLF on checkout</option>
            </Select>
            <p className="settings-description">
              Changing this setting does not rewrite files already on disk.
              "Keep LF" can normalize CRLF when committing. Rules in
              .gitattributes can override it. Gitea downloads contain the bytes
              already committed to this repository.
            </p>
          </section>
        </div>
      </DialogContent>
    )
  }
}
