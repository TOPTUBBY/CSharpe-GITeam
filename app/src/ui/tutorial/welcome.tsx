import * as React from 'react'

import { encodePathAsUrl } from '../../lib/path'

const CodeImage = encodePathAsUrl(__dirname, 'static/code.svg')
const GiteamLogo = encodePathAsUrl(__dirname, 'static/giteam-logo.png')

export class TutorialWelcome extends React.Component {
  public render() {
    return (
      <div id="tutorial-welcome">
        <div className="header">
          <h1>Welcome to GITeam-Gitea Manager</h1>
          <p>
            Use this tutorial to get comfortable with Git and GITeam-Gitea
            Manager.
          </p>
        </div>
        <ul className="definitions">
          <li>
            <img src={CodeImage} alt="Html syntax icon" />
            <p>
              <strong>Git</strong> is the version control system.
            </p>
          </li>
          <li>
            <img src={GiteamLogo} alt="GITeam logo" />
            <p>
              <strong>Gitea or GitHub</strong> stores your code and helps you
              collaborate with others.
            </p>
          </li>
          <li>
            <img src={GiteamLogo} alt="GITeam logo" />
            <p>
              <strong>GITeam-Gitea Manager</strong> helps you work with your
              repositories locally.
            </p>
          </li>
        </ul>
      </div>
    )
  }
}
