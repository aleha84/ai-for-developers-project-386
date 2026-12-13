import { useEffect, useRef, useState, type FormEvent, type KeyboardEvent } from 'react'
import {
  createMeetingType,
  type CreateMeetingTypeRequestDurationMinutes,
  type MeetingType,
} from '../api/generated/call-calendar'

const DURATIONS = [15, 30, 45, 60, 90] as const
const MAX_TITLE_LENGTH = 100
const MAX_DESCRIPTION_LENGTH = 500
const MINIMUM_SUBMIT_MS = 500

const FIELD_MESSAGES = {
  title: 'Название: от 3 до 100 символов.',
  description: 'Описание: не длиннее 500 символов.',
  durationMinutes: 'Длительность: 15, 30, 45, 60 или 90 минут.',
} as const

const FALLBACK_ERROR = 'Не удалось создать тип встречи. Попробуйте ещё раз.'

type FieldName = keyof typeof FIELD_MESSAGES
type FieldErrors = Partial<Record<FieldName, string>>

type CreateMeetingTypeFormProps = {
  onCreated: (meetingType: MeetingType) => void
  onCancel: () => void
}

function validate(
  title: string,
  description: string,
  duration: string,
): FieldErrors {
  const errors: FieldErrors = {}
  const trimmedTitle = title.trim()

  if (trimmedTitle.length < 3 || trimmedTitle.length > MAX_TITLE_LENGTH) {
    errors.title = FIELD_MESSAGES.title
  }

  if (description.trim().length > MAX_DESCRIPTION_LENGTH) {
    errors.description = FIELD_MESSAGES.description
  }

  if (!DURATIONS.some((value) => String(value) === duration)) {
    errors.durationMinutes = FIELD_MESSAGES.durationMinutes
  }

  return errors
}

function waitForMinimumSubmit(startedAt: number) {
  const remaining = MINIMUM_SUBMIT_MS - (Date.now() - startedAt)

  return remaining > 0
    ? new Promise((resolve) => setTimeout(resolve, remaining))
    : Promise.resolve()
}

function problemDetail(data: { detail?: string }) {
  const detail = data.detail?.trim()

  return detail ? detail : undefined
}

