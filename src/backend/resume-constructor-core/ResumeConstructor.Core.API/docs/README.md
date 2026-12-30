# ResumeConstructor.Core.API

## Responsibility

The HTTP layer: middleware, endpoints and the JSON contract. `ApiRegistration.AddApi` registers health checks,
ProblemDetails, the shared JSON settings and request logging, and `ApiRegistration.UseApi` adds the middleware and
maps the endpoints. Endpoints answer with the DTOs of `API.Abstractions`, and a product endpoint reaches its use
case through a port of `Application.Abstractions`. Today the endpoints are the health endpoint and the service
status endpoint.

## Allowed dependencies

- `ResumeConstructor.Core.API.Abstractions`
- `ResumeConstructor.Core.Application.Abstractions`

API never references Application, DAL or Domain.

## Rules

- It is an implementation project: its only public type is `ApiRegistration`, and everything else is `internal`.
  Only CompositionRoot and the test projects reference it.
- Route templates come from the constants of `ApiRoutes` in `API.Abstractions`, never from string literals in the
  endpoint mapping.
- The JSON contract is set once, in `JsonContract.Configure`.
- Every rule in [code style](../../../docs/code-style.md) and
  [code architecture](../../../docs/code-architecture.md) applies.

## Errors

An unhandled exception becomes a `500` ProblemDetails body (RFC 9457), and an empty error response, such as a `404`
for an unknown path, gets a ProblemDetails body too. No exception text reaches a client. `UseApi` adds the exception
handler and the status-code pages first and then calls `UseRouting()` itself, so the handler also catches an
exception from routing. Request logging comes after routing, and a second exception handler comes after request
logging, so the handler that answers a failed endpoint runs before the request line is written.

## Request logging

Each request writes one log line with the method, the path, the status code and the duration, and no headers or
bodies. The status code is the one the client gets: `500` for an unhandled exception in an endpoint and `404` for
an unknown path. The health endpoint writes no request line, and neither does a request that fails inside routing.

## Health endpoint

`GET /health` (`ApiRoutes.Health`) reports the registered health checks. `HealthResponseWriter` maps the report
into `HealthResponseDto`, so only the statuses and the durations reach a client: no description, exception or tag.
The answer is never cached.

```json
{"status":"Healthy","totalDurationMs":0.1,"checks":{}}
```

| Overall status | HTTP status |
|----------------|-------------|
| `Healthy` | `200` |
| `Degraded` | `200` |
| `Unhealthy` | `503` |

## Service status endpoint

`GET /api/service-status` (`ApiRoutes.ServiceStatus`) tells whether the service can read its database.
`ServiceStatusEndpoint` asks `IServiceStatusService` of `Application.Abstractions` and maps the answer into
`ServiceStatusResponseDto`. The answer is `200` with one readiness code, `Ready` or `NotReady`, so no engine name,
file path, version or migration name reaches a client.

```json
{"status":"Ready"}
```
