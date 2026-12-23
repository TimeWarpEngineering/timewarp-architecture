## Session

- Filed on 2026-12-23 after reviewing the public Architecture nightly run and the permission change under task 635.

## Notes

- The setup panel checks both the unconfigured state and the setup capability. The existing mock header establishes identity without assigning an elevated role.
- A test-only administrator assignment can use `BootstrapAdministratorOptions` in the existing host callback. The virtual-passkey first-account fixture is another existing way to exercise the administrator scenario.

## Results

- Verified that the public upstream nightly timed out on the selector this task covers.
- Traced the setup capability to `SettingsWrite` and the default Member role for an unassigned principal.
