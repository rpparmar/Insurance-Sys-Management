---
trigger: glob
globs: "**/*.cs, **/appsettings*.json"
description: OWASP controls for API, auth, data access, and configuration
---

# Security

These rules cover the essential OWASP controls for this codebase. Apply them in code and configuration. Do not describe the controls in API responses.

- Never build SQL via string concatenation or interpolation — use parameterised queries or ORM builders only.
- Never log passwords, tokens, connection strings, or PII.
- Never expose stack traces or infrastructure details in API responses.
- Validate all external inputs (request bodies, query params, headers) before use.

## Access control

- Deny by default. Every endpoint is authorised unless it is explicitly public.
- Take the caller identity from the authenticated principal. Do not trust a client-supplied user id, role, or tenant id.
- Check that the caller may act on the specific record, not only that the caller is signed in.
- Bind requests to explicit DTOs. Do not bind a persistence entity directly from a request body.

## Authentication and session

- Validate JWT issuer, audience, lifetime, and signature. Reject a token whose algorithm is missing or `none`.
- Keep access tokens short-lived. Store refresh tokens only where the host design already requires them, and never in source.
- Authentication failures use one generic message. Do not reveal whether the account exists.
- **Token transport (Hybrid OWASP model) — refresh tokens must never appear in a JSON response body or request body.** Issue refresh tokens exclusively as `HttpOnly`, `Secure`, `SameSite=Strict` cookies (path-scoped to `/api/auth` where applicable), with cookie names, paths, and domain scope set in configuration — never hardcoded. Short-lived JWT access tokens may be kept in memory by the client and transmitted via `Authorization: Bearer <token>` (or via an `HttpOnly` cookie when cookie-only access token transport is configured).
- Cookie authentication and cookie-based refresh/logout endpoints use `HttpOnly`, `Secure`, and an explicit `SameSite` value, and must enforce CSRF protection (`Origin`/`Referer` allowlist + custom header or anti-forgery validation).
- Allow a redirect only when its target is a relative application path or an approved origin.

## Cryptography and secrets

- Use the platform password hasher or an approved key-derivation API. Do not store passwords in reversible form and do not write a custom hash.
- Read secrets from configuration or a secret store. Do not commit live keys, and do not put them in source, logs, or client responses.
- Do not disable TLS certificate validation. Do not weaken a framework cryptographic default.

## Input, output, and injection

- Treat every request value as untrusted, including route ids, headers, and file names.
- Encode or sanitise data before it is rendered as HTML or passed to another interpreter. API JSON is serialised by the framework.
- Do not execute dynamic code from user input. Deserialise only to an expected type. Do not enable type-name handling on untrusted payloads.

## Configuration and errors

- Production responses use a generic failure message. Detailed exception text stays in server logs.
- CORS allows listed origins only. Do not combine a wildcard origin (`*`) with credentials, and fail fast at startup if allowed origins are missing or contain `*`.
- Send the host security headers the deployment already uses, including `nosniff` and a frame restriction. Do not add a header that weakens those.

## Files and outbound requests

- Limit upload size, extension, and content type. Store files outside the web root under a generated name.
- Call an outbound URL only when it matches an approved host. Do not pass a user-supplied URL straight to an HTTP client.

## Security logging

- Log authentication failure, access denial, and permission changes with the actor and target id.
- Keep those entries free of passwords, tokens, connection strings, and PII.
