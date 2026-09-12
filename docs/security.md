# Security and Privacy

## Threat model summary

Primary risks are stolen credentials, excessive employee permissions, manipulation
of stock or financial history, exposure of patient information, malware on a
workstation, lost backups, and unauthorized access to the local server.

## Controls

- Individual accounts with Argon2id password hashing.
- Configurable inactivity timeout, failed-login throttling, and temporary lockout.
- Secure, HTTP-only session cookies; no authentication token in browser storage.
- HTTPS on the LAN using a deployed local certificate where operationally feasible.
- Backend role/permission checks on every protected operation.
- Re-authentication for backup restoration, password reset, and other critical
  administrative actions.
- Mandatory reasons for overrides, returns, voids, and stock adjustments.
- Append-only audit events with correlation IDs.
- Minimum required patient data; avoid collecting data with no operational purpose.
- Sensitive fields excluded from normal logs and error responses.
- Database credentials stored outside source control with restrictive OS access.
- PostgreSQL not exposed beyond the server machine unless explicitly required.
- Windows firewall allows only the application port from the pharmacy LAN.
- No router port forwarding and no public remote administration in the MVP.
- Encrypted backup media with checksum verification.

## Operational responsibilities

- Admin accounts must not be used for routine cashier work.
- Departing employees are deactivated immediately.
- Server and workstations receive supported OS and application security updates
  through a controlled maintenance process.
- The pharmacy controls physical access to the server and removable backups.
- Audit and backup failures are reviewed daily by the administrator.

## Compliance note

This document is an engineering baseline, not legal advice. Before production use,
the client must confirm applicable Ethiopian pharmacy, prescription, tax, privacy,
records-retention, and receipt requirements with qualified local professionals.

