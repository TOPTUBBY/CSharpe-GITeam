import * as React from 'react'
import { IGiteaAccount, IGiteaRepository } from '../../lib/gitea-account'
import { DialogContent } from '../dialog'
import { Button } from '../lib/button'
import { Row } from '../lib/row'
import { Select } from '../lib/select'
import { TextBox } from '../lib/text-box'

interface ICloneGiteaRepositoryProps {
  readonly accounts: ReadonlyArray<IGiteaAccount>
  readonly selectedServer: string
  readonly repositories: ReadonlyArray<IGiteaRepository> | null
  readonly selectedItem: IGiteaRepository | null
  readonly loading: boolean
  readonly error: string | null
  readonly filterText: string
  readonly path: string
  readonly onAccountChanged: (server: string) => void
  readonly onSelectionChanged: (repository: IGiteaRepository) => void
  readonly onFilterTextChanged: (text: string) => void
  readonly onRefresh: () => void
  readonly onSignIn: () => void
  readonly onPathChanged: (path: string) => void
  readonly onChooseDirectory: () => Promise<string | undefined>
}

export class CloneGiteaRepository extends React.PureComponent<ICloneGiteaRepositoryProps> {
  public render() {
    const { accounts, selectedServer, repositories, filterText } = this.props
    const visibleRepositories = (repositories ?? []).filter(repository =>
      repository.fullName.toLowerCase().includes(filterText.toLowerCase())
    )

    return (
      <DialogContent className="clone-gitea-repository-content">
        {accounts.length === 0 ? (
          <Row className="gitea-sign-in-prompt">
            <p>Sign in to Gitea to browse your repositories.</p>
            <Button onClick={this.props.onSignIn}>Sign in to Gitea</Button>
          </Row>
        ) : (
          <>
            <Row className="gitea-account-row">
              <Select
                label="Gitea account"
                value={selectedServer}
                onChange={this.onAccountChanged}
              >
                {accounts.map(account => (
                  <option key={account.server} value={account.server}>
                    {account.server} · @{account.login}
                  </option>
                ))}
              </Select>
              <Button onClick={this.props.onRefresh}>Refresh</Button>
            </Row>
            <Row>
              <TextBox
                label="Filter Gitea repositories"
                value={filterText}
                onValueChanged={this.props.onFilterTextChanged}
              />
            </Row>
            {this.props.error && (
              <p className="gitea-list-error">{this.props.error}</p>
            )}
            <div
              className="gitea-repository-list"
              role="listbox"
              aria-label="Gitea repositories"
            >
              {this.props.loading ? (
                <p>Loading Gitea repositories…</p>
              ) : visibleRepositories.length === 0 ? (
                <p>No Gitea repositories found.</p>
              ) : (
                visibleRepositories.map(repository => (
                  <button
                    type="button"
                    role="option"
                    aria-selected={
                      this.props.selectedItem?.cloneURL === repository.cloneURL
                    }
                    key={repository.cloneURL}
                    onClick={this.onRepositoryClicked(repository)}
                  >
                    {repository.fullName}
                  </button>
                ))
              )}
            </div>
            <Row className="local-path-field">
              <TextBox
                value={this.props.path}
                label={__DARWIN__ ? 'Gitea Local Path' : 'Gitea local path'}
                placeholder="repository path"
                onValueChanged={this.props.onPathChanged}
              />
              <Button onClick={this.props.onChooseDirectory}>Choose…</Button>
            </Row>
          </>
        )}
      </DialogContent>
    )
  }

  private onAccountChanged = (event: React.FormEvent<HTMLSelectElement>) => {
    this.props.onAccountChanged(event.currentTarget.value)
  }

  private onRepositoryClicked = (repository: IGiteaRepository) => () => {
    this.props.onSelectionChanged(repository)
  }
}
