const repository = 'TOPTUBBY/CSharpe-GITeam'

/** Build an immutable installer icon URL for the source commit being packaged. */
export function getWindowsInstallerIconUrl(commit: string): string {
  const normalized = commit.trim()
  if (!/^[0-9a-f]{40,64}$/i.test(normalized)) {
    throw new Error('A full Git commit ID is required for the installer icon.')
  }

  return `https://raw.githubusercontent.com/${repository}/${normalized}/app/static/logos/prod/icon-logo.ico`
}
