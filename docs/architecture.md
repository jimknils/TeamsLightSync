# Architecture and constraints

## Current preview
WinForms UI -> Windows.Devices.Enumeration device discovery -> Windows.Devices.Lights.LampArray color and brightness calls.

The UI simulates presence states. It does not contact Teams, Graph or other services.

## Planned
- Separate presence provider interface and lighting controller for testing.
- MSAL delegated login with `Presence.Read`, only after app registration and tenant consent.
- Windows packaging/identity for ambient background lighting priority.
- Device-specific adapters only after compatibility validation.

## Release trust
GitHub Actions currently produces unsigned artifacts. Open-source publication is not equivalent to trusted signing. SignPath Foundation eligibility and project acceptance are separate decisions; signed releases require an approved signing workflow.
