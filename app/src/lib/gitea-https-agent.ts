import * as https from 'https'
import * as tls from 'tls'

type CertificateSource = 'default' | 'system'

// Electron uses Node 24, whose CA APIs are newer than our @types/node version.
const getCACertificates = (
  tls as typeof tls & {
    getCACertificates(source: CertificateSource): ReadonlyArray<string>
  }
).getCACertificates

/** Trust Windows CA certificates in addition to Node's defaults for Gitea. */
export function createGiteaHttpsAgent(
  windows: boolean,
  readCertificates: (
    source: CertificateSource
  ) => ReadonlyArray<string> = getCACertificates
): https.Agent | undefined {
  if (!windows) {
    return undefined
  }

  const certificates = new Set([
    ...readCertificates('default'),
    ...readCertificates('system'),
  ])
  return new https.Agent({ ca: [...certificates] })
}
