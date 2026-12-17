# helse

A new Flutter project.

## Getting Started

This project is a starting point for a Flutter application.

A few resources to get you started if this is your first Flutter project:

- [Lab: Write your first Flutter app](https://docs.flutter.dev/get-started/codelab)
- [Cookbook: Useful Flutter samples](https://docs.flutter.dev/cookbook)

For help getting started with Flutter development, view the
[online documentation](https://docs.flutter.dev/), which offers tutorials,
samples, guidance on mobile development, and a full API reference.

## Linux OAuth callback setup

Linux release bundles are attached to GitHub releases as
`helse-<version>-linux-x64.tar.gz`. Extract the archive and follow the included
`README.md` to launch the app and register the `com.helse://` callback scheme
for the current user.

## Profiling the frontend

Run the app with `--dart-define=TRACE_APP=true` to log startup, patient
dashboard, and metric submission timings. Add `--dart-define=PROFILE_READS=true`
for service, request, and cache phases for metric/event data and dashboard
metadata. Filter the device log for `[Trace]` and `[ReadProfile]`.

Trace elapsed times start at Dart `main`; they do not include native Android
startup. Both profilers are disabled by default.
