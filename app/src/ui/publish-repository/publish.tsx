import * as React from 'react'
import { PublishRepository } from './publish-repository'
import { Dispatcher } from '../dispatcher'
import { Account, isDotComAccount, isSameAccount } from '../../models/account'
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
import { SignInResult } from '../../lib/stores/sign-in-store'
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

  /** The repository being published. */
  readonly repository: Repository

  /** The signed in accounts. */
  readonly accounts: ReadonlyArray<Account>

  /** The function to call when the dialog should be dismissed. */
  readonly onDismissed: () => void
}

interface IPublishState {
  /** The settings for publishing the repository. */
  readonly settings: RepositoryPublicationSettings

  /**
   * An error which, if present, is presented to the
   * user in close proximity to the actions or input fields
   * related to the current step.
   */
  readonly error: Error | null

  /**
   * The account the user chose (or which was chosen for them) to publish
   * with. See `getSelectedAccount` for the account actually used.
   */
  readonly selectedAccount: Account | null

  /** Is the repository currently being published? */
  readonly publishing: boolean

  readonly service: 'github' | 'gitea'
  readonly giteaAccounts: ReadonlyArray<IGiteaAccount>
  readonly selectedGiteaServer: string
  readonly giteaOrganizations: ReadonlyArray<IGiteaOrganization>
  readonly selectedGiteaOrganization: string
  readonly giteaOrganizationsLoading: boolean
  readonly giteaOrganizationsError: string | null
}

/**
 * The signed-in account assigned to the repository, if any.
 *
 * A repository whose remote has been removed keeps its account assignment, so
 * publishing it again starts out with that account selected.
 */
function getAssignedAccount(
  repository: Repository,
  accounts: ReadonlyArray<Account>
): Account | null {
  const { gitHubRepository, login } = repository
  if (gitHubRepository === null || login === null) {
    return null
  }
  const assigned = { endpoint: gitHubRepository.endpoint, login }
  return accounts.find(a => isSameAccount(a, assigned)) ?? null
}

/**
 * The account to publish with: the chosen account while it's still signed
 * in, otherwise the only signed-in account. Returns null when the user has to
 * choose between several accounts.
 */
function resolveSelectedAccount(
  selectedAccount: Account | null,
  accounts: ReadonlyArray<Account>
): Account | null {
  const selected = accounts.find(a => isSameAccount(a, selectedAccount))
  if (selected !== undefined) {
    return selected
  }
  return accounts.length === 1 ? accounts[0] : null
}

function getSettingsKind(account: Account | null) {
  return account === null || isDotComAccount(account)
    ? PublishSettingsType.dotcom
    : PublishSettingsType.enterprise
}

/**
 * The Publish component.
 */
export class Publish extends React.Component<IPublishProps, IPublishState> {
  private mounted = false
  private giteaOrganizationRequest = 0

  public constructor(props: IPublishProps) {
    super(props)

    const selectedAccount =
      getAssignedAccount(props.repository, props.accounts) ??
      resolveSelectedAccount(null, props.accounts)

    this.state = {
      settings: {
        kind: getSettingsKind(selectedAccount),
        name: props.repository.name,
        description: '',
        private: true,
        org: null,
      },
      error: null,
      selectedAccount,
      publishing: false,
      service:
        props.accounts.length === 0 && getGiteaAccounts().length > 0
          ? 'gitea'
          : 'github',
      giteaAccounts: getGiteaAccounts(),
      selectedGiteaServer: getGiteaAccounts()[0]?.server ?? '',
      giteaOrganizations: [],
      selectedGiteaOrganization: '',
      giteaOrganizationsLoading: false,
      giteaOrganizationsError: null,
    }
  }

  public render() {
    return (
      <Dialog
        id="publish-repository"
        title={__DARWIN__ ? 'Publish Repository' : 'Publish repository'}
        onDismissed={this.props.onDismissed}
        onSubmit={this.publishRepository}
        disabled={this.state.publishing}
        loading={this.state.publishing}
      >
        {this.state.error ? (
          <DialogError>{this.state.error.message}</DialogError>
        ) : null}

        {this.renderContent()}
        {this.renderFooter()}
      </Dialog>
    )
  }

