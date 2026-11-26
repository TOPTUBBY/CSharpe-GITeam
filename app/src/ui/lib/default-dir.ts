import * as Path from 'path'
import { getDocumentsPath } from './app-proxy'

const localStorageKey = 'last-clone-location'
const giteaStorageKey = 'last-gitea-clone-location'

export type CloneService = 'github' | 'gitea'

/** The path to the default directory. */
export async function getDefaultDir(
  service: CloneService = 'github'
): Promise<string> {
  if (service === 'gitea') {
    const savedPath = localStorage.getItem(giteaStorageKey)
    if (savedPath) {
      return savedPath
    }
    const documentsPath = await getDocumentsPath()
    if (documentsPath) {
      return Path.join(documentsPath, 'Gitea')
    }
    const githubPath = localStorage.getItem(localStorageKey)
    if (githubPath) {
      return Path.join(Path.dirname(githubPath), 'Gitea')
    }
    throw new Error('Unable to find the Documents folder for Gitea clones.')
  }
  return (
    localStorage.getItem(localStorageKey) ||
    Path.join(await getDocumentsPath(), 'GitHub')
  )
}

export function setDefaultDir(path: string, service: CloneService = 'github') {
  localStorage.setItem(
    service === 'gitea' ? giteaStorageKey : localStorageKey,
    path
  )
}
