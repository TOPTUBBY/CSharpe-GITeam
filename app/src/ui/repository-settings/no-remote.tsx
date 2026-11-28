import * as React from 'react'
import { CallToAction } from '../lib/call-to-action'

interface INoRemoteProps {
  /** The function to call when the users chooses to publish. */
  readonly onPublish: () => void
}

/** The component for when a repository has no remote. */
export class NoRemote extends React.Component<INoRemoteProps, {}> {
  public render() {
    return (
      <CallToAction actionTitle="Publish" onAction={this.props.onPublish}>
        <div className="no-remote-publish-message">
          Publish your repository to Gitea.
        </div>
      </CallToAction>
    )
  }
}
