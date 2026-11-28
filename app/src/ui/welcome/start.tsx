import * as React from 'react'
import { WelcomeStep } from './welcome'
import { LinkButton } from '../lib/link-button'
import { Dispatcher } from '../dispatcher'
import { Button } from '../lib/button'
import { PopupType } from '../../models/popup'

interface IStartProps {
  readonly advance: (step: WelcomeStep) => void
  readonly dispatcher: Dispatcher
}

/** The first step of the Welcome flow. */
export class Start extends React.Component<IStartProps, {}> {
  public render() {
    return (
      <section
        id="start"
        aria-label="Welcome to GITeam-Gitea Manager"
        aria-describedby="start-description"
      >
        <div className="start-content">
          <h1 className="welcome-title">
            Welcome to <span>GITeam-Gitea Manager</span>
          </h1>
          <p id="start-description" className="welcome-text">
            Sign in to your organization's Gitea server to get started.
          </p>

          <div className="welcome-main-buttons">
            <Button onClick={this.signInToGitea} autoFocus={true}>
              Sign in to Gitea
            </Button>
          </div>
          <div className="skip-action-container">
            <LinkButton className="skip-button" onClick={this.skip}>
              Skip this step
            </LinkButton>
          </div>
        </div>
      </section>
    )
  }

  private signInToGitea = () => {
    this.props.dispatcher.showPopup({ type: PopupType.GiteaSignIn })
  }

  private skip = () => {
    this.props.advance(WelcomeStep.ConfigureGit)
  }
}
