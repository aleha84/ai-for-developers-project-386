import "@typespec/http";
import "@typespec/openapi";
import "@typespec/openapi3";

using TypeSpec.Http;
using TypeSpec.OpenAPI;

@service(#{ title: "Call Calendar API" })
@info(#{ version: "0.1.0" })
@server("http://localhost:5000", "Local development")
namespace CallCalendar;

/** Health check response. */
model HealthResponse {
  /** Service status. */
  status: string;
}

/** Check that the API is up and running. */
@route("/health")
@get
op getHealth(): HealthResponse;

/** A meeting type offered to guests. */
model MeetingType {
  /** Server-assigned identifier. */
  @format("uuid")
  id: string;

  /** Meeting type title. */
  title: string;

  /** Meeting duration in minutes. */
  durationMinutes: 15 | 30 | 45 | 60 | 90;

  /** Optional meeting type description. */
  description?: string;
}

/** Booking window: 14 Moscow calendar days in ascending order, the first one is today. */
model BookingWindow is plainDate[];

/** Request body for creating a meeting type. */
model CreateMeetingTypeRequest {
  /** Meeting type title, trimmed to 3-100 characters. */
  title: string;

  /** Optional description, trimmed to at most 500 characters. */
  description?: string;

  /** Meeting duration in minutes. */
  durationMinutes: 15 | 30 | 45 | 60 | 90;
}

/** A single validation error. */
model ProblemError {
  /** Request field in camelCase. */
  field?: string;

  /** Human-readable message. */
  message: string;
}

/** RFC 9457 problem details envelope. */
@error
@mediaTypeHint("application/problem+json")
model ProblemDetails {
  /** Relative problem type reference. */
  type: string;

  /** Stable short title for the error code. */
  title: string;

  /** HTTP status code. */
  status: int32;

  /** Safe human-readable explanation. */
  detail: string;

  /** Request path without the query string. */
  instance: string;

  /** W3C trace identifier. */
  traceId: string;

  /** Machine-readable error code. */
  code: string;
}

/** Validation failed for one or more request fields. */
@error
model ValidationProblemDetails extends ProblemDetails {
  @statusCode _: 400;

  /** Field-level validation errors. */
  errors: ProblemError[];
}

/** The request body could not be read. */
@error
model InvalidRequestProblemDetails extends ProblemDetails {
  @statusCode _: 400;
}

/** A meeting type with the same title already exists. */
@error
model MeetingTypeTitleTakenProblemDetails extends ProblemDetails {
  @statusCode _: 409;
}

/** The request content type is not supported. */
@error
model UnsupportedMediaTypeProblemDetails extends ProblemDetails {
  @statusCode _: 415;
}

/** An unexpected server error occurred. */
@error
model InternalErrorProblemDetails extends ProblemDetails {
  @statusCode _: 500;
}

/** Response returned after a meeting type is created. */
model MeetingTypeCreatedResponse {
  @statusCode _: 201;

  /** Relative location of the meeting type collection. */
  @header
  location: string;

  @body
  body: MeetingType;
}

/** List active meeting types. */
@route("/api/meeting-types")
@get
op listMeetingTypes(): MeetingType[] | InternalErrorProblemDetails;

/** Get the booking window: 14 Moscow calendar days, the first one is today. */
@route("/api/booking-window")
@get
op getBookingWindow(): BookingWindow | InternalErrorProblemDetails;

/** Create a meeting type. */
@route("/api/admin/meeting-types")
@post
op createMeetingType(
  @body request: CreateMeetingTypeRequest,
): MeetingTypeCreatedResponse | ValidationProblemDetails | InvalidRequestProblemDetails | MeetingTypeTitleTakenProblemDetails | UnsupportedMediaTypeProblemDetails | InternalErrorProblemDetails;
