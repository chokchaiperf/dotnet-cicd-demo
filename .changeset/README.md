# Changesets

This folder stores pending changesets — small markdown files that describe what changed and whether the change is a `major`, `minor`, or `patch` bump.

## How to add a changeset

```bash
npx changeset
```

Follow the prompts: pick the bump type and write a short summary.  
A file like `.changeset/funny-name-here.md` is created — commit it with your PR.

## Bump types

| Type    | Example change                        | Version effect |
|---------|---------------------------------------|----------------|
| `patch` | Bug fix, small tweak                  | 1.0.0 → 1.0.1  |
| `minor` | New feature, backward-compatible      | 1.0.0 → 1.1.0  |
| `major` | Breaking change                       | 1.0.0 → 2.0.0  |

## What happens in CI

When a PR is merged to `main`, the **Code Quality** workflow checks for pending changesets.  
If any exist, it opens a "Version PR" that bumps `version` in `package.json` and patches  
`<Version>` in `DemoApp.csproj`. Merging that PR triggers the App Distribute workflows.
