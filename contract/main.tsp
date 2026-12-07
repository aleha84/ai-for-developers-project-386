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
