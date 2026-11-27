import { IGiteaAccount, getGiteaAuthorEmail } from './gitea-account'
import { setGlobalConfigValue } from './git/config'

const authorAccountKey = 'giteam/gitea/author-account'

/** Set the global Git author once for each newly selected Gitea identity. */
export async function syncGiteaAuthorIfNeeded(
  account: IGiteaAccount,
  env?: { HOME: string }
): Promise<boolean> {
  const identity = JSON.stringify([account.server, account.login.toLowerCase()])
  if (localStorage.getItem(authorAccountKey) === identity) {
    return false
  }

  const email = await getGiteaAuthorEmail(account)
  if (email === null) {
    return false
  }

  await setGlobalConfigValue(
    'user.name',
    account.name.trim() || account.login,
    env
  )
  await setGlobalConfigValue('user.email', email, env)
  localStorage.setItem(authorAccountKey, identity)
  return true
}
