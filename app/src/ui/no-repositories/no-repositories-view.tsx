import * as React from 'react'
import { UiView } from '../ui-view'
import { Button } from '../lib/button'
import { Octicon, OcticonSymbol, syncClockwise } from '../octicons'
import * as octicons from '../octicons/octicons.generated'
import {
  WelcomeLeftTopImageUri,
  WelcomeLeftBottomImageUri,
} from '../welcome/welcome'
import {
  getGiteaAccounts,
  GiteaAccountsChangedEvent,
  IGiteaAccount,
  IGiteaRepository,
  listGiteaRepositories,
} from '../../lib/gitea-account'
import { Select } from '../lib/select'
import { TextBox } from '../lib/text-box'

interface INoRepositoriesProps {
  /** A function to call when the user chooses to create a repository. */
  readonly onCreate: () => void

  /** A function to call when the user chooses to clone a repository. */
  readonly onClone: (cloneURL?: string) => void

  /** A function to call when the user chooses to add a local repository. */
  readonly onAdd: () => void
}
interface INoRepositoriesState {
  readonly giteaAccounts: ReadonlyArray<IGiteaAccount>
  readonly selectedGiteaServer: string
  readonly giteaRepositories: ReadonlyArray<IGiteaRepository> | null
  readonly selectedGiteaRepository: IGiteaRepository | null
  readonly giteaFilterText: string
  readonly giteaLoading: boolean
  readonly giteaError: string | null
}

/**
 * The "No Repositories" view. This is shown when the user hasn't added any
 * repositories to the app.
 */
export class NoRepositoriesView extends React.Component<
  INoRepositoriesProps,
  INoRepositoriesState
