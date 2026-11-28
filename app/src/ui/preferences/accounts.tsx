import * as React from 'react'
import { Button } from '../lib/button'
import { Row } from '../lib/row'
import { DialogContent } from '../dialog'
import {
  getGiteaAccounts,
  GiteaAccountsChangedEvent,
  IGiteaAccount,
  signOutGiteaAccount,
} from '../../lib/gitea-account'

interface IAccountsProps {
  readonly onGiteaSignIn: () => void
}

interface IAccountsState {
  readonly giteaAccounts: ReadonlyArray<IGiteaAccount>
}

export class Accounts extends React.Component<IAccountsProps, IAccountsState> {
  public constructor(props: IAccountsProps) {
    super(props)
    this.state = { giteaAccounts: getGiteaAccounts() }
  }

  public componentDidMount() {
    window.addEventListener(
      GiteaAccountsChangedEvent,
      this.refreshGiteaAccounts
    )
  }

  public componentWillUnmount() {
    window.removeEventListener(
      GiteaAccountsChangedEvent,
      this.refreshGiteaAccounts
    )
  }

  private refreshGiteaAccounts = () => {
    this.setState({ giteaAccounts: getGiteaAccounts() })
  }

  public render() {
    return (
      <DialogContent className="accounts-tab">
        <div className="accounts-section">
          <h2>Gitea</h2>
          {this.state.giteaAccounts.map(account => (
            <Row key={account.server} className="account-info">
              <div className="user-info-container">
                <div className="user-info">
                  <div className="name">{account.name}</div>
                  <div className="login">
                    @{account.login} · {new URL(account.server).host}
                  </div>
                </div>
              </div>
              <Button onClick={this.signOutGitea(account)}>Sign out</Button>
            </Row>
          ))}
          <Button onClick={this.props.onGiteaSignIn}>Add Gitea account</Button>
        </div>
      </DialogContent>
    )
  }

  private signOutGitea = (account: IGiteaAccount) => () => {
    signOutGiteaAccount(account).catch(e =>
      log.error('Could not remove Gitea credential', e)
    )
  }
}
