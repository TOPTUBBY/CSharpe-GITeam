import {
  deleteGenericCredential,
  setGenericCredential,
} from './generic-git-auth'

export const DefaultGiteaServer = 'http://10.216.159.44:8008'
export const GiteaAccountsChangedEvent = 'giteam-gitea-accounts-changed'

const storageKey = 'giteam/gitea/accounts'

export interface IGiteaAccount {
  readonly server: string
  readonly login: string
  readonly name: string
}

export function normalizeGiteaServer(value: string): string {
  const url = new URL(value.trim())
  if (
    (url.protocol !== 'http:' && url.protocol !== 'https:') ||
    url.username !== '' ||
    url.password !== '' ||
    url.pathname !== '/' ||
    url.search !== '' ||
    url.hash !== ''
  ) {
    throw new Error(
      'Enter a Gitea server URL such as http://10.216.159.44:8008'
    )
  }
  return url.origin
}

export function getGiteaAccounts(): ReadonlyArray<IGiteaAccount> {
  const raw = localStorage.getItem(storageKey)
  if (raw === null) {
    return []
  }

  try {
    const value: unknown = JSON.parse(raw)
    if (!Array.isArray(value)) {
      return []
    }
    return value.filter(
      (item): item is IGiteaAccount =>
        typeof item === 'object' &&
        item !== null &&
        typeof item.server === 'string' &&
        typeof item.login === 'string' &&
        typeof item.name === 'string'
    )
  } catch {
    return []
  }
}

export function getGiteaAccountForOrigin(
  url: string
): IGiteaAccount | undefined {
  const origin = new URL(url).origin
  return getGiteaAccounts().find(account => account.server === origin)
}

function emitAccountsChanged() {
  window.dispatchEvent(new window.Event(GiteaAccountsChangedEvent))
}

export async function signOutGiteaAccount(account: IGiteaAccount) {
  await deleteGenericCredential(`${account.server}/`, account.login)
  localStorage.setItem(
    storageKey,
    JSON.stringify(
      getGiteaAccounts().filter(existing => existing.server !== account.server)
    )
  )
  emitAccountsChanged()
}

export async function signInToGitea(
  serverURL: string,
  login: string,
  password: string,
  otp: string
): Promise<IGiteaAccount> {
  const server = normalizeGiteaServer(serverURL)
  const username = login.trim()
  if (username.length === 0 || password.length === 0) {
    throw new Error('Enter your Gitea username and password or access token.')
  }

  const encoded = new TextEncoder().encode(`${username}:${password}`)
  const basic = btoa(
    Array.from(encoded, byte => String.fromCharCode(byte)).join('')
  )
  const headers: Record<string, string> = {
    Accept: 'application/json',
    Authorization: `Basic ${basic}`,
  }
  if (otp.trim().length > 0) {
    headers['X-Gitea-OTP'] = otp.trim()
  }

  const url = `${server}/api/v1/user`
  const options: RequestInit = {
    method: 'GET',
    headers,
    cache: 'no-store',
    redirect: 'error',
  }
  let response = await fetch(url, options)
  if (response.status === 401 && otp.trim().length === 0) {
    response = await fetch(url, {
      ...options,
      headers: {
        Accept: 'application/json',
        Authorization: `token ${password}`,
      },
    })
  }
  if (!response.ok) {
    throw new Error(`Gitea sign in failed (HTTP ${response.status}).`)
  }

  const user: unknown = await response.json()
  if (
    typeof user !== 'object' ||
    user === null ||
    !('login' in user) ||
    typeof user.login !== 'string' ||
    user.login.toLowerCase() !== username.toLowerCase()
  ) {
    throw new Error('Gitea returned a different user than the one entered.')
  }

  const name =
    'full_name' in user && typeof user.full_name === 'string'
      ? user.full_name || user.login
      : user.login
  const account = { server, login: user.login, name }
  await setGenericCredential(`${server}/`, account.login, password)
  localStorage.setItem(
    storageKey,
    JSON.stringify([
      ...getGiteaAccounts().filter(existing => existing.server !== server),
      account,
    ])
  )
  emitAccountsChanged()
  return account
}
