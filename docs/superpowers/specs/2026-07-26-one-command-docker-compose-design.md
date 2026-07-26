# CivicReel AI One-Command Docker Compose Design

**Date:** 2026-07-26  
**Status:** Approved in conversation

## Purpose

Allow CivicReel AI to run on Windows or Linux with one command:

```text
docker compose up --build
```

The container setup must preserve the existing application behavior and scope.

## Architecture

Docker Compose manages three services:

1. `mysql` runs MySQL 8.4 and persists database data in a named volume.
2. `backend` runs the ASP.NET Core API on port 5289.
3. `frontend` runs the existing Vite application on port 5173.

The backend waits for MySQL to become healthy. It applies existing Entity
Framework migrations during startup so a new machine does not require a
separate migration command. The frontend starts after the backend service.

The browser continues to call `http://localhost:5289`; Docker's internal
service name is used only by the backend-to-MySQL connection.

## Configuration and Secrets

The root `.env` supplies local MySQL credentials and `OPENROUTER_API_KEY`.
Docker Compose maps these to ASP.NET Core hierarchical environment variables:

- `ConnectionStrings__CivicReelDb`
- `OpenRouter__ApiKey`

`.env` remains ignored by Git. `.env.example` contains placeholders only.
Secrets must not be copied into Dockerfiles, images, logs, or committed files.

## Container Images

- Backend uses a multi-stage .NET 10 build and ASP.NET runtime image.
- Frontend uses Node.js 24, installs dependencies with `npm ci`, and exposes
  Vite through `0.0.0.0:5173`.
- Backend and frontend Docker build contexts exclude local build artifacts,
  dependencies, logs, and uploaded documents.

Uploaded PDFs are stored in a named Docker volume so they survive container
recreation without being committed to Git.

## Startup and Failure Behavior

- MySQL exposes a health check.
- Backend starts only after MySQL is healthy.
- Database migration failure prevents the backend from accepting requests.
- Frontend may start after the backend container starts; temporary backend
  unavailability is shown through the existing frontend error handling.
- Missing OpenRouter configuration does not expose secrets. Analysis requests
  return the existing configuration error.

## Verification

Implementation is complete when:

- Existing backend tests and build pass.
- Existing frontend tests, lint, and build pass.
- `docker compose config` validates successfully.
- `docker compose up --build` creates all three services.
- MySQL becomes healthy.
- Frontend responds on port 5173.
- Backend responds on port 5289 and can connect to the migrated database.
- No secret or uploaded PDF is included in either image or tracked source.

## Out of Scope

- Production deployment, HTTPS termination, domains, and cloud hosting.
- Authentication.
- OCR.
- Video, audio, FFmpeg, and background workers.
- Replacing Vite with a separate production web server.
