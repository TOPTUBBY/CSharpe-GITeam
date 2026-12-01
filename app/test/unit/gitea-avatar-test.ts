import assert from 'node:assert/strict'
import { describe, it } from 'node:test'
import { getAvatarUrlCandidates } from '../../src/ui/lib/avatar'

describe('Gitea commit avatar', () => {
  const author = {
    name: 'Alice',
    email: 'alice@company.test',
    endpoint: null,
  }

  it('loads the selected Gitea avatar without contacting GitHub', () => {
    assert.deepEqual(
      getAvatarUrlCandidates(
        {
          ...author,
          avatarURL: 'https://gitea.company.test/avatars/alice.png',
        },
        undefined
      ),
      ['https://gitea.company.test/avatars/alice.png?s=64']
    )
  })

  it('shows the default icon when no Gitea avatar matches', () => {
    assert.deepEqual(
      getAvatarUrlCandidates({ ...author, avatarURL: undefined }, undefined),
      []
    )
  })
})
