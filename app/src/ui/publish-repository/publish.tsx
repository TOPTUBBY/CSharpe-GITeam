import * as React from 'react'
import { Dispatcher } from '../dispatcher'
import { Repository } from '../../models/repository'
import { Dialog, DialogFooter, DialogContent, DialogError } from '../dialog'
import { CallToAction } from '../lib/call-to-action'
import { LinkButton } from '../lib/link-button'
import { Row } from '../lib/row'
import { getGitDescription } from '../../lib/git'
import {
  RepositoryPublicationSettings,
  PublishSettingsType,
} from '../../models/publish-settings'
import { OkCancelButtonGroup } from '../dialog/ok-cancel-button-group'
import { PopupType } from '../../models/popup'
import {
  getGiteaAccounts,
  GiteaAccountsChangedEvent,
  IGiteaAccount,
  IGiteaOrganization,
  listGiteaOrganizations,
} from '../../lib/gitea-account'
import { Select } from '../lib/select'
import { TextBox } from '../lib/text-box'

interface IPublishProps {
  readonly dispatcher: Dispatcher
  readonly repository: Repository
  readonly onDismissed: () => void
}

interface IPublishState {
  readonly settings: RepositoryPublicationSettings
  readonly error: Error | null
  readonly publishing: boolean
  readonly giteaAccounts: ReadonlyArray<IGiteaAccount>
  readonly selectedGiteaServer: string
  readonly giteaOrganizations: ReadonlyArray<IGiteaOrganization>
  readonly selectedGiteaOrganization: string
  readonly giteaOrganizationsLoading: boolean
  readonly giteaOrganizationsError: string | null
}

/** Publish a local repository to the signed-in Gitea server. */
export class Publish extends React.Component<IPublishProps, IPublishState> {
  private mounted = false
  private giteaOrganizationRequest = 0

  public constructor(props: IPublishProps) {
    super(props)
    const giteaAccounts = getGiteaAccounts()
    this.state = {
      settings: {
        kind: PublishSettingsType.dotcom,
        name: props.repository.name,
        description: '',
        private: true,
        org: null,
      },
      error: null,
      publishing: false,
      giteaAccounts,
      selectedGiteaServer: giteaAccounts[0]?.server ?? '',
      giteaOrganizations: [],
      selectedGiteaOrganization: '',
      giteaOrganizationsLoading: false,
      giteaOrganizationsError: null,
    }
  }

  public render() {
    const disabled =
      this.state.settings.name.trim().length === 0 ||
      this.state.selectedGiteaServer.length === 0 ||
      this.state.giteaOrganizationsLoading ||
      this.state.giteaOrganizationsError !== null
    return (
      <Dialog
        id="publish-repository"
        title={__DARWIN__ ? 'Publish Repository' : 'Publish repository'}
        onDismissed={this.props.onDismissed}
        onSubmit={this.publishRepository}
        disabled={this.state.publishing}
        loading={this.state.publishing}
      >
        {this.state.error && (
          <DialogError>{this.state.error.message}</DialogError>
        )}
        <DialogContent>{this.renderGiteaContent()}</DialogContent>
        {this.state.giteaAccounts.length > 0 && (
          <DialogFooter>
            <OkCancelButtonGroup
              okButtonText="Publish repository"
              okButtonDisabled={disabled}
            />
          </DialogFooter>
        )}
      </Dialog>
    )
  }

  public async componentDidMount() {
    this.mounted = true
    window.addEventListener(
      GiteaAccountsChangedEvent,
      this.onGiteaAccountsChanged
    )
    this.loadGiteaOrganizations()
    try {
      const description = await getGitDescription(this.props.repository.path)
      if (this.mounted) {
        this.setState(({ settings }) => ({
          settings: { ...settings, description },
        }))
      }
    } catch (error) {
      log.warn(`Couldn't get the repository's description`, error)
    }
  }

  public componentWillUnmount() {
    this.mounted = false
    this.giteaOrganizationRequest++
    window.removeEventListener(
      GiteaAccountsChangedEvent,
      this.onGiteaAccountsChanged
    )
  }

  private onGiteaAccountsChanged = () => {
    const giteaAccounts = getGiteaAccounts()
    this.setState(
      state => ({
        giteaAccounts,
        selectedGiteaServer:
          giteaAccounts.find(a => a.server === state.selectedGiteaServer)
            ?.server ??
          giteaAccounts[0]?.server ??
          '',
        selectedGiteaOrganization: '',
      }),
      this.loadGiteaOrganizations
    )
  }