export function CreateMeetingTypeForm({
  onCreated,
  onCancel,
}: CreateMeetingTypeFormProps) {
  const [title, setTitle] = useState('')
  const [description, setDescription] = useState('')
  const [duration, setDuration] = useState('')
  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({})
  const [generalError, setGeneralError] = useState<string>()
  const [submitting, setSubmitting] = useState(false)
  const titleRef = useRef<HTMLInputElement>(null)

  useEffect(() => {
    titleRef.current?.focus()
  }, [])

  function changeField(field: FieldName, value: string) {
    if (field === 'title') {
      setTitle(value)
    } else if (field === 'description') {
      setDescription(value)
    } else {
      setDuration(value)
    }

    if (fieldErrors[field]) {
      setFieldErrors((current) => ({ ...current, [field]: undefined }))
    }
  }

  function handleKeyDown(event: KeyboardEvent<HTMLDivElement>) {
    if (event.key === 'Escape' && !submitting) {
      event.preventDefault()
      onCancel()
    }
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()

    if (submitting) {
      return
    }

    setGeneralError(undefined)
    const errors = validate(title, description, duration)
    setFieldErrors(errors)

    if (Object.keys(errors).length > 0) {
      return
    }

    const startedAt = Date.now()
    setSubmitting(true)

    try {
      const response = await createMeetingType({
        title: title.trim(),
        description: description.trim() === '' ? undefined : description.trim(),
        durationMinutes: Number(duration) as CreateMeetingTypeRequestDurationMinutes,
      })

      await waitForMinimumSubmit(startedAt)

      if (response.status === 201) {
        setTitle('')
        setDescription('')
        setDuration('')
        setFieldErrors({})
        onCreated(response.data)
        return
      }

      if (response.status === 409) {
        setFieldErrors({
          title: problemDetail(response.data) ?? FIELD_MESSAGES.title,
        })
        return
      }

      if (
        response.status === 400 &&
        'errors' in response.data &&
        response.data.errors
      ) {
        const nextFieldErrors: FieldErrors = {}
        const generalMessages: string[] = []

        for (const error of response.data.errors) {
          if (error.field && error.field in FIELD_MESSAGES) {
            nextFieldErrors[error.field as FieldName] = error.message
          } else {
            generalMessages.push(error.message)
          }
        }

        setFieldErrors(nextFieldErrors)

        if (generalMessages.length > 0) {
          setGeneralError(generalMessages.join(' '))
        } else if (Object.keys(nextFieldErrors).length === 0) {
          setGeneralError(problemDetail(response.data) ?? FALLBACK_ERROR)
        }

        return
      }

      setGeneralError(problemDetail(response.data) ?? FALLBACK_ERROR)
    } catch {
      await waitForMinimumSubmit(startedAt)
      setGeneralError(FALLBACK_ERROR)
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <div className="meeting-type-form" onKeyDown={handleKeyDown}>
      {generalError && (
        <div className="form-error" role="alert">
          {generalError}
        </div>
      )}

      <form
        className="meeting-type-form__form"
        onSubmit={handleSubmit}
        noValidate
      >
        <div className="form-field">
          <label htmlFor="meeting-type-title">Название</label>
          <input
            ref={titleRef}
            id="meeting-type-title"
            type="text"
            maxLength={MAX_TITLE_LENGTH}
            value={title}
            disabled={submitting}
            aria-invalid={fieldErrors.title ? true : undefined}
            aria-describedby={
              fieldErrors.title ? 'meeting-type-title-error' : undefined
            }
            onChange={(event) => changeField('title', event.target.value)}
          />
          {fieldErrors.title && (
            <p className="form-field__error" id="meeting-type-title-error">
              {fieldErrors.title}
            </p>
          )}
        </div>

        <div className="form-field">
          <label htmlFor="meeting-type-description">Описание</label>
          <textarea
            id="meeting-type-description"
            rows={3}
            maxLength={MAX_DESCRIPTION_LENGTH}
            value={description}
            disabled={submitting}
            aria-invalid={fieldErrors.description ? true : undefined}
            aria-describedby={
              fieldErrors.description
                ? 'meeting-type-description-error'
                : undefined
            }
            onChange={(event) => changeField('description', event.target.value)}
          />
          {fieldErrors.description && (
            <p className="form-field__error" id="meeting-type-description-error">
              {fieldErrors.description}
            </p>
          )}
        </div>

        <div className="form-field">
          <label htmlFor="meeting-type-duration">Длительность</label>
          <select
            id="meeting-type-duration"
            value={duration}
            disabled={submitting}
            aria-invalid={fieldErrors.durationMinutes ? true : undefined}
            aria-describedby={
              fieldErrors.durationMinutes
                ? 'meeting-type-duration-error'
                : undefined
            }
            onChange={(event) => changeField('durationMinutes', event.target.value)}
          >
            <option value="">Выберите длительность</option>
            {DURATIONS.map((minutes) => (
              <option key={minutes} value={minutes}>
                {minutes} минут
              </option>
            ))}
          </select>
          {fieldErrors.durationMinutes && (
            <p className="form-field__error" id="meeting-type-duration-error">
              {fieldErrors.durationMinutes}
            </p>
          )}
        </div>

        <div className="meeting-type-form__actions">
          <button className="button" type="submit" disabled={submitting}>
            {submitting ? 'Создаём…' : 'Создать'}
          </button>
          <button
            className="button button--ghost"
            type="button"
            disabled={submitting}
            onClick={onCancel}
          >
            Отмена
          </button>
        </div>
      </form>
    </div>
  )
}
