import * as React from 'react'
import { Dialog, DialogContent, DialogError, DialogFooter } from '../dialog'
import { OkCancelButtonGroup } from '../dialog/ok-cancel-button-group'
import { Row } from '../lib/row'
import { TextBox } from '../lib/text-box'
import { PasswordTextBox } from '../lib/password-text-box'
import { Checkbox, CheckboxValue } from '../lib/checkbox'
import {
  DefaultGiteaServer,
  isInsecureGiteaServer,
  signInToGitea,
} from '../../lib/gitea-account'
import { syncGiteaAuthorIfNeeded } from '../../lib/gitea-author'

interface IGiteaSignInProps {
  readonly onDismissed: () => void
}

interface IGiteaSignInState {
  readonly server: string
  readonly username: string
  readonly password: string
  readonly otp: string
  readonly allowInsecureHttp: boolean
  readonly loading: boolean
  readonly error: string | null
}

export class GiteaSignIn extends React.Component<
  IGiteaSignInProps,
  IGiteaSignInState
> {
  public constructor(props: IGiteaSignInProps) {
    super(props)
    this.state = {
      server: DefaultGiteaServer,
      username: '',
      password: '',
      otp: '',
      allowInsecureHttp: false,
      loading: false,
      error: null,
    }
  }

  public render() {
    const { server, username, password, otp, loading, error } = this.state
    const insecureHttp = isInsecureGiteaServer(server)
    return (
      <Dialog
        id="gitea-sign-in"
        title="Sign in to Gitea"
        onDismissed={this.props.onDismissed}
        onSubmit={this.signIn}
        loading={loading}
        disabled={loading}
      >
        {error && <DialogError>{error}</DialogError>}
        <DialogContent>
          <p>Sign in with your organization's Gitea account.</p>
          <Row>
            <TextBox
              label="Gitea server"
              value={server}
              onValueChanged={this.onServerChanged}
              autoFocus={true}
              autoComplete="url"
            />
          </Row>
          <Row>
            <TextBox
              label="Username"
              value={username}
              onValueChanged={this.onUsernameChanged}
              autoComplete="username"
            />
          </Row>
          <Row>
            <PasswordTextBox
              label="Password or access token"
              value={password}
              onValueChanged={this.onPasswordChanged}
              autoComplete="current-password"
            />
          </Row>
          <Row>
            <TextBox
              label="Two-factor code (if required)"
              value={otp}
              onValueChanged={this.onOtpChanged}
              autoComplete="one-time-code"
            />
          </Row>
          {insecureHttp && (
            <div className="insecure-http-confirmation">
              <p id="gitea-insecure-http-description">
                This server uses unencrypted HTTP. Anyone who can observe the
                network traffic can read your username, password, or access
                token.
              </p>
              <Checkbox
                label="I understand and want to sign in over HTTP"
                value={
                  this.state.allowInsecureHttp
                    ? CheckboxValue.On
                    : CheckboxValue.Off
                }
                onChange={this.onAllowInsecureHttpChanged}
                ariaDescribedBy="gitea-insecure-http-description"
              />
            </div>
          )}
        </DialogContent>
        <DialogFooter>
          <OkCancelButtonGroup
            okButtonText="Sign in"
            okButtonDisabled={
              loading ||
              server.trim().length === 0 ||
              username.trim().length === 0 ||
              password.length === 0 ||
              (insecureHttp && !this.state.allowInsecureHttp)
            }
          />
        </DialogFooter>
      </Dialog>
    )
  }

  private onServerChanged = (server: string) =>
    this.setState({ server, allowInsecureHttp: false })
  private onUsernameChanged = (username: string) => this.setState({ username })
  private onPasswordChanged = (password: string) => this.setState({ password })
  private onOtpChanged = (otp: string) => this.setState({ otp })
  private onAllowInsecureHttpChanged = (
    event: React.FormEvent<HTMLInputElement>
  ) => this.setState({ allowInsecureHttp: event.currentTarget.checked })

  private signIn = async () => {
    this.setState({ loading: true, error: null })
    try {
      const account = await signInToGitea(
        this.state.server,
        this.state.username,
        this.state.password,
        this.state.otp
      )
      try {
        await syncGiteaAuthorIfNeeded(account)
      } catch (error) {
        log.warn('Could not update the Git author from Gitea', error)
      }
      this.props.onDismissed()
    } catch (e) {
      const error = e instanceof Error ? e.message : 'Gitea sign in failed.'
      this.setState({ loading: false, error })
    }
  }
}
