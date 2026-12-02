import {
  deleteGenericCredential,
  getGenericPassword,
  setGenericCredential,
} from './generic-git-auth'
import * as http from 'http'
import * as https from 'https'
import { createGiteaHttpsAgent } from './gitea-https-agent'

export const DefaultGiteaServer = 'http://10.216.159.44:8008'
export const GiteaAccountsChangedEvent = 'giteam-gitea-accounts-changed'

const storageKey = 'giteam/gitea/accounts'
let windowsHttpsAgent: https.Agent | undefined

const giteaIdentifierPattern = /^[\p{L}\p{N}_][\p{L}\p{N}._-]{0,99}$/u

function validateGiteaIdentifier(value: string, label: string): string {
  if (
    value !== value.trim() ||
    !giteaIdentifierPattern.test(value) ||
    value.includes('..')
  ) {
    throw new Error(
      `Enter a valid Gitea ${label} using letters, numbers, dots, dashes, or underscores.`
    )
  }
  return value
}

/** Return whether signing in would send credentials over unencrypted HTTP. */
export function isInsecureGiteaServer(value: string): boolean {
  try {
    return new URL(value.trim()).protocol === 'http:'
  } catch {
    return false
  }
}

export interface IGiteaAccount {
  readonly server: string
  readonly login: string
  readonly name: string
}

export interface IGiteaRepository {
  readonly fullName: string
  readonly cloneURL: string
  readonly defaultBranch?: string
}

