# Helse

[![CI](https://github.com/FSchiltz/Helse/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/FSchiltz/Helse/actions/workflows/ci.yml)

This is a simple work in progress selfhosted app for logging health data.
The app is composed of a c# webapi and a flutter app that can be run on Web or Android/iOS.

> # Help wanted
>
> If you want to help the project, don't hesitate to open a new issue about any idea, bugs or application you want to integrate with.
>
> This project is looking for help about the UI design and also a new logo.
>

## Screenshot

### Homepage

<img width="1917" height="841" alt="image" src="https://github.com/user-attachments/assets/940dd068-0294-4143-b6b3-d9b6c5989353" />

### Details

<img width="1914" height="680" alt="image" src="https://github.com/user-attachments/assets/9130d1a6-f83c-446c-8dce-90608d409cb2" />

### Managing other users

<img width="1920" height="650" alt="image" src="https://github.com/user-attachments/assets/647139bf-92d7-4e94-91fe-838b0a6344bc" />

## Usage

### First use

On the first connexion to the app, the URL of the API will be by default the one used by the web page but that can be changed
The webapp will ask for the information of the admin account then open the main page.

### Dashboard

Depending of the user type, a dashboard or multiple will open.
For the user dashboard, a recap of the metric and event for the day will show.
For the caregiver dashboard, a list of the patients and a recap of the events will show.
For the admin dashboard, some small statitics about the server will appear.

### Metric

A metric is a data health data representing any thing a a specific moment.
Helse comes with some metric type by default but an admin can change and add more if needed.

### Events

An event is more of a logbook event or anything that can have a duration.
Helse by default use event for care but admin can add more event type if needed.

### Treatment

Not ready yet for use.
Represent a list of recurring events. Exemple: take a medicine every 2 day at 12:30.

### User type

- User: the basic user, can add and view their metric and event.
- Admin: Works as an user but can also edit the settings of the server
- Caregiver: Works as an user but can also add patients and edit and view their metric/event and treatment.
    This role is useful if you need to track the care of someone else.
- Patient: A base user that can receive treatment and be managed by a Caregiver. A patient can't connect on his own so their is no dashboard for them yet.

## Feature to come

- [x] Multiple roles for a user
- [x] Add better graphs detail for the metric
- [ ] Allow marking event as TODO and DONE.
- [x] Support for google health connect sync
- [x] Notification for incoming event
- [ ] Patient read only screen by url
- [ ] Ability to choose a username/password for a patient and become a user
- And more

## Installation

The easiest way to run Helse is with Docker Compose. SQLite is the default database and is suitable for a small, single-server installation.

### Docker Compose with SQLite

Save this as `compose.yaml`:

```yaml
services:
  helse:
    image: ghcr.io/fschiltz/helse:latest
    ports:
      - "8080:8080"
    environment:
      Database__Sqlite: "Data Source=/data/helse.db;Foreign Keys=True"
      Jwt__Issuer: "health.example.com"
      Jwt__Audience: "health.example.com"
      Jwt__Key: "replace-with-a-long-random-secret"
    volumes:
      - helse-data:/data
    restart: unless-stopped

volumes:
  helse-data:
```

Start Helse and follow its logs:

```bash
docker compose up -d
docker compose logs -f helse
```

Open `http://localhost:8080`. The named `helse-data` volume persists `helse.db` across container restarts and upgrades.

Change `Jwt__Issuer`, `Jwt__Audience`, and `Jwt__Key` before the first start. Keep `Jwt__Key` secret and unchanged after users have created sessions, otherwise existing refresh tokens may become invalid.

To use a host directory instead of a named volume, replace the volume configuration with a bind mount:

```yaml
    volumes:
      - ./data:/data
```

### Docker Compose with PostgreSQL

PostgreSQL can be used instead by configuring `Database__Postgres` and adding a PostgreSQL service:

```yaml
services:
  helse:
    image: ghcr.io/fschiltz/helse:latest
    ports:
      - "8080:8080"
    environment:
      Database__Postgres: "Server=database;Port=5432;Database=helse;User Id=postgres;Password=somethinglong"
      Jwt__Issuer: "health.example.com"
      Jwt__Audience: "health.example.com"
      Jwt__Key: "replace-with-a-long-random-secret"
      WideLogs__MinimumEventsLevel: "Debug"
    restart: unless-stopped
    depends_on:
      database:
        condition: service_healthy

  database:
    image: postgres:15-alpine
    environment:
      POSTGRES_PASSWORD: somethinglong
      POSTGRES_USER: postgres
      POSTGRES_DB: helse
    volumes:
      - postgres-data:/var/lib/postgresql/data
    restart: unless-stopped
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U postgres -d helse"]
      interval: 5s
      timeout: 5s
      retries: 5

volumes:
  postgres-data:
```

PostgreSQL takes precedence when both `Database__Postgres` and `Database__Sqlite` are configured.

## Local debugging

The best editor to debug is to use VS code with the c# and flutter extensions.
Launching the debug target 'Launch' should automatically open the swagger API and the flutter web app.

For prerequisites, use .NET SDK 10.0, Flutter stable, PostgreSQL 15, and Docker.
Run `dotnet run --project Backend/Api/Api.csproj --launch-profile http` for the API and
`cd flutter_frontend && flutter pub get && flutter run -d chrome --web-port=8000` for the web app.
The API Swagger UI is at `http://localhost:5059/swagger`.
