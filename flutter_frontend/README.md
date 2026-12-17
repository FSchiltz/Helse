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

Run the app with `--dart-define=PROFILE_READS=true` to log metric and event
read timings.
Filter the device log for
`[Trace]` to see startup phases, the first Flutter frame, patient dashboard
loads, and metric submission timings. Each entry includes elapsed time since
Dart `main` started; this does not include native Android startup before Dart
begins. Tracing is disabled by default.