export interface IGiteaOrganization {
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

function requestGiteaPath(
  server: string,
  path: string,
  authorization: string,
  otp: string,
  method = 'GET',
  body?: object
): Promise<{ status: number; body: string }> {
  const url = new URL(path, `${server}/`)
  if (url.origin !== server) {
    throw new Error('Gitea API request changed server origin.')
  }
  const client = url.protocol === 'https:' ? https : http
  const agent =
    url.protocol === 'https:' && __WIN32__
      ? (windowsHttpsAgent ??= createGiteaHttpsAgent(true))
      : undefined
  const headers: Record<string, string> = {
    Accept: 'application/json',
    Authorization: authorization,
  }
  if (otp.length > 0) {
    headers['X-Gitea-OTP'] = otp
  }
  if (body !== undefined) {
    headers['Content-Type'] = 'application/json'
  }

  return new Promise((resolve, reject) => {
    const request = client.request(
      url,
      { method, headers, timeout: 15000, agent },
      response => {
        const chunks: Buffer[] = []
        let size = 0
        response.on('data', (chunk: Buffer) => {
          size += chunk.length
          if (size > 8 * 1024 * 1024) {
            request.destroy(new Error('Gitea response is too large.'))
            return
          }
          chunks.push(chunk)
        })
        response.on('error', reject)
        response.on('end', () =>
          resolve({
            status: response.statusCode ?? 0,
            body: Buffer.concat(chunks).toString('utf8'),
          })
        )
      }
    )
    request.on('timeout', () => request.destroy(new Error('Gitea timed out.')))
    request.on('error', reject)
    request.end(body === undefined ? undefined : JSON.stringify(body))
  })
}

async function requestWithCredential(
  account: IGiteaAccount,
  password: string,
  path: string,
  method = 'GET',
  body?: object
) {
  const basic = Buffer.from(`${account.login}:${password}`, 'utf8').toString(
    'base64'
  )
  let response = await requestGiteaPath(
    account.server,
    path,
    `Basic ${basic}`,
    '',
    method,
    body
  )
  if (response.status === 401) {
    response = await requestGiteaPath(
      account.server,
      path,
      `token ${password}`,
      '',
      method,
      body
    )
  }
  if (response.status !== 200 && response.status !== 201) {
    throw new Error(`Gitea API failed (HTTP ${response.status}).`)
  }
  return JSON.parse(response.body) as unknown
}

/** List all organizations visible to the signed-in Gitea account. */
export async function listGiteaOrganizations(
  account: IGiteaAccount
): Promise<ReadonlyArray<IGiteaOrganization>> {
  const password = await getGenericPassword(`${account.server}/`, account.login)
  if (password === null) {
    throw new Error('Gitea credential is missing. Sign in again.')
  }
  const organizations = new Map<string, IGiteaOrganization>()
  const limit = 50
  for (let page = 1; page <= 100; page++) {
    const result = await requestWithCredential(
      account,
      password,
      `/api/v1/user/orgs?limit=${limit}&page=${page}`
    )
    if (!Array.isArray(result)) {
      throw new Error('Gitea returned an invalid organization list.')
    }
    for (const item of result) {
      if (
        typeof item !== 'object' ||
        item === null ||
        !('username' in item) ||
        typeof item.username !== 'string' ||
        item.username.length === 0
      ) {
        continue
      }
      organizations.set(item.username, {
        login: item.username,
        name:
          'full_name' in item && typeof item.full_name === 'string'
            ? item.full_name || item.username
            : item.username,
      })
    }
    if (result.length < limit) {
      break
    }
  }
  return [...organizations.values()].sort((a, b) =>
    a.login.localeCompare(b.login)
  )
}

/** Create a personal or organization repository and return its HTTP clone URL. */
export async function createGiteaRepository(
  account: IGiteaAccount,
  name: string,
  description: string,
  private_: boolean,
  organization: string | null = null
): Promise<string> {
  const repositoryName = validateGiteaIdentifier(name, 'repository name')
  const owner = validateGiteaIdentifier(
    organization ?? account.login,
    organization === null ? 'account name' : 'organization'
  )
  const password = await getGenericPassword(`${account.server}/`, account.login)
  if (password === null) {
    throw new Error('Gitea credential is missing. Sign in again.')
  }
  const result = await requestWithCredential(
    account,
    password,
    organization === null
      ? '/api/v1/user/repos'
      : `/api/v1/orgs/${encodeURIComponent(owner)}/repos`,
    'POST',
    { name: repositoryName, description, private: private_ }
  )
  if (
    typeof result !== 'object' ||
    result === null ||
    !('clone_url' in result) ||
    typeof result.clone_url !== 'string'
  ) {
    throw new Error('Gitea returned an invalid clone URL.')
  }
  let advertisedURL: URL
  try {
    advertisedURL = new URL(result.clone_url)
    if (
      (advertisedURL.protocol !== 'http:' &&
        advertisedURL.protocol !== 'https:') ||
      advertisedURL.username !== '' ||
      advertisedURL.password !== '' ||
      advertisedURL.search !== '' ||
      advertisedURL.hash !== '' ||
      decodeURIComponent(advertisedURL.pathname) !==
        `/${owner}/${repositoryName}.git`
    ) {
      throw new Error('Unsafe clone URL')
    }
  } catch {
    throw new Error('Gitea returned an invalid clone URL.')
  }
  return `${account.server}${advertisedURL.pathname}`
}

/** Read the signed-in user's commit email, including older saved accounts. */
export async function getGiteaAuthorEmail(
  account: IGiteaAccount
): Promise<string | null> {
  const password = await getGenericPassword(`${account.server}/`, account.login)
  if (password === null) {
    return null
  }
  const user = await requestWithCredential(account, password, '/api/v1/user')
  if (
    typeof user !== 'object' ||
    user === null ||
    !('email' in user) ||
    typeof user.email !== 'string'
  ) {
    return null
  }
  return user.email.trim() || null
}

/** Return the signed-in user's avatar only when they are the commit author. */
export async function getGiteaAvatarForAuthor(
  account: IGiteaAccount,
  authorEmail: string
): Promise<string | null> {
  const password = await getGenericPassword(`${account.server}/`, account.login)
  if (password === null) {
    return null
  }

  const user = await requestWithCredential(account, password, '/api/v1/user')
  if (
    typeof user !== 'object' ||
    user === null ||
    !('login' in user) ||
    typeof user.login !== 'string' ||
    user.login.toLowerCase() !== account.login.toLowerCase() ||
    !('email' in user) ||
    typeof user.email !== 'string' ||
    user.email.trim().toLowerCase() !== authorEmail.trim().toLowerCase() ||
    !('avatar_url' in user) ||
    typeof user.avatar_url !== 'string' ||
    user.avatar_url.length === 0
  ) {
    return null
  }

  try {
    const avatar = new URL(user.avatar_url, `${account.server}/`)
    return avatar.origin === account.server &&
      avatar.username === '' &&
      avatar.password === ''
      ? avatar.toString()
      : null
  } catch {
    return null
  }
}

/** List repositories owned by or contributed to by the signed-in user. */
export async function listGiteaRepositories(
  account: IGiteaAccount
): Promise<ReadonlyArray<IGiteaRepository>> {
  const password = await getGenericPassword(`${account.server}/`, account.login)
  if (password === null) {
    throw new Error('Gitea credential is missing. Sign in again.')
  }

  const user = await requestWithCredential(account, password, '/api/v1/user')
  if (
    typeof user !== 'object' ||
    user === null ||
    !('id' in user) ||
    typeof user.id !== 'number'
  ) {
    throw new Error('Gitea returned an invalid user ID.')
  }

  const repositories = new Map<string, IGiteaRepository>()
  const limit = 50
  for (let page = 1; page <= 100; page++) {
    const result = await requestWithCredential(
      account,
      password,
      `/api/v1/repos/search?uid=${user.id}&private=true&limit=${limit}&page=${page}`
    )
    if (
      typeof result !== 'object' ||
      result === null ||
      !('data' in result) ||
      !Array.isArray(result.data)
    ) {
      throw new Error('Gitea returned an invalid repository list.')
    }

    for (const item of result.data) {
      if (
        typeof item !== 'object' ||
        item === null ||
        typeof item.full_name !== 'string' ||
        typeof item.clone_url !== 'string'
      ) {
        continue
      }
      const advertisedURL = new URL(item.clone_url)
      if (
        advertisedURL.protocol !== 'http:' &&
        advertisedURL.protocol !== 'https:'
      ) {
        continue
      }
      repositories.set(item.full_name, {
        fullName: item.full_name,
        cloneURL: `${account.server}${advertisedURL.pathname}`,
        defaultBranch:
          typeof item.default_branch === 'string'
            ? item.default_branch
            : undefined,
      })
    }

    if (result.data.length < limit) {
      break
    }
  }
  return [...repositories.values()].sort((a, b) =>
    a.fullName.localeCompare(b.fullName)
  )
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

  const code = otp.trim()
  const basic = Buffer.from(`${username}:${password}`, 'utf8').toString(
    'base64'
  )
  let response = await requestGiteaPath(
    server,
    '/api/v1/user',
    `Basic ${basic}`,
    code
  )
  if (response.status === 401 && code.length === 0) {
    response = await requestGiteaPath(
      server,
      '/api/v1/user',
      `token ${password}`,
      ''
    )
  }
  if (response.status !== 200) {
    throw new Error(`Gitea sign in failed (HTTP ${response.status}).`)
  }

  const user: unknown = JSON.parse(response.body)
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
