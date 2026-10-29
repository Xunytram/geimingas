# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project status

This is a university course project (web/REST API design, "saitynai"). No code, tech stack, or build tooling exists yet; the repo holds only the assignment requirements as Lithuanian `.txt` files. When a stack is chosen, add build/run/test commands here.

The requirement files are the source of truth. Re-read them before making design decisions:
- `Bendrieji reikalavimai.txt` — overall project requirements
- `0 laboratorinis reikalavimai.txt` — Lab 0: project description deliverable
- `1 Laboratorinis reikalavimai.txt` — Lab 1: REST API implementation and demo
- `Projekto taikomosios srities objektai.txt` — the chosen domain

## Domain

System: **Žaidimų vertinimo puslapis** (game rating/review website).

Three domain objects in a strict hierarchy:

**Žanras (Genre) → Žaidimas (Game) → Atsiliepimas (Review)**

## Hard requirements (from the assignment)

API:
- REST principles throughout.
- Each of the 3 resources needs 5 endpoints (create, read one, update, delete, list) — **15 distinct API methods in total**, and all must work.
- At least one hierarchical endpoint, e.g. `GET /genres/{genreId}/games` or `GET /genres/{genreId}/games/{gameId}/reviews`.
- OpenAPI specification covering every endpoint.
- Correct content types and status codes, which will be demonstrated explicitly:
  - `404` when a resource is not found (including a parent in a hierarchical route)
  - `400` for malformed payloads, `422` for well-formed but invalid payloads
  - `201` on create
  - `200` on delete if a body is returned, `204` if not

Data and auth:
- Must use a database, seeded with meaningful domain data for the demo.
- Authentication and authorization via OAuth2 or JWT. With JWT, a token refresh strategy is required (e.g. access + refresh tokens).
- At least 3 roles (e.g. guest, member, administrator), enforced on the endpoints.

Delivery:
- A GUI (frontend) is required.
- Must be deployed to the web on a cloud provider.
- Code lives in a Git repository; documentation goes in the repo README or wiki.
- The demo of all 15 endpoints should take about 15 seconds, so plan for an automated Postman collection with tests (or an equivalent).
- The dev environment must be easy to start during the defense (e.g. a single docker-compose command).

Documentation deliverables (README):
- Lab 0: project name, problem description, system purpose, functional requirements, chosen technologies.
- Final: problem description, architecture diagram, OpenAPI spec, usage examples, conclusions.
