import { formatError } from './format-error'
import { sanitizeLogMessage } from './sanitize-log-message'

export function formatLogMessage(message: string, error?: Error) {
  return error ? formatError(error, message) : sanitizeLogMessage(message)
}
