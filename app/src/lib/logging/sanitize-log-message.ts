const redacted = '[REDACTED]'

/** Remove credentials and common secret values before diagnostics are emitted. */
export function sanitizeLogMessage(message: string): string {
  return message
    .replace(
      /\b(https?):\/\/[^\s/@:]+:[^\s/@]+@/giu,
      (_match, protocol: string) => `${protocol}://${redacted}@`
    )
    .replace(
      /(authorization\s*[:=]\s*)(?:(?:basic|bearer|token)\s+)?[^\s,;]+/giu,
      `$1${redacted}`
    )
    .replace(
      /\b(password|passwd|token|access_token|api_token|client_secret|refresh_token|private_token)(["']?\s*[:=]\s*)(["']?)([^&\s,;"'}]+)(["']?)/giu,
      (_match, key: string, separator: string, quote: string) =>
        `${key}${separator}${quote}${redacted}${quote}`
    )
}