  private loadGiteaOrganizations = async () => {
    const request = ++this.giteaOrganizationRequest
    const account = this.state.giteaAccounts.find(
      a => a.server === this.state.selectedGiteaServer
    )
    this.setState({
      giteaOrganizations: [],
      selectedGiteaOrganization: '',
      giteaOrganizationsLoading: account !== undefined,
      giteaOrganizationsError: null,
    })
    if (account === undefined) {
      return
    }
    try {
      const giteaOrganizations = await listGiteaOrganizations(account)
      if (this.mounted && request === this.giteaOrganizationRequest) {
        this.setState({ giteaOrganizations, giteaOrganizationsLoading: false })
      }
    } catch (e) {
      if (this.mounted && request === this.giteaOrganizationRequest) {
        this.setState({
          giteaOrganizationsLoading: false,
          giteaOrganizationsError:
            e instanceof Error ? e.message : 'Could not load organizations.',
        })
      }
    }
  }

  private renderGiteaContent() {
    if (this.state.giteaAccounts.length === 0) {
      return (
        <CallToAction actionTitle="Sign in" onAction={this.signInGitea}>
          <div>Sign in to Gitea to publish your repository.</div>
        </CallToAction>
      )
    }
    return (
      <>
        <Row>
          <Select
            label="Gitea account"
            value={this.state.selectedGiteaServer}
            onChange={this.onGiteaServerChanged}
          >
            {this.state.giteaAccounts.map(account => (
              <option key={account.server} value={account.server}>
                {account.server} · @{account.login}
              </option>
            ))}
          </Select>
        </Row>
        <Row>
          <Select
            label="Owner"
            value={this.state.selectedGiteaOrganization}
            onChange={this.onGiteaOrganizationChanged}
          >
            <option value="">Personal (@{this.getSelectedGiteaLogin()})</option>
            {this.state.giteaOrganizations.map(organization => (
              <option key={organization.login} value={organization.login}>
                Organization: {organization.login}
              </option>
            ))}
          </Select>
        </Row>
        {this.state.giteaOrganizationsLoading && (
          <Row>Loading Gitea organizations…</Row>
        )}
        {this.state.giteaOrganizationsError && (
          <Row>
            Could not load Gitea organizations:{' '}
            {this.state.giteaOrganizationsError}{' '}
            <LinkButton onClick={this.loadGiteaOrganizations}>Retry</LinkButton>
          </Row>
        )}
        <Row>
          <TextBox
            label="Name"
            value={this.state.settings.name}
            onValueChanged={this.onGiteaNameChanged}
          />
        </Row>
        <Row>
          <TextBox
            label="Description"
            value={this.state.settings.description}
            onValueChanged={this.onGiteaDescriptionChanged}
          />
        </Row>
        <Row>
          <label>
            <input
              type="checkbox"
              checked={this.state.settings.private}
              onChange={this.onGiteaPrivateChanged}
            />
            Keep this code private
          </label>
        </Row>
      </>
    )
  }

  private getSelectedGiteaLogin() {
    return (
      this.state.giteaAccounts.find(
        a => a.server === this.state.selectedGiteaServer
      )?.login ?? ''
    )
  }

  private onGiteaServerChanged = (
    event: React.FormEvent<HTMLSelectElement>
  ) => {
    this.setState(
      { selectedGiteaServer: event.currentTarget.value },
      this.loadGiteaOrganizations
    )
  }

  private onGiteaOrganizationChanged = (
    event: React.FormEvent<HTMLSelectElement>
  ) => {
    this.setState({ selectedGiteaOrganization: event.currentTarget.value })
  }

  private onGiteaNameChanged = (name: string) => {
    this.setState(({ settings }) => ({ settings: { ...settings, name } }))
  }

  private onGiteaDescriptionChanged = (description: string) => {
    this.setState(({ settings }) => ({
      settings: { ...settings, description },
    }))
  }

  private onGiteaPrivateChanged = (
    event: React.FormEvent<HTMLInputElement>
  ) => {
    const isPrivate = event.currentTarget.checked
    this.setState(({ settings }) => ({
      settings: { ...settings, private: isPrivate },
    }))
  }

  private signInGitea = () => {
    this.props.dispatcher.showPopup({ type: PopupType.GiteaSignIn })
  }

  private publishRepository = async () => {
    const account = this.state.giteaAccounts.find(
      a => a.server === this.state.selectedGiteaServer
    )
    if (account === undefined) {
      return
    }
    this.setState({ error: null, publishing: true })
    try {
      await this.props.dispatcher.publishGiteaRepository(
        this.props.repository,
        this.state.settings.name,
        this.state.settings.description,
        this.state.settings.private,
        account,
        this.state.selectedGiteaOrganization || null
      )
      this.props.onDismissed()
    } catch (e) {
      this.setState({ error: e, publishing: false })
    }
  }
}
