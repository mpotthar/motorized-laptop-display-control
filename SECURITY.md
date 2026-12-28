# Security

Only the latest version is supported.

## Report a vulnerability

Please do not open a public issue. Use **Security** → **Report a vulnerability** in this repository. If the button is missing, create an issue without details and ask for a confidential contact.

Helpful are the version, the steps to reproduce and the possible impact. Leave out names, serial numbers and paths with your user name.

## How the app is protected

- It runs with standard user rights, makes no network connections and opens no ports.
- Its own calls to Windows libraries only go to the system folder. The ZIP contains its own folder so that no foreign files lie next to the app on first start.
- If the settings file cannot be read, the motor stays locked.
- Every movement goes through the same safety rules (`src/Safety.cs`).
- There are no third-party libraries. GitHub builds the releases from source, the actions in use are pinned to fixed versions.

## What it cannot do

- Programs running under your user account can change the settings and control the motor without this app.
- The file is not code-signed. Compare the checksum from the release.
- The app cannot stop a movement in progress. The device stops when it is blocked, but do not rely on it.
