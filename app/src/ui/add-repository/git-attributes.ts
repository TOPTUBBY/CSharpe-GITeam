import { writeFile } from 'fs/promises'
import { join } from 'path'

export type GitAttributesMode = 'preserve' | 'lf'

/**
 * Write the .gitattributes file to the given repository.
 *
 * Preserve file bytes by default, or normalize detected text to LF when chosen.
 */
export async function writeGitAttributes(
  path: string,
  mode: GitAttributesMode = 'preserve'
): Promise<void> {
  const fullPath = join(path, '.gitattributes')
  const contents =
    mode === 'lf'
      ? '# Normalize text files to LF on add and checkout\n* text=auto eol=lf\n'
      : '# Preserve file bytes on add and checkout\n* -text\n'
  await writeFile(fullPath, contents)
}