  public async componentDidMount() {
    this.mounted = true
    window.addEventListener(
      GiteaAccountsChangedEvent,
      this.onGiteaAccountsChanged
    )
    if (this.state.service === 'gitea') {
      this.loadGiteaOrganizations()
    }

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

  public componentDidUpdate(
    prevProps: IPublishProps,
    prevState: IPublishState
  ) {
    const previous = resolveSelectedAccount(
      prevState.selectedAccount,
      prevProps.accounts
    )
    const current = this.getSelectedAccount()

    // Organizations belong to an account, so start over when it changes.
    const changed =
      previous === null ? current !== null : !isSameAccount(previous, current)
    if (changed) {
      this.setState(({ settings }) => ({
        settings: { ...settings, kind: getSettingsKind(current), org: null },
      }))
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
        service: giteaAccounts.length > 0 ? 'gitea' : state.service,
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

  private getSelectedAccount() {
    return resolveSelectedAccount(
      this.state.selectedAccount,
      this.props.accounts
    )
  }

  private renderContent() {
    const servicePicker = (
      <Row>
        <Select
          label="Publish to"
          value={this.state.service}
          onChange={this.onServiceChanged}
        >
          <option value="github">GitHub</option>
          <option value="gitea">Gitea</option>
        </Select>
      </Row>
    )

    if (this.state.service === 'gitea') {
      return (
        <DialogContent>
          {servicePicker}
          {this.renderGiteaContent()}
        </DialogContent>
      )
    }

    if (this.props.accounts.length === 0) {
      return (
        <DialogContent>
          {servicePicker}
          {this.renderSignIn()}
        </DialogContent>
      )
    }

    return (
      <>
        <DialogContent>{servicePicker}</DialogContent>
        <PublishRepository
          account={this.getSelectedAccount()}
          accounts={this.props.accounts}
          settings={this.state.settings}
          onSettingsChanged={this.onSettingsChanged}
          onSelectedAccountChanged={this.onSelectedAccountChanged}
        />
      </>
    )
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

  private onServiceChanged = (event: React.FormEvent<HTMLSelectElement>) => {
    const service = event.currentTarget.value === 'gitea' ? 'gitea' : 'github'
    this.setState({ service }, () => {
      if (service === 'gitea') {
        this.loadGiteaOrganizations()
      }
    })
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
    this.onSettingsChanged({ ...this.state.settings, name })
  }

  private onGiteaDescriptionChanged = (description: string) => {
    this.onSettingsChanged({ ...this.state.settings, description })
  }

  private onGiteaPrivateChanged = (
    event: React.FormEvent<HTMLInputElement>
  ) => {
    this.onSettingsChanged({
      ...this.state.settings,
      private: event.currentTarget.checked,
    })
  }

  private onSelectedAccountChanged = (account: Account) => {
    this.setState({ selectedAccount: account })
  }

  private onSettingsChanged = (settings: RepositoryPublicationSettings) => {
    this.setState({ settings })
  }

  private renderSignIn() {
    const signInTitle = __DARWIN__ ? 'Sign In' : 'Sign in'
    return (
      <>
        <CallToAction actionTitle={signInTitle} onAction={this.signInDotCom}>
          <div>
            Sign in to your GitHub.com account to publish your repository.
          </div>
        </CallToAction>
        <Row className="sign-in-enterprise">
          <LinkButton onClick={this.signInEnterprise}>
            {__DARWIN__
              ? 'Sign In to GitHub Enterprise'
              : 'Sign in to GitHub Enterprise'}
          </LinkButton>
        </Row>
      </>
    )
  }

  private renderFooter() {
    if (this.state.service === 'gitea') {
      const disabled =
        this.state.settings.name.trim().length === 0 ||
        this.state.selectedGiteaServer.length === 0 ||
        this.state.giteaOrganizationsLoading ||
        this.state.giteaOrganizationsError !== null
      return (
        <DialogFooter>
          <OkCancelButtonGroup
            okButtonText="Publish repository"
            okButtonDisabled={disabled}
          />
        </DialogFooter>
      )
    }

    if (this.props.accounts.length === 0) {
      return null
    }

    const disabled =
      !this.state.settings.name.length || this.getSelectedAccount() === null

    return (
      <DialogFooter>
        <OkCancelButtonGroup
          okButtonText={
            __DARWIN__ ? 'Publish Repository' : 'Publish repository'
          }
          okButtonDisabled={disabled}
        />
      </DialogFooter>
    )
  }

  /** Select the account the user signed in to from this dialog. */
  private onSignInResult = (result: SignInResult) => {
    if (result.kind === 'success' && this.mounted) {
      this.setState({ selectedAccount: result.account })
    }
  }

  private signInDotCom = () => {
    this.props.dispatcher.showDotComSignInDialog(this.onSignInResult)
  }

  private signInEnterprise = () => {
    this.props.dispatcher.showEnterpriseSignInDialog(
      undefined,
      this.onSignInResult
    )
  }

  private signInGitea = () => {
    this.props.dispatcher.showPopup({ type: PopupType.GiteaSignIn })
  }

  private publishRepository = async () => {
    if (this.state.service === 'gitea') {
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
      return
    }

    const account = this.getSelectedAccount()
    if (account === null) {
      return
    }

    this.setState({ error: null, publishing: true })

    const { settings } = this.state

    try {
      await this.props.dispatcher.publishRepository(
        this.props.repository,
        settings.name,
        settings.description,
        settings.private,
        account,
        settings.org
      )

      this.props.onDismissed()
    } catch (e) {
      this.setState({ error: e, publishing: false })
    }
  }
}
