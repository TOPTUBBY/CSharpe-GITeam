import * as React from 'react'
import { Dialog, DialogContent, DialogError, DialogFooter } from '../dialog'
import { OkCancelButtonGroup } from '../dialog/ok-cancel-button-group'
import { Row } from '../lib/row'
import { TextBox } from '../lib/text-box'
import { PasswordTextBox } from '../lib/password-text-box'
import { DefaultGiteaServer, signInToGitea } from '../../lib/gitea-account'
import { syncGiteaAuthorIfNeeded } from '../../lib/gitea-author'

interface IGiteaSignInProps {
  readonly onDismissed: () => void
}

interface IGiteaSignInState {
  readonly server: string
  readonly username: string
  readonly password: string
  readonly otp: string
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
      loading: false,
      error: null,
    }
  }

  public render() {
    const { server, username, password, otp, loading, error } = this.state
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
          <p>
            Sign in with your Gitea account. You can also keep a GitHub account
            signed in at the same time.
          </p>
          <Row>
            <TextBox
              label="Gitea server"
              value={server}
              onValueChanged={this.onServerChanged}
              autoFocus={true}
            />
          </Row>
          <Row>
            <TextBox
              label="Username"
              value={username}
              onValueChanged={this.onUsernameChanged}
            />
          </Row>
          <Row>
            <PasswordTextBox
              label="Password or access token"
              value={password}
              onValueChanged={this.onPasswordChanged}
            />
          </Row>
          <Row>
            <TextBox
              label="Two-factor code (if required)"
              value={otp}
              onValueChanged={this.onOtpChanged}
            />
          </Row>
          {server.startsWith('http://') && (
            <p>
              This server uses HTTP. Your credentials can be read by anyone who
              can observe the network traffic.
            </p>
          )}
        </DialogContent>
        <DialogFooter>
          <OkCancelButtonGroup
            okButtonText="Sign in"
            okButtonDisabled={
              loading ||
              server.trim().length === 0 ||
              username.trim().length === 0 ||
              password.length === 0
            }
          />
        </DialogFooter>
      </Dialog>
    )
  }

  private onServerChanged = (server: string) => this.setState({ server })
  private onUsernameChanged = (username: string) => this.setState({ username })
  private onPasswordChanged = (password: string) => this.setState({ password })
  private onOtpChanged = (otp: string) => this.setState({ otp })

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
