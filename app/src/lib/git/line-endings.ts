import { Repository } from '../../models/repository'
import { removeConfigValue, setConfigValue } from './config'

export type AutoCRLFMode = 'false' | 'input' | 'true'
export type RepositoryAutoCRLFMode = AutoCRLFMode | 'inherit'

const cloneAutoCRLFKey = 'giteam/clone-autocrlf'

export function getCloneAutoCRLFMode(): AutoCRLFMode {
  const value = localStorage.getItem(cloneAutoCRLFKey)
  return value === 'true' || value === 'input' ? value : 'false'
}

export function setCloneAutoCRLFMode(mode: AutoCRLFMode): void {
  localStorage.setItem(cloneAutoCRLFKey, mode)
}

export async function setRepositoryAutoCRLFMode(
  repository: Repository,
  mode: RepositoryAutoCRLFMode
): Promise<void> {
  if (mode === 'inherit') {
    await removeConfigValue(repository, 'core.autocrlf')
  } else {
    await setConfigValue(repository, 'core.autocrlf', mode)
  }
}