> {
  private giteaRequestId = 0
  private mounted = false

  public constructor(props: INoRepositoriesProps) {
    super(props)

    this.state = {
      giteaAccounts: getGiteaAccounts(),
      selectedGiteaServer: getGiteaAccounts()[0]?.server ?? '',
      giteaRepositories: null,
      selectedGiteaRepository: null,
      giteaFilterText: '',
      giteaLoading: false,
      giteaError: null,
    }
  }

  public render() {
    return (
      <UiView id="no-repositories">
        <section aria-label="Let's get started!">
          <header>
            <h1>Let's get started!</h1>
            <p>
              Add a repository to GITeam-Gitea Manager to start collaborating
            </p>
          </header>

          <div className="content">
            {this.renderRepositoryList()}
            {this.renderGetStartedActions()}
          </div>

          <img
            className="no-repositories-graphic-top"
            src={WelcomeLeftTopImageUri}
            alt=""
          />
          <img
            className="no-repositories-graphic-bottom"
            src={WelcomeLeftBottomImageUri}
            alt=""
          />
        </section>
      </UiView>
    )
  }

  public componentDidMount() {
    this.mounted = true
    window.addEventListener(
      GiteaAccountsChangedEvent,
      this.onGiteaAccountsChanged
    )
    this.loadGiteaRepositories()
  }

  public componentWillUnmount() {
    this.mounted = false
    this.giteaRequestId++
    window.removeEventListener(
      GiteaAccountsChangedEvent,
      this.onGiteaAccountsChanged
    )
  }

  private isUserSignedIn() {
    return this.state.giteaAccounts.length > 0
  }

  private renderRepositoryList() {
    if (this.state.giteaAccounts.length === 0) {
      return null
    }

    return (
      <div className="content-pane repository-list service-repository-lists">
        {this.renderGiteaRepositoryList()}
      </div>
    )
  }

  private renderGiteaRepositoryList() {
    const { giteaAccounts, selectedGiteaServer, giteaRepositories } = this.state
    const repositories = (giteaRepositories ?? []).filter(repository =>
      repository.fullName
        .toLowerCase()
        .includes(this.state.giteaFilterText.toLowerCase())
    )
    const selected = this.state.selectedGiteaRepository
    return (
      <section
        className="service-repository-section gitea-repositories"
        aria-label="Gitea repositories"
      >
        <div className="gitea-section-header">
          <h2>Gitea</h2>
          <Button
            disabled={this.state.giteaLoading}
            onClick={this.loadGiteaRepositories}
            ariaLabel="Refresh Gitea repositories"
            tooltip="Refresh Gitea repositories"
          >
            <Octicon
              symbol={syncClockwise}
              className={this.state.giteaLoading ? 'spin' : undefined}
            />
          </Button>
        </div>
        {giteaAccounts.length > 1 && (
          <Select
            label="Gitea account"
            value={selectedGiteaServer}
            onChange={this.onGiteaAccountChanged}
          >
            {giteaAccounts.map(account => (
              <option key={account.server} value={account.server}>
                {account.server} · @{account.login}
              </option>
            ))}
          </Select>
        )}
        {giteaAccounts.length === 1 && (
          <p className="gitea-server-label">{selectedGiteaServer}</p>
        )}
        <TextBox
          label="Filter Gitea repositories"
          value={this.state.giteaFilterText}
          onValueChanged={this.onGiteaFilterChanged}
        />
        {this.state.giteaError && (
          <p className="gitea-list-error">{this.state.giteaError}</p>
        )}
        <div
          className="gitea-repository-list"
          role="listbox"
          aria-label="Gitea repositories"
        >
          {this.state.giteaLoading ? (
            <p>Loading Gitea repositories…</p>
          ) : repositories.length === 0 ? (
            <p>No Gitea repositories found.</p>
          ) : (
            repositories.map(repository => (
              <button
                type="button"
                role="option"
                aria-selected={selected?.cloneURL === repository.cloneURL}
                key={repository.cloneURL}
                onClick={this.onGiteaRepositoryClicked(repository)}
              >
                {repository.fullName}
              </button>
            ))
          )}
        </div>
        {selected !== null && (
          <Button
            type="submit"
            className="clone-selected-repository"
            onClick={this.onCloneSelectedGiteaRepository}
          >
            Clone <strong>{selected.fullName}</strong>
          </Button>
        )}
      </section>
    )
  }

  private onGiteaAccountsChanged = () => {
    const giteaAccounts = getGiteaAccounts()
    const selectedGiteaServer = giteaAccounts.some(
      account => account.server === this.state.selectedGiteaServer
    )
      ? this.state.selectedGiteaServer
      : giteaAccounts[0]?.server ?? ''
    this.setState(
      {
        giteaAccounts,
        selectedGiteaServer,
        giteaRepositories: null,
        selectedGiteaRepository: null,
      },
      this.loadGiteaRepositories
    )
  }

  private onGiteaAccountChanged = (
    event: React.FormEvent<HTMLSelectElement>
  ) => {
    this.giteaRequestId++
    this.setState(
      {
        selectedGiteaServer: event.currentTarget.value,
        giteaRepositories: null,
        selectedGiteaRepository: null,
      },
      this.loadGiteaRepositories
    )
  }

  private onGiteaFilterChanged = (giteaFilterText: string) => {
    this.setState({ giteaFilterText })
  }

  private onGiteaRepositoryClicked = (repository: IGiteaRepository) => () => {
    this.setState({ selectedGiteaRepository: repository })
  }

  private onCloneSelectedGiteaRepository = () => {
    const repository = this.state.selectedGiteaRepository
    if (repository !== null) {
      this.props.onClone(repository.cloneURL)
    }
  }

  private loadGiteaRepositories = async () => {
    const account = this.state.giteaAccounts.find(
      item => item.server === this.state.selectedGiteaServer
    )
    if (account === undefined) {
      return
    }
    const requestId = ++this.giteaRequestId
    this.setState({
      giteaLoading: true,
      giteaError: null,
      selectedGiteaRepository: null,
    })
    try {
      const giteaRepositories = await listGiteaRepositories(account)
      if (this.mounted && requestId === this.giteaRequestId) {
        this.setState({ giteaRepositories, giteaLoading: false })
      }
    } catch (error) {
      if (this.mounted && requestId === this.giteaRequestId) {
        this.setState({
          giteaLoading: false,
          giteaError:
            error instanceof Error
              ? error.message
              : 'Could not load Gitea repositories.',
        })
      }
    }
  }

  // Note: this wrapper is necessary in order to ensure
  // `onClone` does not get passed a click event
  // and accidentally interpret that as a url
  // See https://github.com/desktop/desktop/issues/8394
  private onShowClone = () => this.props.onClone()

  private renderButtonGroupButton(
    symbol: OcticonSymbol,
    title: string,
    onClick: () => void,
    type?: 'submit',
    autoFocus?: boolean
  ) {
    return (
      <span>
        <Button onClick={onClick} type={type} autoFocus={autoFocus}>
          <Octicon symbol={symbol} />
          <div>{title}</div>
        </Button>
      </span>
    )
  }

  private renderCloneButton() {
    return this.renderButtonGroupButton(
      octicons.repoClone,
      __DARWIN__
        ? 'Clone a Repository from the Internet…'
        : 'Clone a repository from the Internet…',
      this.onShowClone,
      undefined,
      !this.isUserSignedIn() && this.state.giteaAccounts.length === 0
    )
  }

  private renderCreateRepositoryButton() {
    return this.renderButtonGroupButton(
      octicons.plus,
      __DARWIN__
        ? 'Create a New Repository on your Local Drive…'
        : 'Create a New Repository on your local drive…',
      this.props.onCreate
    )
  }

  private renderAddExistingRepositoryButton() {
    return this.renderButtonGroupButton(
      octicons.fileDirectory,
      __DARWIN__
        ? 'Add an Existing Repository from your Local Drive…'
        : 'Add an Existing Repository from your local drive…',
      this.props.onAdd
    )
  }

  private renderGetStartedActions() {
    return (
      <div className="content-pane">
        <div className="button-group">
          {this.renderCloneButton()}
          {this.renderCreateRepositoryButton()}
          {this.renderAddExistingRepositoryButton()}
        </div>

        <div className="drag-drop-info">
          <Octicon symbol={octicons.lightBulb} />
          <div>
            <strong>ProTip!</strong> You can drag &amp; drop an existing
            repository folder here to add it to Desktop
          </div>
        </div>
      </div>
    )
  }
}
