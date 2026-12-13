import type { ProblemError } from '../api/generated/call-calendar'

export type FieldErrorPartition<Field extends string> = {
  fieldErrors: Partial<Record<Field, string>>
  generalMessages: string[]
}

/** Безопасный `detail` из RFC 9457: пустой или пробельный текст не показываем. */
export function problemDetail(data: { detail?: string }) {
  const detail = data.detail?.trim()

  return detail ? detail : undefined
}

/** Раскладывает `errors[]` на ошибки известных полей и общие сообщения. */
export function partitionFieldErrors<Field extends string>(
  errors: readonly ProblemError[],
  isKnownField: (field: string) => field is Field,
): FieldErrorPartition<Field> {
  const fieldErrors: Partial<Record<Field, string>> = {}
  const generalMessages: string[] = []

  for (const error of errors) {
    if (error.field !== undefined && isKnownField(error.field)) {
      fieldErrors[error.field] = error.message
    } else {
      generalMessages.push(error.message)
    }
  }

  return { fieldErrors, generalMessages }
}
