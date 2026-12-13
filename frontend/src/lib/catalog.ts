import {
  listMeetingTypes,
  type MeetingType,
  type listMeetingTypesResponse,
} from '../api/generated/call-calendar'

export type CatalogState =
  | { status: 'loading' }
  | { status: 'ready'; items: MeetingType[] }
  | { status: 'error' }

export function formatDuration(minutes: number) {
  return `${minutes} минут`
}

export function toCatalogState(response: listMeetingTypesResponse): CatalogState {
  return response.status === 200
    ? { status: 'ready', items: response.data }
    : { status: 'error' }
}

export async function loadCatalogState(): Promise<CatalogState> {
  try {
    return toCatalogState(await listMeetingTypes())
  } catch {
    return { status: 'error' }
  }
}
